using System.Globalization;
using System.Net;
using System.Text;

namespace StockControl.Dominio;

/// <summary>HTML mínimo con Open Graph para los rastreadores (WhatsApp y Googlebot no usan el SPA). Las personas siguen al Angular.</summary>
public static class ServicioOpenGraphTienda
{
    public const int MaximoDescripcion = 160;
    public const int MaximoProductosEnTienda = 50;

    private static readonly CultureInfo Ar = new("es-AR");

    public static string Html(string titulo, string descripcion, string urlCanonica, string? imagen, string cuerpo, bool noIndex = false)
    {
        var t = WebUtility.HtmlEncode(titulo);
        var d = WebUtility.HtmlEncode(Descripcion(descripcion));
        var url = WebUtility.HtmlEncode(urlCanonica);
        var img = string.IsNullOrWhiteSpace(imagen)
            ? ""
            : $"<meta property=\"og:image\" content=\"{WebUtility.HtmlEncode(imagen)}\">";
        var robots = noIndex ? "<meta name=\"robots\" content=\"noindex, nofollow\">" : "";
        return "<!doctype html><html lang=\"es\"><head><meta charset=\"utf-8\">"
            + $"<title>{t}</title>"
            + robots
            + $"<meta name=\"description\" content=\"{d}\">"
            + $"<meta property=\"og:type\" content=\"website\">"
            + $"<meta property=\"og:title\" content=\"{t}\">"
            + $"<meta property=\"og:description\" content=\"{d}\">"
            + $"<meta property=\"og:url\" content=\"{url}\">"
            + img
            + $"<link rel=\"canonical\" href=\"{url}\">"
            + $"</head><body>{cuerpo}</body></html>";
    }

    public static string Tienda(Local local, string urlTienda, string? urlLogo, IEnumerable<ProductoTienda> productos)
    {
        var nombre = local.Nombre;
        var descripcion = DescripcionTienda(nombre, local.Direccion);
        var cuerpo = new StringBuilder();
        cuerpo.Append("<h1>").Append(WebUtility.HtmlEncode(nombre)).Append("</h1>");
        if (!string.IsNullOrWhiteSpace(local.Direccion))
            cuerpo.Append("<p>").Append(WebUtility.HtmlEncode(local.Direccion)).Append("</p>");
        if (!string.IsNullOrWhiteSpace(local.Horario))
            cuerpo.Append("<p>").Append(WebUtility.HtmlEncode(local.Horario)).Append("</p>");
        cuerpo.Append("<p><a href=\"").Append(WebUtility.HtmlEncode(urlTienda)).Append("\">").Append(WebUtility.HtmlEncode(nombre)).Append("</a></p>");
        cuerpo.Append("<ul>");
        foreach (var p in productos.Take(MaximoProductosEnTienda))
        {
            var urlFicha = $"{urlTienda.TrimEnd('/')}/producto/{p.Id}";
            cuerpo.Append("<li><a href=\"").Append(WebUtility.HtmlEncode(urlFicha)).Append("\">")
                .Append(WebUtility.HtmlEncode(p.Nombre)).Append("</a> — $ ")
                .Append(WebUtility.HtmlEncode(p.Precio.ToString("N2", Ar))).Append("</li>");
        }
        cuerpo.Append("</ul>");
        return Html(nombre, descripcion, urlTienda, urlLogo, cuerpo.ToString(), local.EsDemo);
    }

    public static string Producto(ProductoTienda producto, string nombreLocal, string urlProducto, string urlTienda, string? urlImagen, bool noIndex = false)
    {
        var titulo = $"{producto.Nombre} · {nombreLocal}";
        var descripcion = DescripcionProducto(producto, nombreLocal);
        var cuerpo = new StringBuilder();
        cuerpo.Append("<h1>").Append(WebUtility.HtmlEncode(producto.Nombre)).Append("</h1>");
        cuerpo.Append("<p>$ ").Append(WebUtility.HtmlEncode(producto.Precio.ToString("N2", Ar))).Append("</p>");
        if (!string.IsNullOrWhiteSpace(producto.Descripcion))
            cuerpo.Append("<p>").Append(WebUtility.HtmlEncode(producto.Descripcion)).Append("</p>");
        cuerpo.Append("<p><a href=\"").Append(WebUtility.HtmlEncode(urlTienda)).Append("\">")
            .Append(WebUtility.HtmlEncode(nombreLocal)).Append("</a></p>");
        cuerpo.Append("<p><a href=\"").Append(WebUtility.HtmlEncode(urlProducto)).Append("\">")
            .Append(WebUtility.HtmlEncode(producto.Nombre)).Append("</a></p>");
        return Html(titulo, descripcion, urlProducto, urlImagen, cuerpo.ToString(), noIndex);
    }

    /// <summary>Corta a 160 caracteres sin partir una palabra.</summary>
    public static string Descripcion(string? texto)
    {
        var valor = (texto ?? "").Trim();
        if (valor.Length <= MaximoDescripcion)
            return valor;
        var corte = valor[..MaximoDescripcion];
        var ultimo = corte.LastIndexOf(' ');
        if (ultimo > MaximoDescripcion / 2)
            corte = corte[..ultimo];
        return corte.TrimEnd() + "…";
    }

    public static string DescripcionTienda(string nombre, string? direccion)
    {
        var dir = (direccion ?? "").Trim();
        return string.IsNullOrEmpty(dir)
            ? Descripcion($"Pedí online en {nombre}.")
            : Descripcion($"Pedí online en {nombre}. {dir}.");
    }

    public static string DescripcionProducto(ProductoTienda producto, string nombreLocal)
    {
        if (!string.IsNullOrWhiteSpace(producto.Descripcion))
            return Descripcion(producto.Descripcion);
        return Descripcion($"{producto.Nombre} a $ {producto.Precio.ToString("N2", Ar)} en {nombreLocal}. Pedí online.");
    }

    /// <summary>Compatibilidad con el HTML viejo (solo nombre, url y logo).</summary>
    public static string Html(string nombre, string urlTienda, string? urlLogo) =>
        Tienda(new Local { Nombre = nombre }, urlTienda, urlLogo, []);
}
