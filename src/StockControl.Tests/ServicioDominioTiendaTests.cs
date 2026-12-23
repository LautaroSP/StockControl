using StockControl.Dominio;
using Xunit;

namespace StockControl.Tests;

public class ServicioDominioTiendaTests
{
    [Theory]
    [InlineData("https://www.SuTienda.com.ar/", "sutienda.com.ar")]
    [InlineData("http://sutienda.com.ar/algo", "sutienda.com.ar")]
    [InlineData("  WWW.Mi-Local.COM  ", "mi-local.com")]
    public void NormalizarDominio_quita_protocolo_www_y_pasa_a_minusculas(string entrada, string esperado)
    {
        Assert.Equal(esperado, ServicioDominioTienda.NormalizarDominio(entrada));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NormalizarDominio_vacio_devuelve_null(string? entrada)
    {
        Assert.Null(ServicioDominioTienda.NormalizarDominio(entrada));
    }

    [Theory]
    [InlineData("189.12.85.188")]
    [InlineData("localhost")]
    [InlineData("tiendacaja.io")]
    [InlineData("algo.tiendacaja.io")]
    [InlineData("sinpunto")]
    [InlineData("con espacio.com")]
    public void NormalizarDominio_rechaza_ip_localhost_y_tiendacaja(string entrada)
    {
        Assert.Throws<ErrorNegocio>(() => ServicioDominioTienda.NormalizarDominio(entrada));
    }

    [Fact]
    public void ValidarMetaPixel_acepta_digitos_y_rechaza_letras()
    {
        Assert.Equal("", ServicioDominioTienda.ValidarMetaPixel("  "));
        Assert.Equal("123456789012345", ServicioDominioTienda.ValidarMetaPixel(" 123456789012345 "));
        Assert.Throws<ErrorNegocio>(() => ServicioDominioTienda.ValidarMetaPixel("12345"));
        Assert.Throws<ErrorNegocio>(() => ServicioDominioTienda.ValidarMetaPixel("1234567890abc"));
    }

    [Fact]
    public void ValidarGoogleAnalytics_acepta_formato_G_y_rechaza_invalido()
    {
        Assert.Equal("", ServicioDominioTienda.ValidarGoogleAnalytics(""));
        Assert.Equal("G-ABC1234567", ServicioDominioTienda.ValidarGoogleAnalytics(" g-abc1234567 "));
        Assert.Throws<ErrorNegocio>(() => ServicioDominioTienda.ValidarGoogleAnalytics("UA-12345-1"));
        Assert.Throws<ErrorNegocio>(() => ServicioDominioTienda.ValidarGoogleAnalytics("G-12"));
    }

    [Fact]
    public void ValidarPrecioExtra_rechaza_negativo()
    {
        Assert.Equal(5000, ServicioDominioTienda.ValidarPrecioExtra(5000));
        Assert.Equal(0, ServicioDominioTienda.ValidarPrecioExtra(0));
        Assert.Throws<ErrorNegocio>(() => ServicioDominioTienda.ValidarPrecioExtra(-1));
    }
}
