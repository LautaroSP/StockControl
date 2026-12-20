namespace StockControl.Dominio;

public sealed class EstadoAbonoLocal
{
    public required string Estado { get; init; }
    public DateTimeOffset? Vence { get; init; }
    public DateTimeOffset? Limite { get; init; }
    public int DiasRestantes { get; init; }
    public bool PuedeOperarCaja { get; init; }
    public bool EnGracia { get; init; }
}

public static class ServicioAbono
{
    public const decimal PrecioMensual = 20_000m;
    public const int DiasTrial = 7;
    public const int DiasAviso = 5;
    public const int DiasGracia = 3;

    public const string Pendiente = "pendiente";
    public const string Trial = "trial";
    public const string AlDia = "al_dia";
    public const string PorVencer = "por_vencer";
    public const string Vencido = "vencido";

    public const string SinDebito = "";
    public const string DebitoPendiente = "pendiente";
    public const string DebitoActivo = "activa";
    public const string DebitoPausado = "pausada";
    public const string DebitoCancelado = "cancelada";

    /// <summary>Mismo día, tantos meses después, a la misma hora argentina. Si ese día no existe, el último del mes.</summary>
    public static DateTimeOffset VencePorMeses(DateTimeOffset pago, int meses)
    {
        var cantidad = meses < 1 ? 1 : meses;
        var local = TimeZoneInfo.ConvertTime(pago, DiaArgentina.Zona).DateTime.AddMonths(cantidad);
        return new DateTimeOffset(local, DiaArgentina.Zona.GetUtcOffset(local)).ToUniversalTime();
    }

    public static DateTimeOffset VencePorPago(DateTimeOffset pago) => VencePorMeses(pago, 1);

    public static DateTimeOffset VenceTrial(DateTimeOffset inicio) => inicio.AddDays(DiasTrial);

    /// <summary>Hasta cuándo puede cobrar: el vencimiento, más la gracia si tiene débito activo.</summary>
    public static DateTimeOffset? Limite(Local local) =>
        local.Vence is { } vence && local.EstadoSuscripcion == DebitoActivo ? vence.AddDays(DiasGracia) : local.Vence;

    public static EstadoAbonoLocal Estado(Local local, DateTimeOffset ahora)
    {
        if (local.EstadoAbono == Pendiente)
            return new EstadoAbonoLocal { Estado = Pendiente, Vence = null, Limite = null, DiasRestantes = 0, PuedeOperarCaja = false };

        if (Limite(local) is not { } limite || ahora >= limite)
            return new EstadoAbonoLocal { Estado = Vencido, Vence = local.Vence, Limite = Limite(local), DiasRestantes = 0, PuedeOperarCaja = false };

        var vence = local.Vence!.Value;
        var dias = (int)Math.Ceiling((limite - ahora).TotalDays);
        if (ahora >= vence)
            return new EstadoAbonoLocal { Estado = PorVencer, Vence = vence, Limite = limite, DiasRestantes = dias, PuedeOperarCaja = true, EnGracia = true };

        var estado = local.EstadoAbono == Trial ? Trial
            : dias <= DiasAviso ? PorVencer
            : AlDia;
        return new EstadoAbonoLocal { Estado = estado, Vence = vence, Limite = limite, DiasRestantes = dias, PuedeOperarCaja = true };
    }

    public static decimal TotalMensual(int cantidadLocales) => cantidadLocales * PrecioMensual;

    /// <summary>Trial, pendiente y vencido no cuentan como cobrados. Al día y por vencer sí.</summary>
    public static bool CuentaEnElMes(string estado) => estado is AlDia or PorVencer;

    public static decimal TotalDelMes(IEnumerable<string> estados) =>
        TotalMensual(estados.Count(CuentaEnElMes));

    /// <summary>El mes nuevo arranca desde el vencimiento si sigue vigente (o en gracia); si venció o está en prueba, desde el pago.</summary>
    public static DateTimeOffset VencePorRenovacion(Local local, DateTimeOffset pago, int meses = 1)
    {
        var vigente = local.EstadoAbono != Trial && Limite(local) is { } limite && limite > pago;
        return VencePorMeses(vigente ? local.Vence!.Value : pago, meses);
    }

    public static Abono NuevoAbono(int idLocal, string origen, DateTimeOffset ahora, decimal? importe = null, int meses = 1, int? idPlan = null) => new()
    {
        IdLocal = idLocal,
        Importe = importe ?? PrecioMensual,
        Meses = meses < 1 ? 1 : meses,
        IdPlan = idPlan,
        Estado = Abono.Pendiente,
        Origen = origen,
        FechaCreacion = ahora
    };

    public static void ValidarPagoManual(Local local)
    {
        if (local.EstadoSuscripcion == DebitoActivo)
            throw new ErrorNegocio("Cancelá el débito automático para pagar este mes.");
    }

    public static Abono RegistrarPagoAdmin(Local local, DateTimeOffset ahora, string canal, PlanAbono? mensual = null, int mesesYa = 0)
    {
        ValidarPagoManual(local);
        var abono = mensual == null
            ? NuevoAbono(local.IdLocal, Abono.OrigenAdmin, ahora)
            : NuevoAbono(local.IdLocal, Abono.OrigenAdmin, ahora, ServicioPlanes.Importe(mensual, mesesYa), 1, mensual.Id);
        abono.Canal = ServicioAdmin.ValidarCanal(canal);
        abono.EstadoAnterior = local.EstadoAbono;
        abono.VenceAnterior = local.Vence;
        abono.VenceNuevo = VencePorRenovacion(local, ahora);
        abono.Estado = Abono.Aprobado;
        abono.FechaAcreditacion = ahora;
        local.EstadoAbono = AlDia;
        local.Vence = abono.VenceNuevo;
        return abono;
    }

