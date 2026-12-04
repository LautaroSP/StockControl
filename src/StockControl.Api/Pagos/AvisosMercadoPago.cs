using Microsoft.EntityFrameworkCore;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Pagos;

/// <summary>Procesa cada aviso del webhook pidiendo el dato a la API de Mercado Pago; no confía en el cuerpo del aviso.</summary>
public static class AvisosMercadoPago
{
    public static Task Procesar(string? tipo, string id, AppDbContext db, ClienteMercadoPago mp) => tipo switch
    {
        "payment" => PagoUnico(id, db, mp),
        "subscription_preapproval" => CambioSuscripcion(id, db, mp),
        "subscription_authorized_payment" => CobroDebito(id, db, mp),
        _ => Task.CompletedTask
    };

    private static async Task PagoUnico(string id, AppDbContext db, ClienteMercadoPago mp)
    {
        var pago = await mp.ObtenerPago(id);
        if (ClienteMercadoPago.IdAbono(pago.Referencia) is not { } idAbono) return;
        var abono = await db.Abonos.IgnoreQueryFilters().FirstOrDefaultAsync(a => a.Id == idAbono);
        if (abono == null) return;

        if (abono.Origen == Abono.OrigenGestion)
        {
            ServicioAbono.ValidarPagoMp(pago.Estado, pago.Moneda, pago.Importe, abono.Importe);
            var deudas = await db.GestionesTienda.IgnoreQueryFilters().Where(g => g.IdAbono == abono.Id).ToListAsync();
            ServicioGestionTienda.AcreditarCobro(abono, deudas, pago.Fecha ?? DateTimeOffset.UtcNow, id);
            await db.SaveChangesAsync();
            return;
        }

        ServicioAbono.ValidarPagoMp(pago.Estado, pago.Moneda, pago.Importe, abono.Importe);
        var local = await db.Locales.FirstAsync(l => l.IdLocal == abono.IdLocal);
        if (abono.Origen == Abono.OrigenMp)
            ServicioAbono.ValidarPagoManual(local);
        ServicioAbono.Acreditar(local, abono, pago.Fecha ?? DateTimeOffset.UtcNow, id);
        await MarcarDescuentoUsado(db, local.IdLocal, abono, pago.Fecha ?? DateTimeOffset.UtcNow);
        await db.SaveChangesAsync();
    }

    private static async Task CambioSuscripcion(string id, AppDbContext db, ClienteMercadoPago mp)
    {
        var suscripcion = await mp.ObtenerSuscripcion(id);
        var local = await db.Locales.FirstOrDefaultAsync(l => l.IdSuscripcionMp == suscripcion.Id);
        if (local == null) return;

        local.EstadoSuscripcion = ServicioAbono.EstadoSuscripcionMp(suscripcion.Estado);
        await db.SaveChangesAsync();
    }

    private static async Task CobroDebito(string id, AppDbContext db, ClienteMercadoPago mp)
    {
        var cobro = await mp.ObtenerCobroSuscripcion(id);
        if (cobro.EstadoPago != "approved" || cobro.IdPago == null) return;
        var local = await db.Locales.FirstOrDefaultAsync(l => l.IdSuscripcionMp == cobro.IdSuscripcion);
        if (local == null || !ServicioAbono.RenuevaConDebito(local)) return;
        var mensual = (await ConsultaPlanes.Todos(db)).FirstOrDefault(p => p.Tipo == PlanAbono.Mensual);
        var ya = await db.Abonos.IgnoreQueryFilters().AnyAsync(a => a.IdPagoMp == cobro.IdPago);
        if (!ya)
        {
            ServicioAbono.ValidarCobroDebito(cobro.EstadoPago, cobro.Moneda, cobro.Importe);
            if (local.EstadoSuscripcion == ServicioAbono.DebitoPendiente)
                local.EstadoSuscripcion = ServicioAbono.DebitoActivo;
            var abono = ServicioAbono.NuevoAbono(local.IdLocal, Abono.OrigenDebito, DateTimeOffset.UtcNow, cobro.Importe, 1, mensual?.Id);
            db.Abonos.Add(abono);
            ServicioAbono.Acreditar(local, abono, cobro.Fecha ?? DateTimeOffset.UtcNow, cobro.IdPago);
            await db.SaveChangesAsync();
            var descuento = await MarcarDescuentoUsado(db, local.IdLocal, abono, cobro.Fecha ?? DateTimeOffset.UtcNow);
            if (descuento != null && cobro.IdPago != null)
            {
                var rebaja = ServicioCortes.Importe(descuento, mensual, cobro.Importe);
                if (rebaja > 0)
                {
                    try { await mp.ReembolsarPago(cobro.IdPago, rebaja); }
                    catch (Exception) { /* queda pendiente para el admin */ }
                }
                await db.SaveChangesAsync();
            }
        }
        if (mensual == null || local.IdSuscripcionMp == null || local.EstadoSuscripcion is ServicioAbono.SinDebito or ServicioAbono.DebitoCancelado)
            return;
        var cobrados = ServicioPlanes.MesesCobrados(await ConsultaPlanes.Aprobados(db, local.IdLocal), mensual);
        if (!ServicioPlanes.CortarDebito(mensual, cobrados, cobro.Importe)) return;
        await mp.CancelarSuscripcion(local.IdSuscripcionMp);
        local.EstadoSuscripcion = ServicioAbono.DebitoCancelado;
        await db.SaveChangesAsync();
    }

    private static async Task<DescuentoAbono?> MarcarDescuentoUsado(AppDbContext db, int idLocal, Abono abono, DateTimeOffset ahora)
    {
        var pendientes = await db.DescuentosAbono.IgnoreQueryFilters()
            .Where(d => d.IdLocal == idLocal && d.Estado == DescuentoAbono.Pendiente)
            .OrderBy(d => d.Creado)
            .ToListAsync();
        var descuento = ServicioCortes.Siguiente(pendientes);
        if (descuento == null) return null;
        ServicioCortes.Usar(descuento, abono, ahora);
        abono.Descuento = Math.Max(abono.Descuento, ServicioCortes.Importe(descuento, null, abono.Importe));
        return descuento;
    }
}
