namespace StockControl.Dominio;

public readonly record struct DescuentoMedioCalculado(int Porcentaje, decimal Importe, decimal Total);

/// <summary>
/// Porcentaje del total ya armado (ofertas, combos y descuento de caja).
/// Corre solo si un único medio paga la venta y no es un pago de cuenta.
/// </summary>
public static class ServicioDescuentoMedio
{
    public static int Exigir(int porcentaje)
    {
        if (porcentaje is < 0 or > 99)
            throw new ErrorNegocio("El descuento del medio va de 0 a 99 %.");
        return porcentaje;
    }

    public static int ExigirRecargo(int porcentaje)
    {
        if (porcentaje is < 0 or > 100)
            throw new ErrorNegocio("El recargo del medio va de 0 a 100 %.");
        return porcentaje;
    }

    public static void ValidarAjuste(int descuento, int recargo)
    {
        Exigir(descuento);
        ExigirRecargo(recargo);
        if (descuento > 0 && recargo > 0)
            throw new ErrorNegocio("Un medio de pago no puede tener descuento y recargo a la vez.");
    }

    public static void AplicarRecargo(ResultadoCobro resultado, IReadOnlyList<(int Id, int Porcentaje)> medios)
    {
        if (EsPagoDeCuenta(resultado.Lineas.Select(l => l.Codigo))) return;
        var ids = medios.Select(m => m.Id).Distinct().ToList();
        if (ids.Count != 1) return;
        var porcentaje = medios.First(m => m.Id == ids[0]).Porcentaje;
        AplicarRecargoGuardado(resultado, porcentaje);
    }

    /// <summary>Aumenta cada línea en el porcentaje del medio. El total queda igual a la suma de las líneas.</summary>
    public static void AplicarRecargoGuardado(ResultadoCobro resultado, int porcentaje)
    {
        if (porcentaje <= 0 || EsPagoDeCuenta(resultado.Lineas.Select(l => l.Codigo))) return;
        var factor = 1m + porcentaje / 100m;
        foreach (var l in resultado.Lineas)
        {
            l.Precio = Math.Round(l.Precio * factor, 2, MidpointRounding.AwayFromZero);
            l.SubTotal = Math.Round(l.Precio * l.Cantidad, 2, MidpointRounding.AwayFromZero);
            if (l.PrecioBase is decimal pb)
                l.PrecioBase = Math.Round(pb * factor, 2, MidpointRounding.AwayFromZero);
            if (l.AhorroOferta > 0)
                l.AhorroOferta = Math.Round(l.AhorroOferta * factor, 2, MidpointRounding.AwayFromZero);
            if (l.AhorroDescuento > 0)
                l.AhorroDescuento = Math.Round(l.AhorroDescuento * factor, 2, MidpointRounding.AwayFromZero);
            if (l.AhorroCombo > 0)
                l.AhorroCombo = Math.Round(l.AhorroCombo * factor, 2, MidpointRounding.AwayFromZero);
        }
        resultado.Subtotal = resultado.Lineas.Sum(l => l.SubTotal);
        resultado.Total = resultado.Subtotal;
        resultado.RecargoMedioPorcentaje = porcentaje;
    }

    public static bool EsPagoDeCuenta(IEnumerable<string> codigos) =>
        codigos.Any(c => c.StartsWith(ServicioCuentas.PrefijoCodigo, StringComparison.OrdinalIgnoreCase));

    public static DescuentoMedioCalculado Calcular(decimal total, IReadOnlyList<(int Id, int Porcentaje)> medios, bool esPagoDeCuenta)
    {
        var ids = medios.Select(m => m.Id).Distinct().ToList();
        if (esPagoDeCuenta || ids.Count != 1)
            return new DescuentoMedioCalculado(0, 0, total);
        var porcentaje = medios.First(m => m.Id == ids[0]).Porcentaje;
        if (porcentaje <= 0)
            return new DescuentoMedioCalculado(0, 0, total);
        var importe = Math.Round(total * porcentaje / 100m, 2, MidpointRounding.AwayFromZero);
        if (importe <= 0)
            return new DescuentoMedioCalculado(0, 0, total);
        var cobrado = total - importe;
        if (cobrado <= 0)
            throw new ErrorNegocio("El descuento del medio deja el total en cero.");
        return new DescuentoMedioCalculado(porcentaje, importe, cobrado);
    }

    public static void Aplicar(ResultadoCobro resultado, IReadOnlyList<(int Id, int Porcentaje)> medios)
    {
        var calculado = Calcular(resultado.Total, medios, EsPagoDeCuenta(resultado.Lineas.Select(l => l.Codigo)));
        resultado.Total = calculado.Total;
        resultado.DescuentoMedioPorcentaje = calculado.Porcentaje;
        resultado.DescuentoMedio = calculado.Importe;
    }

    /// <summary>El porcentaje quedó fijado al iniciar el cobro. No se vuelve a leer el medio.</summary>
    public static void AplicarGuardado(ResultadoCobro resultado, int porcentaje)
    {
        if (porcentaje <= 0 || EsPagoDeCuenta(resultado.Lineas.Select(l => l.Codigo)))
            return;
        var calculado = Calcular(resultado.Total, [(0, porcentaje)], false);
        resultado.Total = calculado.Total;
        resultado.DescuentoMedioPorcentaje = calculado.Porcentaje;
        resultado.DescuentoMedio = calculado.Importe;
    }
}
