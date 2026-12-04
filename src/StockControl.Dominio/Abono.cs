namespace StockControl.Dominio;

public class Abono
{
    public const string Pendiente = "pendiente";
    public const string Aprobado = "aprobado";
    public const string Rechazado = "rechazado";
    public const string Anulado = "anulado";

    public const string OrigenMp = "mp";
    public const string OrigenDebito = "debito";
    public const string OrigenAdmin = "admin";
    /// <summary>Pago único de la deuda de gestión. No renueva el mes.</summary>
    public const string OrigenGestion = "gestion";
    /// <summary>El admin saldó la deuda sin Mercado Pago. No renueva el mes.</summary>
    public const string OrigenGestionAdmin = "gestion_admin";
    /// <summary>Mes acreditado por un corte gratuito. No cobró Mercado Pago.</summary>
    public const string OrigenCompensacion = "compensacion";

    public const string Reembolsado = "reembolsado";

    public int Id { get; set; }
    public int IdLocal { get; set; }
    public int? IdPlan { get; set; }
    /// <summary>Meses que suma este pago. 1 el mes, 12 el año.</summary>
    public int Meses { get; set; } = 1;
    public decimal Importe { get; set; }
    /// <summary>Lo restado por un corte. 0 si no hubo.</summary>
    public decimal Descuento { get; set; }
    public string Estado { get; set; } = Pendiente;
    public string EstadoAnterior { get; set; } = "";
    public string Origen { get; set; } = OrigenMp;
    public string Canal { get; set; } = "";
    public string? IdPreferenciaMp { get; set; }
    public string? UrlPago { get; set; }
    public string? IdPagoMp { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public DateTimeOffset? FechaAcreditacion { get; set; }
    public DateTimeOffset? VenceAnterior { get; set; }
    public DateTimeOffset? VenceNuevo { get; set; }
}
