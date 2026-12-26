using StockControl.Api.Datos;

namespace StockControl.Api.Demo;

/// <summary>Cada 5 minutos vence y borra las copias demo. Nunca un local real.</summary>
public class LimpiadorDemo(IServiceScopeFactory scopes, ILogger<LimpiadorDemo> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancelar)
    {
        using var reloj = new PeriodicTimer(TimeSpan.FromMinutes(5));
        while (await reloj.WaitForNextTickAsync(cancelar))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                scope.ServiceProvider.GetRequiredService<AlcanceDatos>().AbrirTodo();
                var ahora = DateTimeOffset.UtcNow;
                var vencidas = db.Locales.Where(l => l.EsDemo && l.Activo && l.VenceDemo != null && l.VenceDemo <= ahora);
                foreach (var local in vencidas)
                {
                    local.Activo = false;
                }
                await db.SaveChangesAsync(cancelar);
                await BorrarDemo.Vencidas(db, ahora, cancelar);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "No se pudieron borrar las demos vencidas");
            }
        }
    }
}
