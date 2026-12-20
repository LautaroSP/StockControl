using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioFondoCajaTests
{
    [Fact]
    public void Apertura_permite_monto_cero_y_varios_medios()
    {
        var (apertura, lineas) = ServicioFondoCaja.CrearApertura(
            1, 1, 5, "lautaro", DateTimeOffset.UtcNow,
            [(1, "Efectivo", 0m), (2, "Mercado Pago", 12500.556m)]);

        Assert.Equal(1, apertura.NroCaja);
        Assert.Null(apertura.IdCierre);
        Assert.Equal(2, lineas.Count);
        Assert.Equal(0m, lineas[0].Importe);
        Assert.Equal(12500.56m, lineas[1].Importe);
        Assert.All(lineas, l => Assert.Equal(ServicioFondoCaja.Apertura, l.Tipo));
    }

    [Fact]
    public void Cierre_crea_lineas_vinculadas_al_cierre()
    {
        var lineas = ServicioFondoCaja.CrearCierre(1, 9, 2, [(1, "Efectivo", 5000m)]);

        Assert.Single(lineas);
        Assert.Equal(ServicioFondoCaja.Cierre, lineas[0].Tipo);
        Assert.Equal(9, lineas[0].IdCierre);
        Assert.Equal(2, lineas[0].NroCaja);
    }

    [Fact]
    public void Importe_negativo_se_rechaza()
    {
        Assert.Throws<ErrorNegocio>(() => ServicioFondoCaja.Validar([(1, "Efectivo", -10m)]));
    }

    [Fact]
    public void Medios_repetidos_se_rechazan()
    {
        Assert.Throws<ErrorNegocio>(() => ServicioFondoCaja.Validar([(1, "Efectivo", 100m), (1, "Efectivo", 200m)]));
    }
}
