namespace StockControl.Dominio;

/// <summary>Políticas de devolución o cambio del local. Vacío: no se muestran. Opcionales; no reemplazan el arrepentimiento.</summary>
public static class ServicioPoliticasDevolucion
{
    public const int LargoMaximo = 4000;

    public static void Asignar(Local local, string? texto)
    {
        var limpio = (texto ?? "").Trim();
        if (limpio.Length > LargoMaximo)
            throw new ErrorNegocio($"Las políticas de devolución admiten hasta {LargoMaximo} caracteres.");
        local.PoliticasDevolucion = limpio;
    }

    public static bool Tiene(Local local) => !string.IsNullOrWhiteSpace(local.PoliticasDevolucion);

    /// <summary>Texto público o vacío si no hay políticas.</summary>
    public static string Publico(Local local) => Tiene(local) ? local.PoliticasDevolucion.Trim() : "";
}
