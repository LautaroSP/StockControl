namespace StockControl.Dominio;

/// <summary>Hasta 3 frases cortas que la ficha de la tienda muestra con un tilde.</summary>
public static class ServicioClavesProducto
{
    public const int Maximo = 3;
    public const int LargoMaximo = 60;
    public const int LargoColumna = 200;
    const char Separador = '\n';

    public static void Asignar(Producto producto, IEnumerable<string?>? claves)
    {
        if (!producto.Publicado)
            throw new ErrorNegocio($"«{producto.Nombre}» tiene que estar publicado para cargarle claves.");
        var limpias = (claves ?? [])
            .Select(c => (c ?? "").ReplaceLineEndings(" ").Trim())
            .Where(c => c.Length > 0)
            .ToList();
        if (limpias.Count > Maximo)
            throw new ErrorNegocio($"Un producto admite hasta {Maximo} claves.");
        if (limpias.Any(c => c.Length > LargoMaximo))
            throw new ErrorNegocio($"Cada clave admite hasta {LargoMaximo} caracteres.");
        producto.ClavesTienda = string.Join(Separador, limpias);
    }

    public static IReadOnlyList<string> Leer(Producto producto) =>
        producto.ClavesTienda.Split(Separador, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
