namespace StockControl.Dominio;

public static class ServicioCortes
{
    public static int Porcentaje(TimeSpan duracion)
    {
        if (duracion > TimeSpan.FromHours(168)) return 100;
        if (duracion > TimeSpan.FromHours(120)) return 75;
        if (duracion > TimeSpan.FromHours(72)) return 50;
        if (duracion > TimeSpan.FromHours(48)) return 25;
        return 0;
    }

    public static void Validar(DateTimeOffset inicio, DateTimeOffset fin, string? descripcion)
    {
        if (fin <= inicio)
            throw new ErrorNegocio("El fin del corte tiene que ser después del inicio.");
        var texto = (descripcion ?? "").Trim();
        if (texto.Length > 200)
            throw new ErrorNegocio("La descripción admite hasta 200 caracteres.");
    }

    public static CorteServicio Nuevo(DateTimeOffset inicio, DateTimeOffset fin, string? descripcion, DateTimeOffset ahora)
    {
        Validar(inicio, fin, descripcion);
        var pct = Porcentaje(fin - inicio);
        if (pct == 0)
            throw new ErrorNegocio("Ese corte no alcanza las 48 horas: no genera descuento.");
        return new CorteServicio
        {
            Inicio = inicio,
            Fin = fin,
            Descripcion = (descripcion ?? "").Trim(),
            Creado = ahora
        };
    }

    /// <summary>Locales activos al día al empezar el corte. La prueba no cuenta.</summary>
    public static IReadOnlyList<Local> Afectados(IEnumerable<Local> locales, DateTimeOffset inicio) =>
        locales
            .Where(l => l.Activo
                && l.EstadoAbono is ServicioAbono.AlDia or ServicioAbono.PorVencer
                && l.Vence is { } v && v > inicio)
            .ToList();

    public static IReadOnlyList<DescuentoAbono> Repartir(CorteServicio corte, IEnumerable<Local> afectados, DateTimeOffset ahora)
    {
        var pct = Porcentaje(corte.Fin - corte.Inicio);
        if (pct == 0) return [];
        return afectados.Select(l => new DescuentoAbono
        {
            IdLocal = l.IdLocal,
            IdCorte = corte.Id,
            Porcentaje = pct,
            Estado = DescuentoAbono.Pendiente,
            Creado = ahora
        }).ToList();
    }

    public static decimal Importe(DescuentoAbono descuento, PlanAbono? plan, decimal importeCobro)
    {
        var baseMes = plan?.Tipo == PlanAbono.Anual
            ? plan.PrecioMes
            : (importeCobro > 0 ? importeCobro : plan?.PrecioMes ?? ServicioAbono.PrecioMensual);
        return Math.Round(baseMes * descuento.Porcentaje / 100m, 0, MidpointRounding.AwayFromZero);
    }

    public static DescuentoAbono? Siguiente(IEnumerable<DescuentoAbono> descuentos) =>
        descuentos
            .Where(d => d.Estado == DescuentoAbono.Pendiente)
            .OrderBy(d => d.Creado)
            .ThenBy(d => d.Id)
            .FirstOrDefault();

    public static void Usar(DescuentoAbono descuento, Abono abono, DateTimeOffset ahora)
    {
        if (descuento.Estado != DescuentoAbono.Pendiente)
            throw new ErrorNegocio("Ese descuento ya se usó.");
        descuento.Estado = DescuentoAbono.Usado;
        descuento.IdAbono = abono.Id;
        descuento.UsadoEn = ahora;
    }
}
