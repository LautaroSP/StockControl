namespace StockControl.Dominio;

/// <summary>Tarjetas de cantidad en la ficha del producto a partir de su oferta de tienda vigente.</summary>
public static class ServicioPacksTienda
{
    public static IReadOnlyList<PackTienda> Armar(
        Producto producto,
        Oferta? oferta,
        IReadOnlyDictionary<int, decimal> reservado,
        bool stockRigido,
        IEnumerable<TalleProducto>? talles = null,
        IReadOnlyDictionary<int, decimal>? reservadoPorTalle = null)
    {
        if (oferta == null || !EsDeCantidad(oferta.Tipo))
            return [];
        if (oferta.Lleva < 2 || oferta.Lleva > ServicioPedidosTienda.MaximoCantidad)
            return [];

        var listaTalles = producto.EsIndumentaria
            ? (talles ?? producto.Talles).OrderBy(t => t.Orden).ThenBy(t => t.Id).ToList()
            : null;
        var disponible = producto.EsIndumentaria ? 0m : ServicioPedidosTienda.Disponible(producto, reservado);

        return
        [
            Crear(producto, oferta, 1, "1 unidad", disponible, stockRigido, listaTalles, reservadoPorTalle),
            Crear(producto, oferta, oferta.Lleva, Etiqueta(oferta), disponible, stockRigido, listaTalles, reservadoPorTalle)
        ];
    }

    static bool EsDeCantidad(string tipo) =>
        tipo is TipoOferta.LlevaPaga or TipoOferta.PrecioDesde or TipoOferta.PrecioExacto;

    static string Etiqueta(Oferta oferta) => oferta.Tipo switch
    {
        TipoOferta.LlevaPaga => $"Llevás {oferta.Lleva}, pagás {oferta.Paga}",
        TipoOferta.PrecioDesde => $"Llevás {oferta.Lleva} o más",
        TipoOferta.PrecioExacto => $"Pack de {oferta.Lleva}",
        _ => $"{oferta.Lleva} unidades"
    };

    static PackTienda Crear(
        Producto producto, Oferta oferta, int cantidad, string etiqueta, decimal disponible, bool stockRigido,
        List<TalleProducto>? talles, IReadOnlyDictionary<int, decimal>? reservadoPorTalle)
    {
        var listaTotal = producto.Precio * cantidad;
        var unitario = ServicioOfertas.PrecioUnitarioConOferta(oferta, producto.Precio, cantidad);
        var cobradas = ServicioOfertas.CantidadCobrada(oferta, cantidad);
        var importe = Math.Round(unitario * cobradas, 2, MidpointRounding.AwayFromZero);
        var ahorro = Math.Max(0m, listaTotal - importe);

        if (talles != null)
        {
            var conStock = talles
                .Where(t =>
                {
                    var disp = ServicioTalles.Disponible(t, reservadoPorTalle);
                    return disp > 0 && (!stockRigido || disp >= cantidad);
                })
                .Select(t => t.Id)
                .ToList();
            return new(cantidad, etiqueta, importe, ahorro, conStock.Count > 0, conStock);
        }

        var hayStock = disponible > 0 && (!stockRigido || disponible >= cantidad);
        return new(cantidad, etiqueta, importe, ahorro, hayStock);
    }
}
