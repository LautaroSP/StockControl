using System.Text.RegularExpressions;

namespace StockControl.Dominio;

public static class ServicioTienda
{
    public const string Inactiva = "inactiva";
    public const string Activa = "activa";
    public const string Pausada = "pausada";
    public const string FiltroChips = "chips";
    public const string FiltroMenu = "menu";

    public const string VistaCatalogo = "catalogo";
    public const string VistaPausada = "pausada";
    public const string VistaCerrada = "cerrada";

    public const int LargoMinimoAlias = 3;
    public const int LargoMaximoAlias = 40;
    public const int LargoMaximoDato = 200;
    public const int LargoMaximoCorreo = 200;
    public const int LargoMaximoInstagram = 120;

    private static readonly Regex FormatoAlias = new("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.Compiled);
    private static readonly Regex FormatoCorreo = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly Regex FormatoUsuarioInstagram = new(@"^[A-Za-z0-9._]{1,30}$", RegexOptions.Compiled);

    public static readonly IReadOnlySet<string> AliasReservados = new HashSet<string>
    {
        "admin", "api", "app", "ayuda", "caja", "cajas", "confirmar", "configuracion", "contacto",
        "locales", "login", "mercadopago", "productos", "registro", "salud", "soporte",
        "stockcontrol", "tiendacaja", "tienda", "tiendas", "ventas", "www"
    };

    private static readonly string[] Estados = [Inactiva, Activa, Pausada];
    private static readonly string[] FiltrosCategoria = [FiltroChips, FiltroMenu];

    public static string NormalizarFiltroCategorias(string? valor)
    {
        var limpio = (valor ?? "").Trim().ToLowerInvariant();
        return FiltrosCategoria.Contains(limpio) ? limpio : FiltroChips;
    }

    /// <summary>Vacío = sin alias. Minúsculas, números y guiones; sin guion al principio ni al final.</summary>
    public static string? NormalizarAlias(string? alias)
    {
        var valor = (alias ?? "").Trim().ToLowerInvariant();
        if (valor.Length == 0) return null;
        if (valor.Length < LargoMinimoAlias || valor.Length > LargoMaximoAlias)
            throw new ErrorNegocio($"El alias tiene que tener entre {LargoMinimoAlias} y {LargoMaximoAlias} caracteres.");
        if (!FormatoAlias.IsMatch(valor))
            throw new ErrorNegocio("El alias solo admite letras sin acento, números y guiones. Sin espacios ni guion al principio o al final.");
        if (AliasReservados.Contains(valor))
            throw new ErrorNegocio("Ese alias está reservado. Elegí otro.");
        return valor;
    }

    public static void AsignarAlias(Local local, string? alias, bool tomadoPorOtro)
    {
        if (alias != null && tomadoPorOtro)
            throw new ErrorNegocio("Ese alias ya lo usa otra tienda. Elegí otro.");
        local.AliasTienda = alias;
    }

    public static void CambiarEstado(Local local, string? estado)
    {
        var valor = (estado ?? "").Trim().ToLowerInvariant();
        if (!Estados.Contains(valor))
            throw new ErrorNegocio("Estado de tienda inválido.");
        if (valor != Inactiva && local.AliasTienda == null)
            throw new ErrorNegocio("Elegí un alias para activar la tienda.");
        local.EstadoTienda = valor;
    }

    public static void AsignarDatos(Local local, string? direccion, string? horario, string? whatsApp, string? correo, string? instagram, bool haceEnvios)
    {
        local.Direccion = Recortar(direccion, "La dirección");
        local.Horario = Recortar(horario, "El horario");
        local.WhatsApp = string.IsNullOrWhiteSpace(whatsApp) ? "" : ServicioOrdenCompra.NormalizarTelefono(whatsApp);
        local.Correo = NormalizarCorreo(correo);
        local.Instagram = NormalizarInstagram(instagram);
        local.HaceEnvios = haceEnvios;
    }

    /// <summary>Vacío = sin mail. Opcional.</summary>
    public static string NormalizarCorreo(string? correo)
    {
        var valor = (correo ?? "").Trim();
        if (valor.Length == 0) return "";
        if (valor.Length > LargoMaximoCorreo || !FormatoCorreo.IsMatch(valor))
            throw new ErrorNegocio("El mail de la tienda no es válido.");
        return valor.ToLowerInvariant();
    }

    /// <summary>Vacío = sin Instagram. Acepta @usuario, usuario o el link de Instagram.</summary>
    public static string NormalizarInstagram(string? instagram)
    {
        var valor = (instagram ?? "").Trim();
        if (valor.Length == 0) return "";
        if (valor.Length > LargoMaximoInstagram)
            throw new ErrorNegocio("El Instagram es demasiado largo.");
        if (Uri.TryCreate(valor, UriKind.Absolute, out var url)
            && (url.Host.Equals("instagram.com", StringComparison.OrdinalIgnoreCase)
                || url.Host.Equals("www.instagram.com", StringComparison.OrdinalIgnoreCase)))
        {
            var usuario = url.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
            if (!FormatoUsuarioInstagram.IsMatch(usuario))
                throw new ErrorNegocio("El Instagram no es válido.");
            return usuario;
        }

        valor = valor.TrimStart('@');
        if (!FormatoUsuarioInstagram.IsMatch(valor))
            throw new ErrorNegocio("El Instagram no es válido. Usá el usuario o el link del perfil.");
        return valor;
    }

    public static string UrlInstagram(string usuario) =>
        string.IsNullOrEmpty(usuario) ? "" : $"https://www.instagram.com/{usuario}/";

    /// <summary>Las dos o ninguna. Latitud entre -90 y 90; longitud entre -180 y 180.</summary>
    public static void AsignarUbicacion(Local local, decimal? latitud, decimal? longitud)
    {
        if (latitud.HasValue != longitud.HasValue)
            throw new ErrorNegocio("La ubicación necesita latitud y longitud.");
        if (latitud is < -90 or > 90)
            throw new ErrorNegocio("La latitud tiene que estar entre -90 y 90.");
        if (longitud is < -180 or > 180)
            throw new ErrorNegocio("La longitud tiene que estar entre -180 y 180.");
        local.Latitud = latitud is { } lat ? Math.Round(lat, 6) : null;
        local.Longitud = longitud is { } lon ? Math.Round(lon, 6) : null;
    }

    public static bool MuestraMapa(Local local) => local.Latitud.HasValue && local.Longitud.HasValue;

    /// <summary>Null = no resuelve (404). El abono manda sobre la gestión, esa sobre el CUIT, y esa sobre la pausa.</summary>
    public static string? Vista(Local local, DateTimeOffset ahora, bool gestionVencida = false, bool tieneCuit = true)
    {
        if (!local.Activo || local.AliasTienda == null || local.EstadoTienda == Inactiva)
            return null;
        if (!ServicioAbono.Estado(local, ahora).PuedeOperarCaja || gestionVencida || !tieneCuit)
            return VistaCerrada;
        return local.EstadoTienda == Pausada ? VistaPausada : VistaCatalogo;
    }

    /// <summary>Null si la tienda no está cerrada. El abono gana; después la gestión; después el CUIT.</summary>
    public static string? MotivoCierre(Local local, DateTimeOffset ahora, bool gestionVencida, bool tieneCuit = true)
    {
        if (Vista(local, ahora, gestionVencida, tieneCuit) != VistaCerrada) return null;
        if (!ServicioAbono.Estado(local, ahora).PuedeOperarCaja) return "abono";
        if (gestionVencida) return "gestion";
        return tieneCuit ? null : "datos";
    }

    public static void ExigirCuitAlPublicar(string? estado, string? cuit)
    {
        var valor = (estado ?? "").Trim().ToLowerInvariant();
        if (valor != Activa) return;
        if (!Cuit.EsValido(cuit))
            throw new ErrorNegocio("Cargá el CUIT o CUIL del local para publicar la tienda.");
    }

    public static string FormatearCuit(string? cuit)
    {
        var d = Cuit.Normalizar(cuit);
        if (d.Length != 11) return "";
        return $"{d[..2]}-{d[2..10]}-{d[10]}";
    }

    /// <summary>Texto para el dueño en Tienda online.</summary>
    public static string? AvisoDueno(string? motivoCierre) => motivoCierre switch
    {
        "abono" => "Tu tienda está cerrada porque el abono venció. Los compradores no pueden pedir hasta que lo pagues.",
        "datos" => "Tu tienda está cerrada: cargá el CUIT o CUIL del local en Configuración para publicar.",
        _ => null
    };

    private static string Recortar(string? valor, string campo)
    {
        var texto = (valor ?? "").Trim();
        if (texto.Length > LargoMaximoDato)
            throw new ErrorNegocio($"{campo} admite hasta {LargoMaximoDato} caracteres.");
        return texto;
    }
}
