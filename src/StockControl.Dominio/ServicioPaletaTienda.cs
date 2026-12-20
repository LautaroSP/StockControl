namespace StockControl.Dominio;

/// <summary>Fondo y botones de la tienda pública. Vacío es la paleta de TiendaCaja.</summary>
public static class ServicioPaletaTienda
{
    public const int Largo = 7;
    public const string TintaOscura = "#1b241f";
    const double ContrasteMinimo = 4.5;

    /// <summary>El contraste lo advierte la pantalla; acá solo se valida el formato.</summary>
    public static string? Normalizar(string? color) => Hex(color);

    /// <summary>El fondo es oscuro: el título y lo que está sobre la página van en blanco.</summary>
    public static bool TextoClaro(string? fondo) =>
        fondo != null && Contraste(fondo, TintaOscura) < ContrasteMinimo;

    /// <summary>Solo desactiva el modo oscuro si el check está activo y el local personalizó algún color.</summary>
    public static bool UsaSoloPaleta(Local local) =>
        local.SoloPaletaTienda
        && (local.ColorMarca != null || local.ColorFondo != null || local.ColorFicha != null);

    public static void Asignar(Local local, string? boton, string? fondo, string? ficha = null)
    {
        local.ColorMarca = Normalizar(boton);
        local.ColorFondo = Normalizar(fondo);
        local.ColorFicha = Normalizar(ficha);
    }

    static string? Hex(string? color)
    {
        var texto = (color ?? "").Trim();
        if (texto.Length == 0) return null;
        if (!EsHex(texto))
            throw new ErrorNegocio("El color es # y seis números hexadecimales.");
        return texto.ToLowerInvariant();
    }

    static bool EsHex(string texto)
    {
        if (texto.Length != Largo || texto[0] != '#') return false;
        for (var i = 1; i < Largo; i++)
        {
            var c = texto[i];
            if (c is not (>= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F')) return false;
        }
        return true;
    }

    static double Contraste(string a, string b)
    {
        var clara = Math.Max(Luminancia(a), Luminancia(b));
        var oscura = Math.Min(Luminancia(a), Luminancia(b));
        return (clara + 0.05) / (oscura + 0.05);
    }

    static double Luminancia(string hex) =>
        0.2126 * Lineal(Canal(hex, 1)) + 0.7152 * Lineal(Canal(hex, 3)) + 0.0722 * Lineal(Canal(hex, 5));

    static int Canal(string hex, int desde) => Convert.ToInt32(hex.Substring(desde, 2), 16);

    static double Lineal(int canal)
    {
        var c = canal / 255d;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}
