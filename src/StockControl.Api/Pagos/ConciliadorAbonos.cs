using Microsoft.EntityFrameworkCore;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Pagos;

/// <summary>
/// Cada 2 minutos le pregunta a Mercado Pago por los abonos pendientes. Si el webhook no llegó, acredita igual.
/// Pasa por el mismo camino que el aviso: un pago no se acredita dos veces.
/// </summary>
public class ConciliadorAbonos(IServiceScopeFactory scopes, ILogger<ConciliadorAbonos> log) : BackgroundService
{
    private static readonly TimeSpan Cada = TimeSpan.FromMinutes(2);

    protected override async Task ExecuteAsync(CancellationToken cancelar)
    {
        using var reloj = new PeriodicTimer(Cada);
        while (await reloj.WaitForNextTickAsync(cancelar))
        {
            try
            {
                await Conciliar(cancelar);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "No se pudieron conciliar los abonos pendientes");
            }
        }
    }

    private async Task Conciliar(CancellationToken cancelar)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var mp = scope.ServiceProvider.GetRequiredService<ClienteMercadoPago>();
        scope.ServiceProvider.GetRequiredService<AlcanceDatos>().AbrirTodo();
        var ahora = DateTimeOffset.UtcNow;
        var desde = ahora.AddDays(-ServicioAbono.DiasConciliacion);
        var pendientes = (await db.Abonos.IgnoreQueryFilters().AsNoTracking()
                .Where(a => a.Estado == Abono.Pendiente && a.FechaCreacion > desde)
                .ToListAsync(cancelar))
            .Where(a => ServicioAbono.EsperaPagoMp(a, ahora));
        foreach (var abono in pendientes)
        {
            try
            {
                var idPago = await mp.BuscarPagoAprobado(ClienteMercadoPago.ReferenciaAbono(abono.Id));
                if (idPago == null) continue;
                await AvisosMercadoPago.Procesar("payment", idPago, db, mp);
                log.LogInformation("Abono {Id} acreditado por conciliación (pago {Pago})", abono.Id, idPago);
            }
            catch (ErrorNegocio ex)
            {
                log.LogWarning("Abono {Id} sin acreditar: {Motivo}", abono.Id, ex.Message);
            }
            catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" })
            {
                log.LogInformation("Abono {Id} ya acreditado por el aviso", abono.Id);
            }
            catch (HttpRequestException ex)
            {
                log.LogWarning(ex, "Mercado Pago no respondió por el abono {Id}", abono.Id);
            }
            db.ChangeTracker.Clear();
        }
    }
}
