using Microsoft.EntityFrameworkCore;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Pagos;

public static class ConsultaPlanes
{
    public static Task<List<PlanAbono>> Todos(AppDbContext db) =>
        db.PlanesAbono.AsNoTracking().OrderBy(p => p.Orden).ThenBy(p => p.Id).ToListAsync();

    public static Task<List<Abono>> Aprobados(AppDbContext db, int idLocal) =>
        db.Abonos.IgnoreQueryFilters()
            .Where(a => a.IdLocal == idLocal && a.Estado == Abono.Aprobado)
            .Select(a => new Abono { Estado = a.Estado, Origen = a.Origen, IdPlan = a.IdPlan, Meses = a.Meses })
            .ToListAsync();

    public static async Task<(PlanAbono Plan, decimal Importe, int Meses, DescuentoAbono? Descuento)> Resolver(
        AppDbContext db, int idLocal, int idPlan, DateTimeOffset? ahora = null)
    {
        var momento = ahora ?? DateTimeOffset.UtcNow;
        var plan = ServicioPlanes.Elegir(await Todos(db), idPlan);
        var cobrados = ServicioPlanes.MesesCobrados(await Aprobados(db, idLocal), plan);
        if (!ServicioPlanes.SeOfrece(plan, cobrados))
            throw new ErrorNegocio("Esa promo ya no está disponible.");

        var lista = ServicioPlanes.Importe(plan, cobrados);
        var local = await db.Locales.IgnoreQueryFilters().AsNoTracking()
            .FirstAsync(l => l.IdLocal == idLocal);
        // El cobro que renueva paga el período que empieza en el vencimiento vigente (o ya, si venció).
        var inicioPeriodo = local.Vence is { } vence && vence > momento ? vence : momento;

        var pactado = await db.PreciosPactados.IgnoreQueryFilters()
            .Where(p => p.IdLocal == idLocal && p.IdPlan == plan.Id)
            .OrderByDescending(p => p.HastaVence)
            .FirstOrDefaultAsync();
        var importe = ServicioCambioPrecio.ImporteParaCobro(pactado, inicioPeriodo, lista);

        var descuentos = await db.DescuentosAbono.IgnoreQueryFilters()
            .Where(d => d.IdLocal == idLocal && d.Estado == DescuentoAbono.Pendiente)
            .OrderBy(d => d.Creado)
            .ToListAsync();
        var descuento = ServicioCortes.Siguiente(descuentos);
        if (descuento != null)
        {
            var rebaja = ServicioCortes.Importe(descuento, plan, importe);
            if (descuento.Porcentaje >= 100 && plan.Tipo != PlanAbono.Anual)
                importe = 0;
            else
                importe = Math.Max(0, importe - Math.Min(rebaja, importe));
        }

        return (plan, importe, ServicioPlanes.MesesQueSuma(plan), descuento);
    }
}
