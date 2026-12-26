using Microsoft.EntityFrameworkCore;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Tienda;

/// <summary>HTML con Open Graph para rastreadores (WhatsApp, Googlebot). Las personas siguen al SPA.</summary>
public static class EndpointsOpenGraphTienda
{
    public static void MapOpenGraphTienda(this WebApplication app)
    {
        app.MapGet("/compartir/tienda/{alias}", VerTienda).RequireRateLimiting("tienda");
        app.MapGet("/compartir/tienda/{alias}/producto/{id:int}", VerProducto).RequireRateLimiting("tienda");
    }

    static async Task<IResult> VerTienda(string alias, HttpContext http, AppDbContext db, AlcanceDatos alcance, SesionActual sesion)
    {
        var local = await LocalesTienda.PorAlias(db, alcance, sesion, alias);
        var ahora = DateTimeOffset.UtcNow;
        var fiscal = local == null ? null : await db.ConfiguracionesFiscales.AsNoTracking().FirstOrDefaultAsync(c => c.IdLocal == local.IdLocal);
        var vista = local == null
            ? null
            : ServicioTienda.Vista(local, ahora, await ConsultaGestionTienda.Vencida(db, local.IdLocal, ahora), ConfiguracionFiscal.TieneCuit(fiscal));
        if (local == null || vista == null)
            return Results.NotFound();

        var (esquema, host) = Origen(http);
        var url = $"{esquema}://{host}/tienda/{local.AliasTienda}";
        var logo = local.LogoTienda == null ? null : $"{esquema}://{host}/api/tienda/{local.AliasTienda}/logo";

        List<ProductoTienda> productos = [];
        if (vista == ServicioTienda.VistaCatalogo)
        {
            sesion.IdLocal = local.IdLocal;
            var hoy = DiaArgentina.Hoy(ahora);
            var ofertas = await OfertasVigentes.DeTienda(db, local.IdLocal, hoy).ToListAsync();
            var publicados = await ServicioCatalogoTienda
                .Publicados(db.Productos.AsNoTracking(), db.GrupoProductos.AsNoTracking(), local.IdLocal, null, null)
                .Take(ServicioOpenGraphTienda.MaximoProductosEnTienda)
                .ToListAsync();
            var ids = publicados.Select(p => p.Id).ToList();
            var idsGrupo = publicados.Select(p => p.IdGrupoProducto).Where(id => id != 0).Distinct().ToList();
            var grupos = await db.GrupoProductos.AsNoTracking().Where(g => idsGrupo.Contains(g.IdGrupoProducto)).ToDictionaryAsync(g => g.IdGrupoProducto);
            var imagenes = await db.ImagenesProducto.AsNoTracking().Where(i => ids.Contains(i.IdProducto)).ToListAsync();
            var reservado = await ReservasTienda.DelLocal(db, local.IdLocal);
            var reservadoPorTalle = await ReservasTienda.PorTalle(db, local.IdLocal);
            var talles = await db.TallesProducto.AsNoTracking().Where(t => ids.Contains(t.IdProducto)).ToListAsync();
            var ofertasPagina = ofertas.Where(o => ids.Contains(o.IdProducto)).ToList();
            productos = publicados
                .Select(p => ServicioCatalogoTienda.AProductoTienda(p, grupos.GetValueOrDefault(p.IdGrupoProducto), imagenes, reservado, ofertasPagina, hoy, talles.Where(t => t.IdProducto == p.Id), reservadoPorTalle))
                .ToList();
        }

        var html = ServicioOpenGraphTienda.Tienda(local, url, logo, productos);
        http.Response.Headers.CacheControl = "public, max-age=300";
        return Results.Content(html, "text/html; charset=utf-8");
    }

    static async Task<IResult> VerProducto(string alias, int id, HttpContext http, AppDbContext db, AlcanceDatos alcance, SesionActual sesion)
    {
        var local = await LocalesTienda.PorAlias(db, alcance, sesion, alias);
        var ahora = DateTimeOffset.UtcNow;
        var fiscal = local == null ? null : await db.ConfiguracionesFiscales.AsNoTracking().FirstOrDefaultAsync(c => c.IdLocal == local.IdLocal);
        if (local == null
            || ServicioTienda.Vista(local, ahora, await ConsultaGestionTienda.Vencida(db, local.IdLocal, ahora), ConfiguracionFiscal.TieneCuit(fiscal))
                != ServicioTienda.VistaCatalogo)
            return Results.NotFound();

        sesion.IdLocal = local.IdLocal;
        var producto = await ServicioCatalogoTienda
            .Publicados(db.Productos.AsNoTracking(), db.GrupoProductos.AsNoTracking(), local.IdLocal, null, null)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (producto == null)
            return Results.NotFound();

        var grupo = await db.GrupoProductos.AsNoTracking().FirstOrDefaultAsync(g => g.IdGrupoProducto == producto.IdGrupoProducto);
        var imagenes = await db.ImagenesProducto.AsNoTracking().Where(i => i.IdProducto == id).ToListAsync();
        var hoy = DiaArgentina.Hoy(ahora);
        var ofertas = await OfertasVigentes.DeTienda(db, local.IdLocal, hoy).Where(o => o.IdProducto == id).ToListAsync();
        var talles = await db.TallesProducto.AsNoTracking().Where(t => t.IdProducto == id).ToListAsync();
        var tarjeta = ServicioCatalogoTienda.AProductoTienda(producto, grupo, imagenes, await ReservasTienda.DelLocal(db, local.IdLocal), ofertas, hoy, talles, await ReservasTienda.PorTalle(db, local.IdLocal));

        var (esquema, host) = Origen(http);
        var urlTienda = $"{esquema}://{host}/tienda/{local.AliasTienda}";
        var urlProducto = $"{urlTienda}/producto/{id}";
        var primera = tarjeta.Imagenes.FirstOrDefault();
        string? imagen = primera != null
            ? $"{esquema}://{host}/api/tienda/{local.AliasTienda}/imagenes/{primera.Id}"
            : local.LogoTienda == null ? null : $"{esquema}://{host}/api/tienda/{local.AliasTienda}/logo";

        var html = ServicioOpenGraphTienda.Producto(tarjeta, local.Nombre, urlProducto, urlTienda, imagen, local.EsDemo);
        http.Response.Headers.CacheControl = "public, max-age=300";
        return Results.Content(html, "text/html; charset=utf-8");
    }

    static (string Esquema, string Host) Origen(HttpContext http)
    {
        var host = http.Request.Host.Value ?? "localhost";
        var esquema = http.Request.Host.Host == "localhost" ? "http" : "https";
        return (esquema, host);
    }
}
