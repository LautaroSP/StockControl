using System.Text;
using System.Text.RegularExpressions;

namespace StockControl.Dominio;

/// <summary>Una tienda candidata al sitemap: el local, si la gestión venció, si tiene CUIT y los ids de productos publicados.</summary>
public readonly record struct TiendaSitemap(Local Local, bool GestionVencida, bool TieneCuit, IReadOnlyList<int> IdsProducto);

/// <summary>
/// El dominio sale del host del pedido: no se escribe en el repo.
/// Los links de pedido de la tienda llevan un código privado y no se indexan.
/// </summary>
public static partial class ServicioSitemap
{
    public const int MaximoFichasPorTienda = 500;
    public const int MaximoUrls = 5000;

    public static readonly string[] RutasPublicas = ["/", "/sobre-nosotros", "/contacto", "/preguntas", "/tiendas", "/registro", "/terminos", "/privacidad", "/arrepentimiento"];

    public static readonly string[] RutasPrivadas =
    [
        "/caja", "/productos", "/estadisticas", "/carteles", "/cuentas", "/ofertas", "/combos", "/proveedores",
        "/grupos", "/categorias", "/informes", "/cajas", "/medios-pago", "/usuarios", "/configuracion",
        "/mi-tienda", "/activar", "/admin", "/locales", "/elegir-caja", "/aceptar", "/confirmar", "/recuperar", "/vista-cliente",
        "/tienda/*/pedido/",
        "/tienda/*/carrito"
    ];

    public static string Base(string? host)
    {
        var h = (host ?? "").Trim().ToLowerInvariant();
        if (!HostValido().IsMatch(h))
            h = "localhost";
        var local = h.StartsWith("localhost") || h.StartsWith("127.0.0.1");
        return (local ? "http://" : "https://") + h;
    }

    public static string Sitemap(string? host, IEnumerable<string>? rutasTienda = null)
    {
        var b = Base(host);
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        sb.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");
        foreach (var ruta in RutasPublicas)
            sb.Append("  <url><loc>").Append(b).Append(ruta).Append("</loc></url>\n");
        if (rutasTienda != null)
        {
            foreach (var ruta in rutasTienda)
                sb.Append("  <url><loc>").Append(b).Append(ruta).Append("</loc></url>\n");
        }
        sb.Append("</urlset>\n");
        return sb.ToString();
    }

    /// <summary>
    /// Tiendas en catálogo y sus fichas publicadas. Primero entran todas las tiendas; después las fichas hasta el tope.
    /// </summary>
    public static IReadOnlyList<string> RutasTienda(IEnumerable<TiendaSitemap> tiendas, DateTimeOffset ahora)
    {
        var catalogo = tiendas
            .Where(t => ServicioTienda.Vista(t.Local, ahora, t.GestionVencida, t.TieneCuit) == ServicioTienda.VistaCatalogo
                        && !string.IsNullOrEmpty(t.Local.AliasTienda))
            .OrderBy(t => t.Local.IdLocal)
            .ToList();

        var cupo = MaximoUrls - RutasPublicas.Length;
        if (cupo <= 0)
            return [];

        var rutas = new List<string>();
        foreach (var t in catalogo)
        {
            if (rutas.Count >= cupo)
                break;
            rutas.Add($"/tienda/{t.Local.AliasTienda}");
        }

        foreach (var t in catalogo)
        {
            var alias = t.Local.AliasTienda!;
            foreach (var id in t.IdsProducto.OrderBy(id => id).Take(MaximoFichasPorTienda))
            {
                if (rutas.Count >= cupo)
                    return rutas;
                rutas.Add($"/tienda/{alias}/producto/{id}");
            }
        }
        return rutas;
    }

    public static string Robots(string? host)
    {
        var sb = new StringBuilder("User-agent: *\nAllow: /\n");
        foreach (var ruta in RutasPrivadas)
            sb.Append("Disallow: ").Append(ruta).Append('\n');
        sb.Append("Sitemap: ").Append(Base(host)).Append("/sitemap.xml\n");
        return sb.ToString();
    }

    [GeneratedRegex("^[a-z0-9.-]{1,253}(:[0-9]{1,5})?$")]
    private static partial Regex HostValido();
}
