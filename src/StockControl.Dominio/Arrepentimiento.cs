namespace StockControl.Dominio;

public class Arrepentimiento
{
    public const string Pendiente = "pendiente";
    public const string Reintegrado = "reintegrado";
    public const string Rechazado = "rechazado";

    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Local { get; set; } = "";
    public string Mensaje { get; set; } = "";
    public string Estado { get; set; } = Pendiente;
    public DateTimeOffset Creado { get; set; }
    /// <summary>Null: es del abono de StockControl y lo ve el admin. Con local: es de la tienda.</summary>
    public int? IdLocal { get; set; }
    public int? IdAbono { get; set; }
    public int? IdPedidoTienda { get; set; }
    /// <summary>Null si no hay pago ni pedido para calcular el plazo.</summary>
    public bool? DentroDePlazo { get; set; }
    public string Motivo { get; set; } = "";
    public string Nota { get; set; } = "";
    public DateTimeOffset? Resuelto { get; set; }
    public string ResueltoPor { get; set; } = "";
    public bool MailEnviado { get; set; }
}
