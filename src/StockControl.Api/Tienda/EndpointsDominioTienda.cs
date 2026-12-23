using System.Net;
using Microsoft.EntityFrameworkCore;
using StockControl.Api.Contratos;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Tienda;

/// <summary>Dominio propio de la tienda: precio del extra en Admin, habilitación por local, verificación DNS y resolución por Host.</summary>
public static class EndpointsDominioTienda
{
    public static void MapDominioTienda(this WebApplication app)
    {
        app.MapGet("/interno/dominio-valido", DominioValidoCaddy);
        app.MapGet("/tienda-por-dominio", TiendaPorDominio).RequireRateLimiting("api");
        app.MapPost("/tienda/dominio/verificar", VerificarDns).RequireAuthorization().RequireRateLimiting("api");
        app.MapGet("/admin/dominio-propio/precio", LeerPrecioAdmin).RequireAuthorization().RequireRateLimiting("api");
        app.MapPut("/admin/dominio-propio/precio", GuardarPrecioAdmin).RequireAuthorization().RequireRateLimiting("api");
        app.MapPut("/admin/locales/{id:int}/dominio-propio", HabilitarLocalAdmin).RequireAuthorization().RequireRateLimiting("api");
    }

    public static async Task<int> PrecioActual(AppDbContext db)
    {
        var valor = await LocalesTienda.AjustePublico(db, Ajuste.PrecioDominioPropio);
        return int.TryParse(valor, out var pesos) && pesos >= 0
            ? pesos
            : Ajuste.PrecioDominioPropioPorDefecto;
    }

    private static async Task<IResult> DominioValidoCaddy(string? domain, AppDbContext db, AlcanceDatos alcance, SesionActual sesion)
    {
        string? limpio;
        try { limpio = ServicioDominioTienda.NormalizarDominio(domain); }
        catch (ErrorNegocio) { return Results.NotFound(); }
        if (limpio == null) return Results.NotFound();

        alcance.AbrirTodo();
        await alcance.Aplicar(db.Database.GetDbConnection(), sesion);
        var existe = await db.Locales.AsNoTracking().AnyAsync(l =>
            l.Activo && l.DominioPropioHabilitado && l.DominioTiendaVerificado && l.DominioTienda == limpio);
        return existe ? Results.Ok("ok") : Results.NotFound();
    }

    private static async Task<IResult> TiendaPorDominio(HttpContext http, AppDbContext db, AlcanceDatos alcance, SesionActual sesion)
    {
        string? limpio;
        try { limpio = ServicioDominioTienda.NormalizarDominio(http.Request.Host.Host); }
        catch (ErrorNegocio) { return Results.NotFound(); }
        if (limpio == null) return Results.NotFound();

        alcance.AbrirTodo();
        await alcance.Aplicar(db.Database.GetDbConnection(), sesion);
        var local = await db.Locales.AsNoTracking().FirstOrDefaultAsync(l =>
            l.Activo && l.DominioPropioHabilitado && l.DominioTiendaVerificado && l.DominioTienda == limpio);
        if (local == null || string.IsNullOrWhiteSpace(local.AliasTienda)) return Results.NotFound();
        return Results.Ok(new { alias = local.AliasTienda, dominio = local.DominioTienda });
    }

    private static async Task<IResult> VerificarDns(AppDbContext db, SesionActual sesion, IConfiguration config)
    {
        if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
        if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();

        var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == sesion.IdLocal.Value);
        if (local == null) return Results.NotFound();
        if (!local.DominioPropioHabilitado)
            return Results.BadRequest("El extra de dominio propio todavía no está habilitado para este local.");
        if (string.IsNullOrWhiteSpace(local.DominioTienda))
            return Results.BadRequest("Primero guardá el dominio que querés conectar.");

        var ipEsperada = (config["App:IpPublica"] ?? "").Trim();
        if (string.IsNullOrEmpty(ipEsperada))
            return Results.BadRequest("Falta configurar App:IpPublica en el servidor.");

        string[] ips;
        try
        {
            var direcciones = await Dns.GetHostAddressesAsync(local.DominioTienda);
            ips = direcciones.Select(d => d.ToString()).Distinct().ToArray();
        }
        catch
        {
            ips = [];
        }

        if (ips.Length == 0)
        {
            local.DominioTiendaVerificado = false;
            await db.SaveChangesAsync();
            return Results.Ok(new
            {
                verificado = false,
                estado = "sin_dns",
                ipsEncontradas = ips,
                ipEsperada,
                mensaje = $"El dominio todavía no apunta a ninguna dirección. Creá los registros A para @ y www apuntando a {ipEsperada}."
            });
        }

        var apuntaANosotros = ips.Any(ip => string.Equals(ip, ipEsperada, StringComparison.OrdinalIgnoreCase));
        if (!apuntaANosotros)
        {
            local.DominioTiendaVerificado = false;
            await db.SaveChangesAsync();
            return Results.Ok(new
            {
                verificado = false,
                estado = "otra_web",
                ipsEncontradas = ips,
                ipEsperada,
                mensaje = $"Este dominio hoy apunta a otra dirección ({string.Join(", ", ips)}). Si ya tenés una web andando ahí, al cambiar el DNS a TiendaCaja ({ipEsperada}) esa web se reemplaza por tu tienda."
            });
        }

        local.DominioTiendaVerificado = true;
        await db.SaveChangesAsync();
        return Results.Ok(new
        {
            verificado = true,
            estado = "verificado",
            ipsEncontradas = ips,
            ipEsperada,
            mensaje = $"Dominio verificado. Ya podés entrar a https://{local.DominioTienda}."
        });
    }

    private static async Task<IResult> LeerPrecioAdmin(AppDbContext db, SesionActual sesion)
    {
        if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
        return Results.Ok(new { precioDominioPropio = await PrecioActual(db) });
    }

    private static async Task<IResult> GuardarPrecioAdmin(PrecioDominioPropioPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config)
    {
        if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
        try
        {
            ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
            var pesos = ServicioDominioTienda.ValidarPrecioExtra(pedido.Precio);
            var ajuste = await db.Ajustes.FirstOrDefaultAsync(a => a.Clave == Ajuste.PrecioDominioPropio);
            if (ajuste == null) db.Ajustes.Add(new Ajuste { Clave = Ajuste.PrecioDominioPropio, Valor = pesos.ToString() });
            else ajuste.Valor = pesos.ToString();
            await db.SaveChangesAsync();
            return Results.Ok(new { precioDominioPropio = pesos });
        }
        catch (ErrorNegocio ex)
        {
            return Results.BadRequest(ex.Message);
        }
    }

    private static async Task<IResult> HabilitarLocalAdmin(int id, DominioPropioLocalPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config)
    {
        if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
        try
        {
            ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
            var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == id);
            if (local == null) return Results.NotFound();
            local.DominioPropioHabilitado = pedido.Habilitado;
            if (!pedido.Habilitado) local.DominioTiendaVerificado = false;
            await db.SaveChangesAsync();
            return Results.Ok(new { local.IdLocal, local.DominioPropioHabilitado, local.DominioTienda, local.DominioTiendaVerificado });
        }
        catch (ErrorNegocio ex)
        {
            return Results.BadRequest(ex.Message);
        }
    }
}
