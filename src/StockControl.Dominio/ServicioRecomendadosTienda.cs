namespace StockControl.Dominio;

/// <summary>Qué destacados sugerir en el carrito y en la ficha del producto.</summary>
public static class ServicioRecomendadosTienda
{
    public const int MaximoEnCarrito = 3;
    public const int MaximoEnFicha = 4;

    /// <summary>Sin los que ya están en el carrito (cualquier talle) ni los sin stock.</summary>
    public static List<ProductoTienda> ParaCarrito(IEnumerable<ProductoTienda> destacados, IEnumerable<int> idsEnCarrito)
    {
        var enCarrito = idsEnCarrito.ToHashSet();
        return destacados
            .Where(p => p.HayStock && !enCarrito.Contains(p.Id))
            .Take(MaximoEnCarrito)
            .ToList();
    }

    public static List<ProductoTienda> ParaFicha(IEnumerable<ProductoTienda> destacados, int idProductoActual) =>
        destacados
            .Where(p => p.Id != idProductoActual)
            .Take(MaximoEnFicha)
            .ToList();
}
