using Microsoft.EntityFrameworkCore;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Pagos;

/// <summary>Una vez por día actualiza el importe de las suscripciones cuyo precio pactado vence en 3 días.</summary>
public class ActualizadorDebitos(IServiceScopeFactory scopes, ILogger<ActualizadorDebitos> log) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Actualizar(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Falló la actualización de débitos por cambio de precio");
            }

            try
            {
                await Task.Delay(Intervalo, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task Actualizar(CancellationToken cancelar)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var mp = scope.ServiceProvider.GetRequiredService<ClienteMercadoPago>();
        var ahora = DateTimeOffset.UtcNow;
        var hasta = ahora.AddDays(3);

        var pactados = await db.PreciosPactados.IgnoreQueryFilters()
            .Where(p => p.HastaVence > ahora && p.HastaVence <= hasta)
            .ToListAsync(cancelar);
        if (pactados.Count == 0) return;

        var idLocales = pactados.Select(p => p.IdLocal).Distinct().ToList();
        var locales = await db.Locales.IgnoreQueryFilters()
            .Where(l => idLocales.Contains(l.IdLocal)
                && l.EstadoSuscripcion == ServicioAbono.DebitoActivo
                && l.IdSuscripcionMp != null)
            .ToListAsync(cancelar);
        var planes = await ConsultaPlanes.Todos(db);

        foreach (var local in locales)
        {
            var pactado = pactados
                .Where(p => p.IdLocal == local.IdLocal)
                .OrderBy(p => p.HastaVence)
                .FirstOrDefault();
            if (pactado == null || local.IdSuscripcionMp == null) continue;
            var plan = planes.FirstOrDefault(p => p.Id == pactado.IdPlan);
            if (plan == null) continue;
            var cobrados = ServicioPlanes.MesesCobrados(
                await ConsultaPlanes.Aprobados(db, local.IdLocal), plan);
            var importeNuevo = ServicioPlanes.Importe(plan, cobrados);
            if (importeNuevo <= 0 || importeNuevo == pactado.Importe) continue;
            try
            {
                await mp.ActualizarImporteSuscripcion(local.IdSuscripcionMp, importeNuevo);
                log.LogInformation(
                    "Débito del local {IdLocal} actualizado a {Importe} (vence pactado {Hasta})",
                    local.IdLocal, importeNuevo, pactado.HastaVence);
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
            {
                log.LogWarning(ex, "No se pudo actualizar el débito del local {IdLocal}", local.IdLocal);
            }
        }
    }
}
