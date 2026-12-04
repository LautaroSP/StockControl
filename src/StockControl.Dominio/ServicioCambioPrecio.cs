namespace StockControl.Dominio;

public record AvisoPrecio(int IdCambio, string NombrePlan, decimal PrecioNuevo, decimal PrecioHoy, bool TieneDebito);

public static class ServicioCambioPrecio
{
    /// <summary>Null si no subió ningún importe. El paso de lanzamiento a lista no entra: es el mismo plan sin suba por admin.</summary>
    public static CambioPrecio? Detectar(PlanAbono antes, PlanAbono despues, DateTimeOffset ahora)
    {
        if (despues.Id != antes.Id)
            throw new ErrorNegocio("El plan no coincide.");
        var subeMes = despues.PrecioMes > antes.PrecioMes;
        var subeDespues = despues.PrecioDespues > antes.PrecioDespues;
        if (!subeMes && !subeDespues) return null;
        return new CambioPrecio
        {
            IdPlan = despues.Id,
            PrecioMesAntes = antes.PrecioMes,
            PrecioMes = despues.PrecioMes,
            PrecioDespuesAntes = antes.PrecioDespues,
            PrecioDespues = despues.PrecioDespues,
            Fecha = ahora
        };
    }

    /// <summary>Locales al día con período pagado de ese plan, sin año pago.</summary>
    public static IReadOnlyList<PrecioPactado> Pactar(
        CambioPrecio cambio,
        IEnumerable<Local> locales,
        IEnumerable<Abono> abonos,
        DateTimeOffset ahora)
    {
        var delPlan = abonos
            .Where(a => a.Estado == Abono.Aprobado && a.Origen is not (Abono.OrigenGestion or Abono.OrigenGestionAdmin or Abono.OrigenCompensacion))
            .ToList();
        var lista = new List<PrecioPactado>();
        foreach (var local in locales)
        {
            if (!local.Activo) continue;
            if (local.EstadoAbono != ServicioAbono.AlDia && local.EstadoAbono != ServicioAbono.PorVencer) continue;
            if (local.Vence is not { } vence || vence <= ahora) continue;
            var vigente = delPlan
                .Where(a => a.IdLocal == local.IdLocal && a.VenceNuevo == vence)
                .OrderByDescending(a => a.FechaAcreditacion ?? a.FechaCreacion)
                .FirstOrDefault();
            if (vigente == null) continue;
            if (vigente.Meses >= 12) continue;
            if (vigente.IdPlan is { } idPlan && idPlan != cambio.IdPlan) continue;
            if (vigente.IdPlan == null && cambio.IdPlan > 0)
            {
                // Pagos viejos sin plan: solo pactan el mensual.
            }
            lista.Add(new PrecioPactado
            {
                IdLocal = local.IdLocal,
                IdCambio = cambio.Id,
                IdPlan = cambio.IdPlan,
                Importe = ImporteViejo(cambio, vigente),
                HastaVence = vence
            });
        }
        return lista;
    }

    public static decimal ImporteParaCobro(PrecioPactado? pactado, DateTimeOffset inicioPeriodo, decimal importeLista)
    {
        if (pactado == null) return importeLista;
        if (inicioPeriodo >= pactado.HastaVence) return importeLista;
        return pactado.Importe;
    }

    public static IReadOnlyList<AvisoPrecio> Pendientes(
        IEnumerable<CambioPrecio> cambios,
        IEnumerable<PrecioPactado> pactados,
        IEnumerable<LecturaCambioPrecio> lecturas,
        IEnumerable<PlanAbono> planes,
        Local local,
        int idUsuario,
        string? rol)
    {
        if (!ServicioTerminos.DebeAceptar(rol)) return [];
        var leidos = lecturas
            .Where(l => l.IdUsuario == idUsuario && l.IdLocal == local.IdLocal)
            .Select(l => l.IdCambio)
            .ToHashSet();
        var delLocal = pactados.Where(p => p.IdLocal == local.IdLocal).ToDictionary(p => p.IdCambio);
        var nombres = planes.ToDictionary(p => p.Id, p => p.Nombre);
        var avisos = new List<AvisoPrecio>();
        foreach (var cambio in cambios.OrderByDescending(c => c.Fecha))
        {
            if (!delLocal.TryGetValue(cambio.Id, out var pactado)) continue;
            if (leidos.Contains(cambio.Id)) continue;
            var nombre = nombres.GetValueOrDefault(cambio.IdPlan, "tu plan");
            avisos.Add(new AvisoPrecio(
                cambio.Id,
                nombre,
                cambio.PrecioMes,
                pactado.Importe,
                local.EstadoSuscripcion == ServicioAbono.DebitoActivo));
        }
        return avisos;
    }

    public static LecturaCambioPrecio Confirmar(int idCambio, int idUsuario, int idLocal, DateTimeOffset ahora) => new()
    {
        IdCambio = idCambio,
        IdUsuario = idUsuario,
        IdLocal = idLocal,
        Fecha = ahora
    };

    private static decimal ImporteViejo(CambioPrecio cambio, Abono vigente)
    {
        if (vigente.Importe > 0 && vigente.Meses < 2) return vigente.Importe;
        return cambio.PrecioMesAntes > 0 ? cambio.PrecioMesAntes : vigente.Importe;
    }
}
