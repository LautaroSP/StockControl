namespace StockControl.Dominio;

public class Ajuste
{
    public const string TelefonoVentas = "TelefonoVentas";
    public const string EmailVentas = "EmailVentas";
    public const string FormularioContacto = "FormularioContacto";
    public const string PrecioDominioPropio = "PrecioDominioPropio";
    public const int PrecioDominioPropioPorDefecto = 5000;
    public const string TextoGestion = "TextoGestion";

    public string Clave { get; set; } = "";
    public string Valor { get; set; } = "";
}
