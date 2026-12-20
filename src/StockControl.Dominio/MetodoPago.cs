namespace StockControl.Dominio;

public class MetodoPago
{
    public int Id { get; set; }
    public int IdLocal { get; set; }
    public string Descripcion { get; set; } = "";
    public bool Activo { get; set; } = true;
    /// <summary>manual, qr_impreso, qr_pantalla o point.</summary>
    public string Integracion { get; set; } = IntegracionPago.Manual;
    /// <summary>0 = sin descuento. De 1 a 99, porcentaje del total si este medio paga la venta sola.</summary>
    public int DescuentoPorcentaje { get; set; }
    /// <summary>0 = sin recargo. De 1 a 100, aumento porcentual por producto si este medio paga la venta sola.</summary>
    public int RecargoPorcentaje { get; set; }
}
