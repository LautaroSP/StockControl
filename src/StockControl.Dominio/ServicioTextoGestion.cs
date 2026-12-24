namespace StockControl.Dominio;

/// <summary>Texto público de la gestión por pedido de la tienda. Lo escribe el admin de plataforma.</summary>
public static class ServicioTextoGestion
{
    public const int LargoMaximo = 200;

    public const string PorDefecto =
        "Por cada pedido concretado hay una gestión. El dueño elige si la paga él o el comprador. Un pedido cancelado no la paga.";

    public static string Validar(string? texto)
    {
        var limpio = (texto ?? "").Trim();
        if (limpio.Length == 0)
            throw new ErrorNegocio("Escribí el texto de la gestión.");
        if (limpio.Length > LargoMaximo)
            throw new ErrorNegocio($"El texto de la gestión admite hasta {LargoMaximo} caracteres.");
        return limpio;
    }

    public static string Mostrar(string? guardado) =>
        string.IsNullOrWhiteSpace(guardado) ? PorDefecto : guardado;
}
