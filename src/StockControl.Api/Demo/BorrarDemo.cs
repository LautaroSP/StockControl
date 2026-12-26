using Microsoft.EntityFrameworkCore;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Demo;

/// <summary>Borra una copia demo y su dueño. No toca un local que no sea demo.</summary>
public static class BorrarDemo
{
    public static async Task Vencidas(AppDbContext db, DateTimeOffset ahora, CancellationToken cancelar)
    {
        var ids = await db.Locales.AsNoTracking()
            .Where(l => l.EsDemo && (!l.Activo || l.VenceDemo == null || l.VenceDemo <= ahora))
            .Select(l => l.IdLocal)
            .ToListAsync(cancelar);
        foreach (var id in ids)
            await Una(db, id, ahora, cancelar);
    }

    public static async Task Una(AppDbContext db, int idLocal, DateTimeOffset ahora, CancellationToken cancelar)
    {
        var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == idLocal, cancelar);
        if (local == null || !ServicioLimpiezaDemo.SePuedeBorrar(local, ahora)) return;

        await db.FondosCajaLineas.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.AperturasCaja.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.ComprobantesFiscalesVentas.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.ComprobantesFiscales.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.ConfiguracionesFiscales.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.AumentosHistorialItems.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.AumentosHistorial.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.SuscripcionesPush.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.PreferenciasAviso.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.Avisos.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.LineasPedidoTienda.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.GestionesTienda.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.PedidosTienda.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.ImagenesRechazadas.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.ImagenesProducto.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.PagosCuenta.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.LineasCuenta.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.CuentasPendientes.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.Clientes.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.LineasOfertaCombo.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.OfertasCombo.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.ProductosProveedor.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.Ofertas.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.LineasPedidoEspera.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.PedidosEspera.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.CobrosMercadoPago.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.PuestosMercadoPago.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.CuentasMercadoPago.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.PagosVenta.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.InformeVentaDetalle.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.InformeVenta.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.Cajas.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.OcupacionesCaja.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.TallesProducto.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.Productos.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.GrupoProductos.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.Categorias.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.MetodosPago.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.Configuracion.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.PlantillasCartel.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.OrdenesCompraLineas.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.OrdenesCompra.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.Proveedores.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.Abonos.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.DescuentosAbono.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.PreciosPactados.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.LecturasCambioPrecio.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.UsosConexionMercadoPago.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        await db.Arrepentimientos.IgnoreQueryFilters().Where(x => x.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);

        var idsUsuario = await db.UsuarioLocales.IgnoreQueryFilters()
            .Where(v => v.IdLocal == idLocal)
            .Select(v => v.IdUsuario)
            .ToListAsync(cancelar);
        await db.UsuarioLocales.IgnoreQueryFilters().Where(v => v.IdLocal == idLocal).ExecuteDeleteAsync(cancelar);
        db.Locales.Remove(local);
        await db.SaveChangesAsync(cancelar);

        foreach (var idUsuario in idsUsuario)
        {
            var usuario = await db.Usuarios.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == idUsuario, cancelar);
            if (usuario != null && ServicioDemo.EsUsuarioDemo(usuario.NombreUsuario))
                db.Usuarios.Remove(usuario);
        }
        await db.SaveChangesAsync(cancelar);
    }
}
