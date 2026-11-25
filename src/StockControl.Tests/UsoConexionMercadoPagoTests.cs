using StockControl.Dominio;

namespace StockControl.Tests;

public class UsoConexionMercadoPagoTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 11, 25, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Un_uso_vencido_no_se_puede_canjear()
    {
        var uso = UsoConexionMercadoPago.Nuevo(1, 2, Ahora.AddMinutes(-16));

        Assert.False(uso.PuedeCanjear(uso.Id, Ahora));
    }

    [Fact]
    public void Un_uso_repetido_no_se_puede_canjear()
    {
        var uso = UsoConexionMercadoPago.Nuevo(1, 2, Ahora);
        uso.UsadoEn = Ahora;

        Assert.False(uso.PuedeCanjear(uso.Id, Ahora));
    }

    [Fact]
    public void Una_cookie_distinta_no_se_puede_canjear()
    {
        var uso = UsoConexionMercadoPago.Nuevo(1, 2, Ahora);

        Assert.False(uso.PuedeCanjear(Guid.NewGuid(), Ahora));
    }
}
