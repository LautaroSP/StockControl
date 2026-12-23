namespace StockControl.Dominio;

/// <summary>Franja con un mensaje corto arriba de la tienda pública. Vacío: no hay barra.</summary>
public static class ServicioBarraAvisoTienda
{
    public const int LargoMaximo = 120;

    public static void Asignar(Local local, string? mensaje, string? color)
    {
        var limpio = Limpiar(mensaje);
        if (limpio.Length > LargoMaximo)
            throw new ErrorNegocio($"El mensaje de la barra admite hasta {LargoMaximo} caracteres.");
        var colorLimpio = ServicioPaletaTienda.Normalizar(color);
        local.MensajeBarraTienda = limpio;
        local.ColorBarraTienda = colorLimpio;
    }

    public static bool Tiene(Local local) => !string.IsNullOrWhiteSpace(local.MensajeBarraTienda);

    /// <summary>Sin color propio la barra usa el color de los botones, con texto blanco.</summary>
    public static bool TextoClaro(Local local) =>
        local.ColorBarraTienda == null || ServicioPaletaTienda.TextoClaro(local.ColorBarraTienda);

    static string Limpiar(string? mensaje) =>
        (mensaje ?? "").ReplaceLineEndings(" ").Trim();
}
