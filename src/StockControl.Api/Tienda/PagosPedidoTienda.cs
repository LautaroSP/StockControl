using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using StockControl.Api.Avisos;
using StockControl.Api.Datos;
using StockControl.Api.Pagos;
using StockControl.Dominio;

namespace StockControl.Api.Tienda;

/// <summary>Checkout Pro de la tienda con la cuenta MP del local. No usa el token del abono.</summary>
public static class PagosPedidoTienda
{
    public static Task<bool> AceptaMercadoPago(AppDbContext db, int idLocal) =>
        db.CuentasMercadoPago.IgnoreQueryFilters().AnyAsync(c => c.IdLocal == idLocal && c.App == AppMercadoPago.Mostrador);

    /// <summary>Si MP no arma la preferencia, el pedido se cancela y libera el stock.</summary>
    public static async Task IniciarPago(
        AppDbContext db, ClienteMercadoPagoLocal mp, IDataProtector protector, IConfiguration config,
        Local local, PedidoTienda pedido, string codigo)
    {
        try
        {
            var cuenta = await db.CuentasMercadoPago.IgnoreQueryFilters().FirstAsync(c => c.IdLocal == local.IdLocal && c.App == AppMercadoPago.Mostrador);
            var token = await CobrosMercadoPagoApp.TokenVigente(db, mp, protector, config, cuenta);
            var vuelta = ServicioDominioTienda.DominioActivo(local)
                ? $"https://{local.DominioTienda}/pedido/{Uri.EscapeDataString(codigo)}"
                : $"{Url(config, "App:UrlWeb")}/tienda/{Uri.EscapeDataString(local.AliasTienda ?? "")}/pedido/{Uri.EscapeDataString(codigo)}";
            var aviso = $"{Url(config, "App:UrlApi")}/mercadopago/webhook?tienda={local.IdLocal}";
            pedido.UrlPagoMp = await mp.CrearPreferenciaTienda(
                token, pedido, local.Nombre, vuelta, aviso, pedido.VencePago!.Value);
            await db.SaveChangesAsync();
        }
        catch
        {
            ServicioPedidosTienda.CancelarDelLocal(pedido, DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
            throw;
        }
    }

    /// <summary>
    /// Pide el pago a MP con el token del local y lo valida contra el pedido. Un pago que llega tarde o repetido se devuelve.
    /// </summary>
    public static async Task AplicarAviso(
        AppDbContext db, SesionActual sesion, ClienteMercadoPagoLocal mp, IDataProtector protector, IConfiguration config,
        ColaPush cola, ILogger log, int idLocal, string idPago)
    {
        var cuenta = await db.CuentasMercadoPago.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.IdLocal == idLocal && c.App == AppMercadoPago.Mostrador);
        if (cuenta == null) return;
        var token = await CobrosMercadoPagoApp.TokenVigente(db, mp, protector, config, cuenta);
        var pago = await mp.ObtenerPago(token, idPago);
        if (pago.Id != idPago || ServicioPagoPedidoTienda.IdDeReferencia(pago.Referencia) is not int idPedido) return;

        sesion.IdLocal = idLocal;
        await using var tx = await db.Database.BeginTransactionAsync();
        await ReservasTienda.Bloquear(db, idLocal);
        var pedido = await db.PedidosTienda.Include(p => p.Lineas).FirstOrDefaultAsync(p => p.Id == idPedido);
        if (pedido == null) return;
        if (pedido.Estado == ServicioPedidosTienda.Cancelado && pedido.EstadoPago == ServicioPagoPedidoTienda.Pendiente)
            return;

        var resultado = ServicioPagoPedidoTienda.Aplicar(pedido, pago, cuenta.IdUsuarioMp, DateTimeOffset.UtcNow);
        if (resultado == ResultadoPagoTienda.Acreditado)
        {
            var push = await AvisosPedidos.Agregar(db, pedido, ServicioAvisos.PedidoNuevo);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            cola.Encolar(push);
        }
        else if (resultado == ResultadoPagoTienda.Devolver)
        {
            await mp.ReembolsarPago(token, pago.Id);
            ServicioPagoPedidoTienda.RegistrarDevolucion(pedido, pago.Id);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            log.LogWarning("Pago {IdPago} del pedido {IdPedido} devuelto: el pedido estaba cancelado o ya pagado", pago.Id, pedido.Id);
        }
    }

