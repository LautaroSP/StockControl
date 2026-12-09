using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioOpenGraphTiendaTests
{
    private static Local LocalPepe() => new()
    {
        Nombre = "Don Pepe",
        Direccion = "Calle Falsa 123",
        Horario = "9 a 20",
        AliasTienda = "pepe"
    };

    private static ProductoTienda Producto(string nombre = "Aire 3000", decimal precio = 450000, string descripcion = "") =>
        new(7, "779", nombre, precio, null, true, [], descripcion, precio, "", 0);

    [Fact]
    public void Open_graph_escapa_nombre_y_omite_imagen_sin_logo()
    {
        var html = ServicioOpenGraphTienda.Html("Don <Pepe> & \"Hijos\"", "https://x.com/tienda/pepe", null);

        Assert.Contains("Don &lt;Pepe&gt; &amp; &quot;Hijos&quot;", html);
        Assert.DoesNotContain("<Pepe>", html);
        Assert.DoesNotContain("og:image", html);
        Assert.Contains("og:title", html);
    }

    [Fact]
    public void Open_graph_incluye_logo_cuando_hay()
    {
        var html = ServicioOpenGraphTienda.Html("Pepe", "https://x.com/tienda/pepe", "https://x.com/api/tienda/pepe/logo");

        Assert.Contains("og:image\" content=\"https://x.com/api/tienda/pepe/logo", html);
    }

    [Fact]
    public void Tienda_arma_titulo_descripcion_y_canonical()
    {
        var html = ServicioOpenGraphTienda.Tienda(LocalPepe(), "https://x.com/tienda/pepe", null, []);
        var descripcion = System.Net.WebUtility.HtmlEncode(
            ServicioOpenGraphTienda.DescripcionTienda("Don Pepe", "Calle Falsa 123"));

        Assert.Contains("<title>Don Pepe</title>", html);
        Assert.Contains(descripcion, html);
        Assert.Contains("<link rel=\"canonical\" href=\"https://x.com/tienda/pepe\">", html);
        Assert.Contains("og:url\" content=\"https://x.com/tienda/pepe\"", html);
    }

    [Fact]
    public void Tienda_lista_productos_con_link_a_la_ficha()
    {
        var html = ServicioOpenGraphTienda.Tienda(LocalPepe(), "https://x.com/tienda/pepe", null, [Producto()]);

        Assert.Contains("<a href=\"https://x.com/tienda/pepe/producto/7\">Aire 3000</a>", html);
        Assert.Contains("450.000,00", html);
        Assert.Contains("<h1>Don Pepe</h1>", html);
        Assert.Contains("Calle Falsa 123", html);
        Assert.Contains("9 a 20", html);
    }

    [Fact]
    public void Producto_titulo_es_producto_y_local()
    {
        var html = ServicioOpenGraphTienda.Producto(
            Producto(), "Don Pepe", "https://x.com/tienda/pepe/producto/7", "https://x.com/tienda/pepe", null);
        var titulo = System.Net.WebUtility.HtmlEncode("Aire 3000 · Don Pepe");

        Assert.Contains($"<title>{titulo}</title>", html);
        Assert.Contains($"og:title\" content=\"{titulo}\"", html);
    }

    [Fact]
    public void Producto_sin_descripcion_usa_precio_y_local()
    {
        var html = ServicioOpenGraphTienda.Producto(
            Producto(), "Don Pepe", "https://x.com/tienda/pepe/producto/7", "https://x.com/tienda/pepe", null);
        var descripcion = System.Net.WebUtility.HtmlEncode(
            ServicioOpenGraphTienda.DescripcionProducto(Producto(), "Don Pepe"));

        Assert.Contains(descripcion, html);
    }

    [Fact]
    public void Descripcion_corta_a_160_sin_partir_palabra()
    {
        var largo = string.Join(' ', Enumerable.Repeat("palabra", 40));
        var corta = ServicioOpenGraphTienda.Descripcion(largo);

        Assert.True(corta.Length <= ServicioOpenGraphTienda.MaximoDescripcion + 1);
        Assert.EndsWith("…", corta);
        Assert.DoesNotContain("palabr…", corta);
    }

    [Fact]
    public void Html_no_tiene_meta_refresh()
    {
        var html = ServicioOpenGraphTienda.Tienda(LocalPepe(), "https://x.com/tienda/pepe", null, []);
        Assert.DoesNotContain("meta http-equiv=\"refresh\"", html);
        Assert.DoesNotContain("http-equiv=\"refresh\"", html);
    }
}
