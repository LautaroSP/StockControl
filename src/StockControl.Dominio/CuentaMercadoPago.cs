namespace StockControl.Dominio;

/// <summary>Tokens de la cuenta de Mercado Pago del local, una por app de MP. Van cifrados.</summary>
public class CuentaMercadoPago
{
    public int IdLocal { get; set; }
    /// <summary>App de MP que autorizó el local. Ver <see cref="AppMercadoPago"/>.</summary>
    public string App { get; set; } = AppMercadoPago.Mostrador;
    public string TokenAcceso { get; set; } = "";
    public string TokenRenovacion { get; set; } = "";
    public DateTimeOffset Vence { get; set; }
    public string IdUsuarioMp { get; set; } = "";
}

/// <summary>Mostrador: QR y tienda. Point: lectores. MP no deja que una app de QR use la API de terminales.</summary>
public static class AppMercadoPago
{
    public const string Mostrador = "mostrador";
    public const string Point = "point";

    public static bool Valida(string? app) => app is Mostrador or Point;

    public static string DeModo(string modo) => modo == IntegracionPago.Point ? Point : Mostrador;
}
