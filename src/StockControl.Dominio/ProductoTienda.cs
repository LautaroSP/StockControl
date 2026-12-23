namespace StockControl.Dominio;

/// <summary>Un talle visible en la tienda: sin cantidad exacta, solo si queda.</summary>
public sealed record TalleTienda(int Id, string Talle, bool HayStock);

/// <summary>Opción seleccionable en la ficha cuando el producto tiene oferta de cantidad.</summary>
public sealed record PackTienda(
    int Cantidad, string Etiqueta, decimal Importe, decimal Ahorro, bool HayStock,
    IReadOnlyList<int>? TallesConStock = null);

/// <summary>Lo único que sale de un producto hacia la tienda pública: sin costo ni cantidad.</summary>
public sealed record ProductoTienda(
    int Id, string Codigo, string Nombre, decimal Precio, int? IdCategoria, bool HayStock,
    IReadOnlyList<ImagenTienda> Imagenes,
    string Descripcion = "", decimal PrecioLista = 0, string Oferta = "", decimal Ahorro = 0,
    bool EsIndumentaria = false, string TipoTalle = "", string EtiquetaTalle = "Talle",
    IReadOnlyList<TalleTienda>? Talles = null,
    IReadOnlyList<PackTienda>? Packs = null,
    IReadOnlyList<string>? Claves = null);
