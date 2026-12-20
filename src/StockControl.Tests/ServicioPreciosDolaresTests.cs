using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioPreciosDolaresTests
{
    [Fact]
    public void Producto_en_dolares_calcula_costo_y_precio_a_dos_decimales()
    {
        var p = new Producto { EnDolares = true, CostoUsd = 2.45m, PrecioUsd = 3.85m };

        ServicioPreciosDolares.AplicarAProducto(p, 1250.50m);

        Assert.Equal(3063.73m, p.Costo);
        Assert.Equal(4814.43m, p.Precio);
    }

    [Fact]
    public void Recalcular_solo_toca_productos_en_dolares()
    {
        var enUsd = new Producto { EnDolares = true, CostoUsd = 10m, PrecioUsd = 15m };
        var enArs = new Producto { EnDolares = false, Costo = 5000m, Precio = 8000m };

        var actualizados = ServicioPreciosDolares.RecalcularTodos([enUsd, enArs], 1200m, "lautaro");

        Assert.Equal(1, actualizados);
        Assert.Equal(12000m, enUsd.Costo);
        Assert.Equal(18000m, enUsd.Precio);
        Assert.Equal(5000m, enArs.Costo);
        Assert.Equal(8000m, enArs.Precio);
    }

    [Fact]
    public void Cotizacion_cero_o_negativa_se_rechaza()
    {
        Assert.Throws<ErrorNegocio>(() => ServicioPreciosDolares.ValidarCotizacion(0));
        Assert.Throws<ErrorNegocio>(() => ServicioPreciosDolares.ValidarCotizacion(-100));
    }
}
