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

    public bool EsGenerico => Codigo.StartsWith("GENERIC-", StringComparison.OrdinalIgnoreCase);
}
