using StockControl.Dominio;

namespace StockControl.Tests;

public class AjusteStockTests
{
    [Fact]
    public void Dos_cobros_a_la_vez_restan_sobre_la_base()
    {
        const decimal leida = 10;
        var restarA = AjusteStock.ARestar(leida, 9);
        var restarB = AjusteStock.ARestar(leida, 9);

        var enBase = AjusteStock.Queda(leida, restarA);
        enBase = AjusteStock.Queda(enBase, restarB);

        Assert.Equal(8, enBase);
    }

    [Fact]
    public void La_resta_no_deja_el_stock_negativo()
    {
        Assert.Equal(0, AjusteStock.Queda(1, 5));
    }
}
