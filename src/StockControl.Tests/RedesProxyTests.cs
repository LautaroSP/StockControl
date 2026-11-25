using StockControl.Dominio;

namespace StockControl.Tests;

public class RedesProxyTests
{
    [Fact]
    public void Sin_redes_no_se_confia_en_el_proxy()
    {
        Assert.Empty(RedesProxy.Leer(null));
        Assert.Empty(RedesProxy.Leer(""));
        Assert.Empty(RedesProxy.Leer("   "));
    }

    [Fact]
    public void Una_red_concreta_se_acepta()
    {
        var redes = RedesProxy.Leer("172.16.0.0/12");

        Assert.Equal("172.16.0.0/12", Assert.Single(redes));
    }

    [Fact]
    public void Toda_la_red_no_es_valida()
    {
        Assert.Throws<InvalidOperationException>(() => RedesProxy.Leer("0.0.0.0/0"));
    }
}
