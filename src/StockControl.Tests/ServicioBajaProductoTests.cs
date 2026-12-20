using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioBajaProductoTests
{
    static Producto Comun() => new() { Codigo = "779123", Nombre = "Yerba" };

    [Fact]
    public void Producto_sin_pendientes_se_puede_borrar()
    {
        ServicioBajaProducto.Validar(Comun(), false, false, false);
    }

    [Fact]
    public void Producto_generico_no_se_borra()
    {
        var error = Assert.Throws<ErrorNegocio>(() =>
            ServicioBajaProducto.Validar(new Producto { Codigo = "GENERIC-1" }, false, false, false));

        Assert.Contains("genéricos", error.Message);
    }

    [Fact]
    public void Producto_en_pedido_de_tienda_abierto_no_se_borra()
    {
        var error = Assert.Throws<ErrorNegocio>(() => ServicioBajaProducto.Validar(Comun(), true, false, false));

        Assert.Contains("tienda", error.Message);
    }

    [Fact]
    public void Producto_en_pedido_en_espera_no_se_borra()
    {
        var error = Assert.Throws<ErrorNegocio>(() => ServicioBajaProducto.Validar(Comun(), false, true, false));

        Assert.Contains("espera", error.Message);
    }

    [Fact]
    public void Producto_en_combo_no_se_borra()
    {
        var error = Assert.Throws<ErrorNegocio>(() => ServicioBajaProducto.Validar(Comun(), false, false, true));

        Assert.Contains("combo", error.Message);
    }

    [Fact]
    public void Pedido_entregado_o_cancelado_no_cuenta_como_abierto()
    {
        Assert.DoesNotContain(ServicioPedidosTienda.Entregado, ServicioBajaProducto.EstadosPedidoAbierto);
        Assert.DoesNotContain(ServicioPedidosTienda.Cancelado, ServicioBajaProducto.EstadosPedidoAbierto);
    }
}
