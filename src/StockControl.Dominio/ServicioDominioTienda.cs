using System.Net;
using System.Text.RegularExpressions;

namespace StockControl.Dominio;

/// <summary>Validación y normalización de dominio propio y píxeles de publicidad de una tienda.</summary>
public static class ServicioDominioTienda
{
    public const int LargoMaximoDominio = 120;
    public const int LargoMaximoId = 30;
    public const int PrecioMaximoExtra = 1_000_000;

    private static readonly Regex FormatoDominio = new(
        @"^(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,24}$",
        RegexOptions.Compiled);

    private static readonly Regex FormatoMetaPixel = new(@"^[0-9]{10,20}$", RegexOptions.Compiled);
    private static readonly Regex FormatoGoogleAnalytics = new(@"^G-[A-Z0-9]{6,20}$", RegexOptions.Compiled);

    public static string? NormalizarDominio(string? valor)
    {
        var limpio = (valor ?? "").Trim().ToLowerInvariant();
        if (limpio.Length == 0) return null;

        if (limpio.StartsWith("https://")) limpio = limpio[8..];
        else if (limpio.StartsWith("http://")) limpio = limpio[7..];

        var barra = limpio.IndexOfAny(['/', '?', '#', ':']);
        if (barra >= 0) limpio = limpio[..barra];
        limpio = limpio.TrimEnd('.');
        if (limpio.StartsWith("www.")) limpio = limpio[4..];

        if (limpio.Length == 0) return null;
        if (limpio.Length > LargoMaximoDominio)
            throw new ErrorNegocio($"El dominio admite hasta {LargoMaximoDominio} caracteres.");
        if (IPAddress.TryParse(limpio, out _))
            throw new ErrorNegocio("Escribí un dominio, no una dirección IP.");
        if (limpio == "localhost" || limpio.EndsWith(".localhost") || limpio == "tiendacaja.io" || limpio.EndsWith(".tiendacaja.io"))
            throw new ErrorNegocio("Ese dominio está reservado para TiendaCaja.");
        if (!FormatoDominio.IsMatch(limpio))
            throw new ErrorNegocio("El dominio no tiene un formato válido (ej.: sutienda.com.ar).");

        return limpio;
    }

    public static string ValidarMetaPixel(string? valor)
    {
        var limpio = (valor ?? "").Trim();
        if (limpio.Length == 0) return "";
        if (!FormatoMetaPixel.IsMatch(limpio))
            throw new ErrorNegocio("El ID de Meta Pixel debe tener solo números (entre 10 y 20 dígitos).");
        return limpio;
    }

    public static string ValidarGoogleAnalytics(string? valor)
    {
        var limpio = (valor ?? "").Trim().ToUpperInvariant();
        if (limpio.Length == 0) return "";
        if (!FormatoGoogleAnalytics.IsMatch(limpio))
            throw new ErrorNegocio("El ID de Google Analytics debe empezar con G- seguido de letras y números (ej.: G-XXXXXXXXXX).");
        return limpio;
    }

    public static int ValidarPrecioExtra(int pesos)
    {
        if (pesos < 0 || pesos > PrecioMaximoExtra)
            throw new ErrorNegocio($"El precio del extra debe estar entre $ 0 y $ {PrecioMaximoExtra:N0}.");
        return pesos;
    }

    public static bool DominioActivo(Local local) =>
        local.DominioPropioHabilitado && local.DominioTiendaVerificado && !string.IsNullOrWhiteSpace(local.DominioTienda);
}
