using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioBannerTiendaTests
{
    [Fact]
    public void Una_imagen_chica_no_se_agranda()
    {
        Assert.Equal((80, 40), ServicioBannerTienda.Dimensiones(80, 40));
    }

    [Fact]
    public void Una_imagen_grande_entra_en_1080_por_360_sin_deformarse()
    {
        Assert.Equal((1080, 216), ServicioBannerTienda.Dimensiones(2000, 400));
        Assert.Equal((720, 360), ServicioBannerTienda.Dimensiones(2000, 1000));
        Assert.Equal((1080, 360), ServicioBannerTienda.Dimensiones(1080, 360));
    }

    [Fact]
    public void Poner_guarda_el_archivo_y_el_ajuste()
    {
        var local = new Local();

        ServicioBannerTienda.Poner(local, "abc.webp", "estirado");

        Assert.Equal("abc.webp", local.BannerTienda);
        Assert.Equal(ServicioBannerTienda.Estirado, local.AjusteBanner);
    }

    [Fact]
    public void Sin_ajuste_queda_centrado_y_uno_desconocido_se_rechaza()
    {
        var local = new Local();

        ServicioBannerTienda.Poner(local, "abc.webp", null);
        Assert.Equal(ServicioBannerTienda.Centrado, local.AjusteBanner);

        Assert.Throws<ErrorNegocio>(() => ServicioBannerTienda.Ajustar(local, "arriba"));
        Assert.Equal(ServicioBannerTienda.Centrado, local.AjusteBanner);
    }

    [Fact]
    public void Ajustar_sin_banner_se_rechaza_y_quitar_vuelve_a_centrado()
    {
        var local = new Local();

        Assert.Throws<ErrorNegocio>(() => ServicioBannerTienda.Ajustar(local, ServicioBannerTienda.Izquierda));

        ServicioBannerTienda.Poner(local, "abc.webp", ServicioBannerTienda.Derecha);
        ServicioBannerTienda.Ajustar(local, " Izquierda ");
        Assert.Equal(ServicioBannerTienda.Izquierda, local.AjusteBanner);

        ServicioBannerTienda.Quitar(local);
        Assert.Null(local.BannerTienda);
        Assert.Equal(ServicioBannerTienda.Centrado, local.AjusteBanner);
    }

    [Fact]
    public void Un_ajuste_guardado_desconocido_se_lee_centrado()
    {
        Assert.Equal(ServicioBannerTienda.Centrado, ServicioBannerTienda.AjusteGuardado(null));
        Assert.Equal(ServicioBannerTienda.Centrado, ServicioBannerTienda.AjusteGuardado("raro"));
        Assert.Equal(ServicioBannerTienda.Estirado, ServicioBannerTienda.AjusteGuardado("Estirado"));
    }
}
