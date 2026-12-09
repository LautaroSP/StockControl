using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioSitemapTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 9, 15, 0, 0, TimeSpan.Zero);

    private static Local Abierta(int id = 1, string alias = "almagro") => new()
    {
        IdLocal = id,
        Nombre = "Almagro",
        Activo = true,
        AliasTienda = alias,
        EstadoTienda = ServicioTienda.Activa,
        EstadoAbono = ServicioAbono.AlDia,
        Vence = Ahora.AddDays(20),
        Direccion = "Calle 1"
    };

    [Fact]
    public void Sitemap_usa_urls_absolutas_con_https_del_host()
    {
        var xml = ServicioSitemap.Sitemap("stockcontrol.com.ar");
        Assert.Contains("<loc>https://stockcontrol.com.ar/</loc>", xml);
        Assert.Contains("<loc>https://stockcontrol.com.ar/contacto</loc>", xml);
        Assert.Contains("<loc>https://stockcontrol.com.ar/preguntas</loc>", xml);
        Assert.Contains("<loc>https://stockcontrol.com.ar/tiendas</loc>", xml);
        Assert.DoesNotContain("<loc>/", xml);
    }

    [Fact]
    public void Sitemap_no_incluye_el_login()
    {
        Assert.DoesNotContain("/login<", ServicioSitemap.Sitemap("stockcontrol.com.ar"));
    }

    [Fact]
    public void Local_usa_http()
    {
        Assert.Equal("http://localhost:4200", ServicioSitemap.Base("localhost:4200"));
    }

    [Fact]
    public void Host_raro_no_entra_al_xml()
    {
        var xml = ServicioSitemap.Sitemap("evil.com\"><script>");
        Assert.DoesNotContain("<script>", xml);
        Assert.Contains("http://localhost/", xml);
    }

    [Fact]
    public void Robots_bloquea_el_panel_y_los_links_de_pedido()
    {
        var robots = ServicioSitemap.Robots("stockcontrol.com.ar");
        Assert.Contains("Disallow: /caja\n", robots);
        Assert.Contains("Disallow: /tienda/*/pedido/\n", robots);
        Assert.DoesNotContain("Disallow: /tienda/\n", robots);
        Assert.Contains("Sitemap: https://stockcontrol.com.ar/sitemap.xml", robots);
    }

    [Fact]
    public void Robots_bloquea_el_carrito_de_la_tienda()
    {
        Assert.Contains("Disallow: /tienda/*/carrito\n", ServicioSitemap.Robots("stockcontrol.com.ar"));
    }

    [Fact]
    public void Sitemap_incluye_tienda_en_catalogo_y_sus_fichas()
    {
        var rutas = ServicioSitemap.RutasTienda(
            [new TiendaSitemap(Abierta(), false, true, [10, 2])], Ahora);
        Assert.Equal(["/tienda/almagro", "/tienda/almagro/producto/2", "/tienda/almagro/producto/10"], rutas);

        var xml = ServicioSitemap.Sitemap("stockcontrol.com.ar", rutas);
        Assert.Contains("<loc>https://stockcontrol.com.ar/tienda/almagro</loc>", xml);
        Assert.Contains("<loc>https://stockcontrol.com.ar/tienda/almagro/producto/2</loc>", xml);
    }

    [Fact]
    public void Sitemap_no_incluye_tienda_pausada_ni_cerrada()
    {
        var pausada = Abierta(1, "pausa");
        pausada.EstadoTienda = ServicioTienda.Pausada;
        var vencida = Abierta(2, "vence");
        vencida.EstadoAbono = ServicioAbono.Vencido;
        vencida.Vence = Ahora.AddDays(-10);

        var rutas = ServicioSitemap.RutasTienda(
        [
            new TiendaSitemap(pausada, false, true, [1]),
            new TiendaSitemap(vencida, false, true, [1])
        ], Ahora);

        Assert.Empty(rutas);
    }

    [Fact]
    public void Sitemap_no_incluye_tienda_sin_cuit_ni_con_gestion_vencida()
    {
        var sinCuit = Abierta(1, "sincuit");
        var conGestion = Abierta(2, "gestion");

        var rutas = ServicioSitemap.RutasTienda(
        [
            new TiendaSitemap(sinCuit, false, false, [1]),
            new TiendaSitemap(conGestion, true, true, [1])
        ], Ahora);

        Assert.Empty(rutas);
    }

    [Fact]
    public void Sitemap_corta_fichas_por_tienda_en_el_tope()
    {
        var ids = Enumerable.Range(1, ServicioSitemap.MaximoFichasPorTienda + 20).ToList();
        var rutas = ServicioSitemap.RutasTienda([new TiendaSitemap(Abierta(), false, true, ids)], Ahora);
        Assert.Equal(1 + ServicioSitemap.MaximoFichasPorTienda, rutas.Count);
        Assert.Equal("/tienda/almagro", rutas[0]);
        Assert.Equal($"/tienda/almagro/producto/{ServicioSitemap.MaximoFichasPorTienda}", rutas[^1]);
    }

    [Fact]
    public void Sitemap_corta_en_el_maximo_de_urls_con_las_tiendas_primero()
    {
        var cupo = ServicioSitemap.MaximoUrls - ServicioSitemap.RutasPublicas.Length;
        // Muchas tiendas: entran todas primero; las fichas llenan el resto y se cortan.
        var tiendas = Enumerable.Range(1, 20)
            .Select(i => new TiendaSitemap(
                Abierta(i, $"t{i}"), false, true,
                Enumerable.Range(1, ServicioSitemap.MaximoFichasPorTienda).ToList()))
            .ToList();
        var rutas = ServicioSitemap.RutasTienda(tiendas, Ahora);

        Assert.Equal(cupo, rutas.Count);
        Assert.Equal(20, rutas.Count(r => !r.Contains("/producto/")));
        Assert.Contains("/tienda/t1", rutas);
        Assert.Contains("/tienda/t20", rutas);
        Assert.True(rutas.Count(r => r.StartsWith("/tienda/t1/producto/")) > 0);
    }
}
