namespace StockControl.Dominio;

public class Producto
{
    public int Id { get; set; }
    public int IdLocal { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public decimal Cantidad { get; set; }
    public decimal Costo { get; set; }
    public decimal Precio { get; set; }
    public bool ProductoSector { get; set; }
    public decimal PrecioPorKilo { get; set; }
    public int IdGrupoProducto { get; set; }
    public int? IdCategoria { get; set; }
    public int IdProveedor { get; set; }
    public bool GananciaIndividual { get; set; }
    public decimal ValorGanancia { get; set; }
    public DateTimeOffset? FechaModificacion { get; set; }
    public string UsuarioModificacion { get; set; } = "";
    public bool Publicado { get; set; }
    /// <summary>Sale en el carrusel de la tienda. Como máximo ServicioCatalogoTienda.MaximoDestacados, y solo si está publicado.</summary>
    public bool Destacado { get; set; }
    /// <summary>Texto plano opcional para la ficha de la tienda. Hasta ServicioCatalogoTienda.LargoMaximoDescripcion.</summary>
    public string? Descripcion { get; set; }
    /// <summary>Hasta 3 frases para la ficha de la tienda, separadas por salto de línea. Ver ServicioClavesProducto.</summary>
    public string ClavesTienda { get; set; } = "";
    /// <summary>Se vende por talle: el stock es la suma de <see cref="Talles"/>.</summary>
    public bool EsIndumentaria { get; set; }
    /// <summary>ropa, calzado_arg, calzado_eur, calzado_us, pantalon o libre. Vacío si no es indumentaria.</summary>
    public string TipoTalle { get; set; } = "";
    public bool EnDolares { get; set; }
    public decimal? CostoUsd { get; set; }
    public decimal? PrecioUsd { get; set; }
    public List<TalleProducto> Talles { get; set; } = new();

    public bool EsGenerico => Codigo.StartsWith("GENERIC-", StringComparison.OrdinalIgnoreCase);
}