    /// <summary>Si el webhook no llegó, busca en MP el pago aprobado de ese pedido y lo acredita.</summary>
    public static async Task ConciliarPedido(
        AppDbContext db, SesionActual sesion, ClienteMercadoPagoLocal mp, IDataProtector protector, IConfiguration config,
        ColaPush cola, ILogger log, PedidoTienda pedido)
    {
        if (!ServicioPagoPedidoTienda.HayQueConsultarPago(pedido)) return;
        var cuenta = await db.CuentasMercadoPago.IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.IdLocal == pedido.IdLocal && c.App == AppMercadoPago.Mostrador);
        if (cuenta == null) return;
        var token = await CobrosMercadoPagoApp.TokenVigente(db, mp, protector, config, cuenta);
        var idPago = await mp.BuscarPagoAprobado(token, ServicioPagoPedidoTienda.Referencia(pedido.Id));
        if (idPago == null) return;
        await AplicarAviso(db, sesion, mp, protector, config, cola, log, pedido.IdLocal, idPago);
    }

    /// <summary>Aviso de pago sin ?tienda=: prueba los locales que tienen un pedido MP sin acreditar.</summary>
    public static async Task<bool> AplicarAvisoSinLocal(
        AppDbContext db, SesionActual sesion, ClienteMercadoPagoLocal mp, IDataProtector protector, IConfiguration config,
        ColaPush cola, ILogger log, string idPago)
    {
        var desde = DateTimeOffset.UtcNow.AddDays(-3);
        var locales = await db.PedidosTienda.IgnoreQueryFilters()
            .Where(p => p.MedioPago == ServicioPagoPedidoTienda.MercadoPago
                && p.EstadoPago == ServicioPagoPedidoTienda.Pendiente
                && p.Creado > desde)
            .Select(p => p.IdLocal)
            .Distinct()
            .ToListAsync();
        foreach (var idLocal in locales)
        {
            var cuenta = await db.CuentasMercadoPago.IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.IdLocal == idLocal && c.App == AppMercadoPago.Mostrador);
            if (cuenta == null) continue;
            try
            {
                var token = await CobrosMercadoPagoApp.TokenVigente(db, mp, protector, config, cuenta);
                var pago = await mp.ObtenerPago(token, idPago);
                if (pago.Id != idPago || ServicioPagoPedidoTienda.IdDeReferencia(pago.Referencia) == null) continue;
                await AplicarAviso(db, sesion, mp, protector, config, cola, log, idLocal, idPago);
                return true;
            }
            catch (HttpRequestException)
            {
                // El pago no es de esa cuenta.
            }
        }
        return false;
    }

    /// <summary>Fuera de la transacción del pedido: si se renueva, el token nuevo no se pierde con un rollback.</summary>
    public static async Task<string> Token(
        AppDbContext db, ClienteMercadoPagoLocal mp, IDataProtector protector, IConfiguration config, int idLocal)
    {
        var cuenta = await db.CuentasMercadoPago.FirstOrDefaultAsync(c => c.IdLocal == idLocal && c.App == AppMercadoPago.Mostrador)
            ?? throw new ErrorNegocio("El local ya no tiene Mercado Pago conectado. Devolvé el pago desde la app de Mercado Pago.");
        return await CobrosMercadoPagoApp.TokenVigente(db, mp, protector, config, cuenta);
    }

    /// <summary>Primero devuelve en MP; si MP falla, el pedido sigue pagado.</summary>
    public static async Task CancelarConReembolso(AppDbContext db, ClienteMercadoPagoLocal mp, string token, PedidoTienda pedido)
    {
        ServicioPagoPedidoTienda.CancelarConReembolso(pedido, DateTimeOffset.UtcNow);
        await mp.ReembolsarPago(token, pedido.IdPagoMp!);
        await db.SaveChangesAsync();
    }

    private static string Url(IConfiguration config, string clave) =>
        CobrosMercadoPagoApp.Exigir(config, clave).TrimEnd('/');
}
