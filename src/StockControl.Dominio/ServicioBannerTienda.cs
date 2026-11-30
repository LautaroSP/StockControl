namespace StockControl.Dominio;

/// <summary>
/// Banner de la tienda. Entra en 1080 × 360 (3:1) sin deformarse ni agrandarse.
/// Cómo se muestra lo elige el local: estirado ocupa el ancho de la pantalla; el resto queda al tamaño real.
/// </summary>
public static class ServicioBannerTienda
{
    public const int AnchoMaximo = 1080;
    public const int AltoMaximo = 360;

    public const string Estirado = "estirado";
    public const string Centrado = "centrado";
    public const string Izquierda = "izquierda";
    public const string Derecha = "derecha";

    public static (int Ancho, int Alto) Dimensiones(int ancho, int alto) =>
        ServicioImagenesTienda.Dimensiones(ancho, alto, AnchoMaximo, AltoMaximo);

    /// <summary>Lo guardado. Vacío o desconocido se lee como centrado, para no romper una tienda ya abierta.</summary>
    public static string AjusteGuardado(string? ajuste)
    {
        var valor = (ajuste ?? "").Trim().ToLowerInvariant();
        return valor is Estirado or Izquierda or Derecha ? valor : Centrado;
    }

    public static string ExigirAjuste(string? ajuste)
    {
        var valor = (ajuste ?? "").Trim().ToLowerInvariant();
        if (valor is Estirado or Centrado or Izquierda or Derecha) return valor;
        throw new ErrorNegocio("Elegí si el banner se estira, o si queda centrado, a la izquierda o a la derecha.");
    }

    public static void Poner(Local local, string archivo, string? ajuste)
    {
        if (string.IsNullOrWhiteSpace(archivo))
            throw new ErrorNegocio("Falta el archivo del banner.");
        local.BannerTienda = archivo;
        local.AjusteBanner = string.IsNullOrWhiteSpace(ajuste) ? Centrado : ExigirAjuste(ajuste);
    }

    public static void Ajustar(Local local, string? ajuste)
    {
        if (local.BannerTienda == null)
            throw new ErrorNegocio("Subí un banner antes de elegir cómo se muestra.");
        local.AjusteBanner = ExigirAjuste(ajuste);
    }

    public static void Quitar(Local local)
    {
        local.BannerTienda = null;
        local.AjusteBanner = Centrado;
    }
}
