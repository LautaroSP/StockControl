using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using StockControl.Api.Avisos;
using StockControl.Api.Datos;
using StockControl.Api.Pagos;
using StockControl.Dominio;

namespace StockControl.Api.Tienda;

/// <summary>
/// Cada 2 minutos le pregunta a Mercado Pago por los pedidos de la tienda sin acreditar.
/// Si el webhook no llegó o se rechazó, marca Pagado igual.
/// </summary>
public class ConciliadorPedidosTienda(IServiceScopeFactory scopes, ILogger<ConciliadorPedidosTienda> log) : BackgroundService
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
                log.LogWarning(ex, "No se pudieron conciliar los pedidos de la tienda");
            }
        }
    }

    private async Task Conciliar(CancellationToken cancelar)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sesion = scope.ServiceProvider.GetRequiredService<SesionActual>();
        var alcance = scope.ServiceProvider.GetRequiredService<AlcanceDatos>();
        var mp = scope.ServiceProvider.GetRequiredService<ClienteMercadoPagoLocal>();
        var protector = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector(CobrosMercadoPagoApp.Proposito);
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var cola = scope.ServiceProvider.GetRequiredService<ColaPush>();
        alcance.AbrirTodo();
        var desde = DateTimeOffset.UtcNow.AddDays(-3);
        var pendientes = await db.PedidosTienda.IgnoreQueryFilters().AsNoTracking()
            .Where(p => p.MedioPago == ServicioPagoPedidoTienda.MercadoPago
                && p.EstadoPago == ServicioPagoPedidoTienda.Pendiente
                && p.Creado > desde)
            .ToListAsync(cancelar);
        foreach (var pedido in pendientes.Where(ServicioPagoPedidoTienda.HayQueConsultarPago))
        {
            try
            {
                await PagosPedidoTienda.ConciliarPedido(db, sesion, mp, protector, config, cola, log, pedido);
            }
            catch (ErrorNegocio ex)
            {
                log.LogWarning("Pedido {Id} sin acreditar: {Motivo}", pedido.Id, ex.Message);
            }
            catch (HttpRequestException ex)
            {
                log.LogWarning(ex, "Mercado Pago no respondió por el pedido {Id}", pedido.Id);
            }
            db.ChangeTracker.Clear();
        }
    }
}