    public static void AnularPagoAdmin(Local local, Abono? abono)
    {
        ValidarPagoManual(local);
        if (abono == null || abono.IdLocal != local.IdLocal || abono.Estado != Abono.Aprobado)
            throw new ErrorNegocio("No hay un pago para anular.");
        if (abono.Origen != Abono.OrigenAdmin)
            throw new ErrorNegocio("Ese pago lo hizo Mercado Pago.");
        if (local.Vence != abono.VenceNuevo)
            throw new ErrorNegocio("Ese pago ya no es el vigente.");

        abono.Estado = Abono.Anulado;
        local.Vence = abono.VenceAnterior;
        local.EstadoAbono = string.IsNullOrEmpty(abono.EstadoAnterior) ? AlDia : abono.EstadoAnterior;
    }

    public const int DiasConciliacion = 3;

    /// <summary>Pago único por Mercado Pago que sigue sin aviso. Se le pregunta a Mercado Pago por si el webhook no llegó.</summary>
    public static bool EsperaPagoMp(Abono abono, DateTimeOffset ahora) =>
        abono.Estado == Abono.Pendiente
        && abono.Origen is Abono.OrigenMp or Abono.OrigenGestion
        && abono.FechaCreacion > ahora.AddDays(-DiasConciliacion);

    public static void ValidarPagoMp(string estado, string moneda, decimal importe, decimal? esperado = null)
    {
        if (estado != "approved")
            throw new ErrorNegocio("El pago no está aprobado.");
        if (moneda != "ARS" || importe != (esperado ?? PrecioMensual))
            throw new ErrorNegocio("El importe del pago no coincide con el abono.");
    }

    /// <summary>El débito lo confirma Mercado Pago. El importe es el de esa suscripción, que puede ser el de lanzamiento o uno anterior.</summary>
    public static void ValidarCobroDebito(string estado, string moneda, decimal importe)
    {
        if (estado != "approved")
            throw new ErrorNegocio("El pago no está aprobado.");
        if (moneda != "ARS" || importe <= 0)
            throw new ErrorNegocio("El importe del pago no coincide con el abono.");
    }

    public static void Acreditar(Local local, Abono abono, DateTimeOffset fechaPago, string idPagoMp)
    {
        if (abono.Estado != Abono.Pendiente)
            throw new ErrorNegocio("El abono ya fue procesado.");
        if (abono.IdLocal != local.IdLocal)
            throw new ErrorNegocio("El abono es de otro local.");

        var meses = abono.Meses < 1 ? 1 : abono.Meses;
        abono.VenceAnterior = local.Vence;
        abono.VenceNuevo = VencePorRenovacion(local, fechaPago, meses);
        abono.Estado = Abono.Aprobado;
        abono.FechaAcreditacion = fechaPago;
        abono.IdPagoMp = idPagoMp;
        local.EstadoAbono = AlDia;
        local.Vence = abono.VenceNuevo;
        local.Renueva = meses == 1;
    }

    /// <summary>Deja de renovar. El mes ya pagado sigue hasta su vencimiento.</summary>
    public static void DarDeBaja(Local local)
    {
        local.Renueva = false;
        if (local.EstadoSuscripcion is DebitoActivo or DebitoPendiente or DebitoPausado)
            local.EstadoSuscripcion = DebitoCancelado;
    }

    /// <summary>Devuelve el vencimiento al anterior y deja de renovar. Solo el pago vigente.</summary>
    public static void Reintegrar(Local local, Abono abono)
    {
        if (abono.IdLocal != local.IdLocal)
            throw new ErrorNegocio("Ese pago es de otro local.");
        if (abono.Estado != Abono.Aprobado)
            throw new ErrorNegocio("Ese pago no está acreditado.");
        if (local.Vence != abono.VenceNuevo)
            throw new ErrorNegocio("Ese pago ya no es el vigente. Resolvelo a mano.");

        abono.Estado = Abono.Reembolsado;
        local.Vence = abono.VenceAnterior;
        local.EstadoAbono = string.IsNullOrEmpty(abono.EstadoAnterior) ? AlDia : abono.EstadoAnterior;
        DarDeBaja(local);
    }

    /// <summary>Acredita un mes gratis por un corte del 100 %.</summary>
    public static Abono AcreditarCompensacion(Local local, DateTimeOffset ahora, int? idPlan, decimal descuento)
    {
        var abono = new Abono
        {
            IdLocal = local.IdLocal,
            IdPlan = idPlan,
            Meses = 1,
            Importe = 0,
            Descuento = descuento,
            Estado = Abono.Aprobado,
            Origen = Abono.OrigenCompensacion,
            FechaCreacion = ahora,
            FechaAcreditacion = ahora,
            EstadoAnterior = local.EstadoAbono,
            VenceAnterior = local.Vence,
            VenceNuevo = VencePorRenovacion(local, ahora, 1)
        };
        local.EstadoAbono = AlDia;
        local.Vence = abono.VenceNuevo;
        local.Renueva = true;
        return abono;
    }

    public static bool RenuevaConDebito(Local local) => local.Renueva;

    /// <summary>Primer cobro del débito: al vencer lo ya pagado, o ya si está vencido o en prueba.</summary>
    public static DateTimeOffset InicioDebito(Local local, DateTimeOffset ahora) =>
        local.EstadoAbono == AlDia && local.Vence is { } vence && vence > ahora ? vence : ahora;

    public static string EstadoSuscripcionMp(string estadoMp) => estadoMp switch
    {
        "pending" => DebitoPendiente,
        "authorized" => DebitoActivo,
        "paused" => DebitoPausado,
        "cancelled" => DebitoCancelado,
        _ => throw new ErrorNegocio($"Estado de suscripción desconocido: {estadoMp}.")
    };
}
