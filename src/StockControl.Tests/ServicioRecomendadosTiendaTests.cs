using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioRecomendadosTiendaTests
{
    private static ProductoTienda Producto(int id, bool hayStock = true) =>
        new(id, $"COD-{id}", $"Producto {id}", 1000m, null, hayStock, []);

    [Fact]
    public void ParaCarrito_saca_los_que_ya_estan_en_el_carrito()
    {
        var destacados = new[] { Producto(1), Producto(2), Producto(3) };

        var sugeridos = ServicioRecomendadosTienda.ParaCarrito(destacados, [2]);

        Assert.Equal([1, 3], sugeridos.Select(p => p.Id));
    }

    [Fact]
    public void ParaCarrito_saca_los_sin_stock()
    {
        var destacados = new[] { Producto(1, hayStock: false), Producto(2) };

        var sugeridos = ServicioRecomendadosTienda.ParaCarrito(destacados, []);

        Assert.Equal([2], sugeridos.Select(p => p.Id));
    }

    [Fact]
    public void ParaCarrito_devuelve_hasta_tres()
    {
        var destacados = Enumerable.Range(1, 6).Select(id => Producto(id));

        var sugeridos = ServicioRecomendadosTienda.ParaCarrito(destacados, [1]);

        Assert.Equal([2, 3, 4], sugeridos.Select(p => p.Id));
    }

    [Fact]
    public void ParaCarrito_sin_destacados_devuelve_vacio()
    {
        var sugeridos = ServicioRecomendadosTienda.ParaCarrito([], [1]);

        Assert.Empty(sugeridos);
    }

    [Fact]
    public void ParaFicha_saca_el_producto_actual_y_devuelve_hasta_cuatro()
    {
        var destacados = Enumerable.Range(1, 6).Select(id => Producto(id));

        var sugeridos = ServicioRecomendadosTienda.ParaFicha(destacados, 2);

        Assert.Equal([1, 3, 4, 5], sugeridos.Select(p => p.Id));
    }
}
