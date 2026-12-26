using Microsoft.EntityFrameworkCore;
using StockControl.Api.Contratos;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Tienda;

public static class EndpointsBannerTienda
{
    public static void MapBannerTienda(this WebApplication app)
    {
        app.MapPut("/configuracion/tienda/banner", Subir).RequireAuthorization().RequireRateLimiting("api");
        app.MapPut("/configuracion/tienda/banner/ajuste", Ajustar).RequireAuthorization().RequireRateLimiting("api");
        app.MapDelete("/configuracion/tienda/banner", Quitar).RequireAuthorization().RequireRateLimiting("api");
        app.MapGet("/tienda/{alias}/banner", Ver).RequireRateLimiting("tienda-imagenes");
    }

    static async Task<IResult> Subir(BannerTiendaPedido pedido, AppDbContext db, SesionActual sesion, AlmacenImagenes almacen, CancellationToken cancelar)
    {
        var local = await LocalDe(db, sesion);
        if (local == null) return SinLocal(sesion);
        try
        {
            var preparada = ProcesadorImagen.PrepararBanner(ServicioImagenesTienda.Decodificar(pedido.Imagen));
            var archivo = await almacen.GuardarPropia(local.IdLocal, preparada.Datos, cancelar);
            var anterior = local.BannerTienda;
            ServicioBannerTienda.Poner(local, archivo, pedido.Ajuste);
            await db.SaveChangesAsync(cancelar);
            await Liberar(db, almacen, local.IdLocal, anterior, archivo);
            return Results.Ok(new { banner = local.BannerTienda, ajusteBanner = local.AjusteBanner });
        }
        catch (ErrorNegocio ex)
        {
            return Results.BadRequest(ex.Message);
        }
    }

    static async Task<IResult> Ajustar(AjusteBannerPedido pedido, AppDbContext db, SesionActual sesion)
    {
        var local = await LocalDe(db, sesion);
        if (local == null) return SinLocal(sesion);
        try
        {
            ServicioBannerTienda.Ajustar(local, pedido.Ajuste);
            await db.SaveChangesAsync();
            return Results.Ok(new { ajusteBanner = local.AjusteBanner });
        }
        catch (ErrorNegocio ex)
        {
            return Results.BadRequest(ex.Message);
        }
    }

    static async Task<IResult> Quitar(AppDbContext db, SesionActual sesion, AlmacenImagenes almacen)
    {
        var local = await LocalDe(db, sesion);
        if (local == null) return SinLocal(sesion);
        var anterior = local.BannerTienda;
        ServicioBannerTienda.Quitar(local);
        await db.SaveChangesAsync();
        await Liberar(db, almacen, local.IdLocal, anterior, null);
        return Results.NoContent();
    }

    static async Task<IResult> Ver(string alias, HttpContext http, AppDbContext db, AlcanceDatos alcance, SesionActual sesion, AlmacenImagenes almacen)
    {
        var local = await LocalesTienda.PorAlias(db, alcance, sesion, alias);
        if (local?.BannerTienda == null) return Results.NotFound();
        var ruta = local.EsDemo ? almacen.RutaDemo(local.BannerTienda) : almacen.RutaPropia(local.IdLocal, local.BannerTienda);
        if (ruta == null) return Results.NotFound();
        http.Response.Headers.CacheControl = "public, max-age=86400";
        return Results.File(ruta, ServicioImagenesTienda.WebP);
    }

    static async Task<Local?> LocalDe(AppDbContext db, SesionActual sesion)
    {
        if (sesion.IdLocal == null || !Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return null;
        return await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == sesion.IdLocal);
    }

    static IResult SinLocal(SesionActual sesion) =>
        sesion.IdLocal == null ? Results.BadRequest("Elegí un local.") : Results.Forbid();

    static async Task Liberar(AppDbContext db, AlmacenImagenes almacen, int idLocal, string? anterior, string? actual)
    {
        if (anterior == null || anterior == actual) return;
        var enUso = await db.ImagenesProducto.AnyAsync(i => i.IdLocal == idLocal && i.Archivo == anterior)
            || await db.Locales.AnyAsync(l => l.IdLocal == idLocal && l.LogoTienda == anterior);
        if (!enUso) almacen.BorrarPropia(idLocal, anterior);
    }
}
