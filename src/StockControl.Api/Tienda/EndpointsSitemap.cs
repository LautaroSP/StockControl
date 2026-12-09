using Microsoft.EntityFrameworkCore;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Tienda;

public class FilaTiendaSitemap
{
    public int IdLocal { get; set; }
    public string Alias { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Horario { get; set; } = "";
    public bool Activo { get; set; }
    public string EstadoTienda { get; set; } = "";
    public string EstadoAbono { get; set; } = "";
    public DateTimeOffset? Vence { get; set; }
    public string EstadoSuscripcion { get; set; } = "";
    public bool GestionVencida { get; set; }
    public string? Logo { get; set; }
}

public class FilaProductoSitemap
{
    public int IdLocal { get; set; }
    public int Id { get; set; }
}

/// <summary>sitemap.xml y robots.txt con rutas fijas y tiendas en catálogo.</summary>
public static class EndpointsSitemap
{
    public static void MapSitemap(this WebApplication app)
    {
        app.MapGet("/sitemap.xml", Sitemap).RequireRateLimiting("api");
        app.MapGet("/robots.txt", Robots).RequireRateLimiting("api");
    }

    static async Task<IResult> Sitemap(HttpContext http, AppDbContext db, AlcanceDatos alcance, SesionActual sesion)
    {
        var ahora = DateTimeOffset.UtcNow;
        var corte = ahora.AddDays(-ServicioGestionTienda.DiasParaPagar);
        var filas = await db.Database.SqlQuery<FilaTiendaSitemap>(
            $"""
            SELECT "IdLocal", "Alias", "Nombre", "Direccion", "Horario", "Activo", "EstadoTienda",
                   "EstadoAbono", "Vence", "EstadoSuscripcion", "GestionVencida", "Logo"
            FROM tiendas_sitemap({corte})
            """).ToListAsync();

        var ids = filas.Select(f => f.IdLocal).Distinct().ToList();
        alcance.PermitirLectura(ids);
        await alcance.Aplicar(db.Database.GetDbConnection(), sesion);

        var cuits = await db.ConfiguracionesFiscales.AsNoTracking()
            .Where(c => ids.Contains(c.IdLocal))
            .ToDictionaryAsync(c => c.IdLocal, c => c);

        var productos = ids.Count == 0
            ? []
            : await ServicioCatalogoTienda.Publicables(db.Productos.AsNoTracking())
                .Where(p => ids.Contains(p.IdLocal) && p.Publicado)
                .OrderBy(p => p.Id)
                .Select(p => new FilaProductoSitemap { IdLocal = p.IdLocal, Id = p.Id })
                .ToListAsync();

        var porLocal = productos.GroupBy(p => p.IdLocal).ToDictionary(g => g.Key, g => (IReadOnlyList<int>)g.Select(x => x.Id).ToList());

        var tiendas = filas.Select(f =>
        {
            var local = new Local
            {
                IdLocal = f.IdLocal,
                Nombre = f.Nombre,
                AliasTienda = f.Alias,
                Direccion = f.Direccion,
                Horario = f.Horario,
                Activo = f.Activo,
                EstadoTienda = f.EstadoTienda,
                EstadoAbono = f.EstadoAbono,
                Vence = f.Vence,
                EstadoSuscripcion = f.EstadoSuscripcion,
                LogoTienda = f.Logo
            };
            var tieneCuit = cuits.TryGetValue(f.IdLocal, out var fiscal) && ConfiguracionFiscal.TieneCuit(fiscal);
            return new TiendaSitemap(local, f.GestionVencida, tieneCuit, porLocal.GetValueOrDefault(f.IdLocal, []));
        });

        var rutas = ServicioSitemap.RutasTienda(tiendas, ahora);
        var xml = ServicioSitemap.Sitemap(http.Request.Host.Value, rutas);
        http.Response.Headers.CacheControl = "public, max-age=3600";
        return Results.Text(xml, "application/xml");
    }

    static IResult Robots(HttpContext http) =>
        Results.Text(ServicioSitemap.Robots(http.Request.Host.Value), "text/plain");
}
