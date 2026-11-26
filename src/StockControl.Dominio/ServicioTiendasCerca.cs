namespace StockControl.Dominio;

public readonly record struct TiendaCerca(
    string Alias,
    string Nombre,
    string Direccion,
    string Horario,
    decimal Latitud,
    decimal Longitud,
    decimal DistanciaKm,
    bool Envia,
    int PedidoMinimo,
    string? Logo);

public readonly record struct DireccionBuscada(string Calle, string Numero, string Localidad, string Provincia);

public readonly record struct ListadoTiendasCerca(IReadOnlyList<TiendaCerca> Items, bool HayMas);

/// <summary>Tiendas abiertas cerca de un punto. La distancia es en línea recta.</summary>
public static class ServicioTiendasCerca
{
    public static readonly int[] RadiosKm = [2, 5, 10, 25];
    public const int RadioInicialKm = 5;
    public const int Tope = 30;

    public static readonly string[] Provincias =
    [
        "Buenos Aires",
        "Catamarca",
        "Chaco",
        "Chubut",
        "Ciudad Autónoma de Buenos Aires",
        "Córdoba",
        "Corrientes",
        "Entre Ríos",
        "Formosa",
        "Jujuy",
        "La Pampa",
        "La Rioja",
        "Mendoza",
        "Misiones",
        "Neuquén",
        "Río Negro",
        "Salta",
        "San Juan",
        "San Luis",
        "Santa Cruz",
        "Santa Fe",
        "Santiago del Estero",
        "Tierra del Fuego",
        "Tucumán"
    ];

    public static int ExigirRadio(int radio)
    {
        if (!RadiosKm.Contains(radio))
            throw new ErrorNegocio("Elegí un radio de 2, 5, 10 o 25 km.");
        return radio;
    }

    public static void ExigirPunto(decimal latitud, decimal longitud)
    {
        if (latitud is < -90 or > 90 || longitud is < -180 or > 180)
            throw new ErrorNegocio("La ubicación no es válida.");
    }

    /// <summary>Provincia, partido o barrio, calle y número. Nominatim los usa por separado.</summary>
    public static DireccionBuscada ExigirDireccion(string? provincia, string? localidad, string? calle, string? numero)
    {
        var partes = new DireccionBuscada(Limpiar(calle, 80), Limpiar(numero, 12), Limpiar(localidad, 60), Limpiar(provincia, 40));
        if (partes.Provincia.Length == 0 || partes.Localidad.Length == 0 || partes.Calle.Length == 0 || partes.Numero.Length == 0)
            throw new ErrorNegocio("Completá provincia, partido o barrio, calle y número.");
        if (!Provincias.Contains(partes.Provincia))
            throw new ErrorNegocio("Elegí una provincia.");
        return partes;
    }

    static string Limpiar(string? texto, int maximo)
    {
        var limpio = (texto ?? "").Trim();
        if (limpio.Length > maximo)
            throw new ErrorNegocio("La dirección es demasiado larga.");
        return limpio;
    }

    public static bool Visible(Local local, DateTimeOffset ahora, bool gestionVencida) =>
        local.AparecerEnTiendas
        && ServicioTienda.MuestraMapa(local)
        && ServicioTienda.Vista(local, ahora, gestionVencida) == ServicioTienda.VistaCatalogo;

    /// <summary>Ofrece envío y la recta entra en el radio de la tienda. Sin radio, no hay tope.</summary>
    public static bool Envia(Local local, decimal kmRecta) =>
        ServicioEnvioTienda.Ofrece(local) && (local.RadioEnvioKm is not decimal radio || kmRecta <= radio);

    public static ListadoTiendasCerca Listar(
        IEnumerable<(Local Local, bool GestionVencida)> locales,
        decimal latitud,
        decimal longitud,
        int radioKm,
        DateTimeOffset ahora)
    {
        ExigirPunto(latitud, longitud);
        ExigirRadio(radioKm);
        var cerca = new List<TiendaCerca>();
        foreach (var (local, gestionVencida) in locales)
        {
            if (!Visible(local, ahora, gestionVencida)) continue;
            var km = ServicioEnvioTienda.DistanciaEnLineaRecta(latitud, longitud, local.Latitud!.Value, local.Longitud!.Value);
            if (km > radioKm) continue;
            cerca.Add(new TiendaCerca(
                local.AliasTienda!,
                local.Nombre,
                local.Direccion,
                local.Horario,
                local.Latitud!.Value,
                local.Longitud!.Value,
                km,
                Envia(local, km),
                local.PedidoMinimo,
                string.IsNullOrWhiteSpace(local.LogoTienda) ? null : local.LogoTienda));
        }
        var ordenadas = cerca.OrderBy(t => t.DistanciaKm).ThenBy(t => t.Nombre, StringComparer.Ordinal).ToList();
        return new ListadoTiendasCerca(ordenadas.Take(Tope).ToList(), ordenadas.Count > Tope);
    }
}
