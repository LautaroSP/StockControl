using System.Linq.Expressions;

namespace StockControl.Dominio;

/// <summary>Un talle de un producto de indumentaria, con su stock y su código de barras opcional.</summary>
public class TalleProducto
{
    public int Id { get; set; }
    public int IdLocal { get; set; }
    public int IdProducto { get; set; }
    public string Talle { get; set; } = "";
    public int Orden { get; set; }
    public decimal Cantidad { get; set; }
    public string Codigo { get; set; } = "";
}

public static class ServicioTalles
{
    public const string Ropa = "ropa";
    public const string CalzadoArg = "calzado_arg";
    public const string CalzadoEur = "calzado_eur";
    public const string CalzadoUs = "calzado_us";
    public const string Pantalon = "pantalon";
    public const string Libre = "libre";

    public static readonly string[] Tipos = [Ropa, CalzadoArg, CalzadoEur, CalzadoUs, Pantalon, Libre];

    public const int LargoMaximoTalle = 15;
    public const int LargoMaximoCodigo = 80;

    /// <summary>Talles que precarga la ficha según el tipo. El dueño los edita: se guarda el texto.</summary>
    public static IReadOnlyList<string> Precarga(string? tipo) => (tipo ?? "").Trim().ToLowerInvariant() switch
    {
        Ropa => ["XS", "S", "M", "L", "XL", "XXL"],
        CalzadoArg => Enumerable.Range(34, 12).Select(n => n.ToString()).ToArray(),
        CalzadoEur => Enumerable.Range(35, 12).Select(n => n.ToString()).ToArray(),
        CalzadoUs => ["5", "5.5", "6", "6.5", "7", "7.5", "8", "8.5", "9", "9.5", "10", "10.5", "11", "11.5", "12", "12.5", "13"],
        Pantalon => Enumerable.Range(0, 8).Select(i => (36 + i * 2).ToString()).ToArray(),
        _ => []
    };

    /// <summary>Cómo se nombra el selector según el tipo: el calzado lleva su escala.</summary>
    public static string Etiqueta(string? tipo) => (tipo ?? "").Trim().ToLowerInvariant() switch
    {
        CalzadoArg => "Talle (ARG)",
        CalzadoEur => "Talle (EUR)",
        CalzadoUs => "Talle (US)",
        _ => "Talle"
    };

    public static string NormalizarTipo(string? tipo)
    {
        var valor = (tipo ?? "").Trim().ToLowerInvariant();
        if (!Tipos.Contains(valor))
            throw new ErrorNegocio("El tipo de talle no es válido. Elegí ropa, calzado, pantalón o libre.");
        return valor;
    }

    public static bool EsTipoValido(string? tipo) => Tipos.Contains((tipo ?? "").Trim().ToLowerInvariant());

    /// <summary>
    /// Reglas de la ficha: indumentaria no es sector, genérico ni por kilo; al menos un talle,
    /// sin talles repetidos; el código de un talle no lo usa ningún producto ni otro talle del local.
    /// <paramref name="restoTallesDelLocal"/> son los talles de otros productos.
    /// </summary>
    public static void Validar(
        Producto producto,
        IReadOnlyCollection<TalleProducto> talles,
        IReadOnlyCollection<Producto> productosDelLocal,
        IReadOnlyCollection<TalleProducto> restoTallesDelLocal)
    {
        if (!producto.EsIndumentaria)
        {
            producto.TipoTalle = "";
            return;
        }
        if (producto.ProductoSector)
            throw new ErrorNegocio("Un producto de indumentaria no puede ser sector.");
        if (producto.EsGenerico)
            throw new ErrorNegocio("Un producto de indumentaria no puede ser genérico.");
        if (producto.PrecioPorKilo > 0)
            throw new ErrorNegocio("Un producto de indumentaria no tiene precio por kilo.");
        producto.TipoTalle = NormalizarTipo(producto.TipoTalle);
        if (talles.Count == 0)
            throw new ErrorNegocio("Un producto de indumentaria necesita al menos un talle.");

        var textos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var codigosProductos = productosDelLocal.Select(p => p.Codigo).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var codigosOtrosTalles = restoTallesDelLocal
            .Select(t => (t.Codigo ?? "").Trim())
            .Where(c => c.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var t in talles)
        {
            var texto = (t.Talle ?? "").Trim();
            if (texto.Length == 0)
                throw new ErrorNegocio("Cada talle necesita un nombre.");
            if (texto.Length > LargoMaximoTalle)
                throw new ErrorNegocio($"El talle «{texto}» admite hasta {LargoMaximoTalle} caracteres.");
            t.Talle = texto;
            if (!textos.Add(texto))
                throw new ErrorNegocio($"El talle «{texto}» está repetido.");
            if (t.Cantidad < 0)
                throw new ErrorNegocio($"La cantidad del talle «{texto}» no puede ser negativa.");
            var codigo = (t.Codigo ?? "").Trim();
            if (codigo.Length > LargoMaximoCodigo)
                throw new ErrorNegocio($"El código del talle «{texto}» admite hasta {LargoMaximoCodigo} caracteres.");
            t.Codigo = codigo;
            if (codigo.Length == 0)
                continue;
            if (!codigos.Add(codigo))
                throw new ErrorNegocio($"El código «{codigo}» está repetido entre los talles.");
            if (codigosProductos.Contains(codigo))
                throw new ErrorNegocio($"El código «{codigo}» ya lo usa un producto.");
            if (codigosOtrosTalles.Contains(codigo))
                throw new ErrorNegocio($"El código «{codigo}» ya lo usa otro talle.");
        }
    }

    public static decimal Suma(IEnumerable<TalleProducto> talles) => talles.Sum(t => t.Cantidad);

    /// <summary>El stock del producto de indumentaria es la suma de sus talles.</summary>
    public static void SincronizarStock(Producto producto, IEnumerable<TalleProducto> talles) =>
        producto.Cantidad = Suma(talles);

    /// <summary>El código escaneado es el del producto o el de uno de sus talles. Expresión: EF la traduce a SQL.</summary>
    public static Expression<Func<Producto, bool>> TieneCodigo(string codigo) =>
        p => p.Codigo == codigo || p.Talles.Any(t => t.Codigo == codigo);

    public static TalleProducto? Buscar(Producto producto, int? idTalleProducto) =>
        idTalleProducto is > 0
            ? producto.Talles.FirstOrDefault(t => t.Id == idTalleProducto.Value)
            : null;

    public static decimal Disponible(TalleProducto talle, IReadOnlyDictionary<int, decimal>? reservadoPorTalle) =>
        talle.Cantidad - (reservadoPorTalle?.GetValueOrDefault(talle.Id) ?? 0);

    public static string NombreConTalle(string nombre, string? talle) =>
        string.IsNullOrWhiteSpace(talle) ? nombre : $"{nombre} · {talle.Trim()}";
}
