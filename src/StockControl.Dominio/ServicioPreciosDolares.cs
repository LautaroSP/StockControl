namespace StockControl.Dominio;

/// <summary>Conversión de productos cargados en USD a ARS con la cotización del local (2 decimales).</summary>
public static class ServicioPreciosDolares
{
    public static decimal ValidarCotizacion(decimal cotizacion)
    {
        if (cotizacion <= 0)
            throw new ErrorNegocio("La cotización del dólar tiene que ser mayor a cero.");
        return Math.Round(cotizacion, 2, MidpointRounding.AwayFromZero);
    }

    public static decimal Convertir(decimal usd, decimal cotizacion) =>
        Math.Round(usd * cotizacion, 2, MidpointRounding.AwayFromZero);

    public static void AplicarAProducto(Producto p, decimal cotizacion)
    {
        if (!p.EnDolares)
        {
            p.CostoUsd = null;
            p.PrecioUsd = null;
            return;
        }
        var coti = ValidarCotizacion(cotizacion);
        var costoUsd = Math.Round(Math.Max(0m, p.CostoUsd ?? 0m), 2, MidpointRounding.AwayFromZero);
        var precioUsd = Math.Round(Math.Max(0m, p.PrecioUsd ?? 0m), 2, MidpointRounding.AwayFromZero);
        p.CostoUsd = costoUsd;
        p.PrecioUsd = precioUsd;
        p.Costo = Convertir(costoUsd, coti);
        p.Precio = Convertir(precioUsd, coti);
    }

    public static int RecalcularTodos(IEnumerable<Producto> productos, decimal cotizacion, string usuario)
    {
        var coti = ValidarCotizacion(cotizacion);
        var ahora = DateTimeOffset.UtcNow;
        var count = 0;
        foreach (var p in productos)
        {
            if (!p.EnDolares) continue;
            AplicarAProducto(p, coti);
            p.FechaModificacion = ahora;
            p.UsuarioModificacion = usuario;
            count++;
        }
        return count;
    }
}
