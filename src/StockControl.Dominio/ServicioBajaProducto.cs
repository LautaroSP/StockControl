namespace StockControl.Dominio;

/// <summary>Borrar un producto. Las ventas guardan código y nombre, así que el historial no se pierde.</summary>
public static class ServicioBajaProducto
{
    public static readonly string[] EstadosPedidoAbierto =
        [ServicioPedidosTienda.Nuevo, ServicioPedidosTienda.Preparando, ServicioPedidosTienda.Listo];

    public static void Validar(Producto producto, bool enPedidoTienda, bool enPedidoEspera, bool enCombo)
    {
        if (producto.EsGenerico)
            throw new ErrorNegocio("Los productos genéricos no se borran.");
        if (enPedidoTienda)
            throw new ErrorNegocio("Está en un pedido de la tienda sin entregar. Entregalo o cancelalo antes de borrar.");
        if (enPedidoEspera)
            throw new ErrorNegocio("Está en un pedido en espera de la caja. Cobralo o borralo antes.");
        if (enCombo)
            throw new ErrorNegocio("Está en un combo. Sacalo del combo antes de borrar.");
    }
}
