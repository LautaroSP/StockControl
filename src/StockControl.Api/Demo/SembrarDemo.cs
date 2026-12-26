using Microsoft.EntityFrameworkCore;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Demo;

/// <summary>Guarda la receta de la demo en un local nuevo.</summary>
public static class SembrarDemo
{
    public static async Task<(Usuario Dueno, Local Local)> Crear(AppDbContext db, DateTimeOffset ahora, string ip, string hashClave)
    {
        var sufijo = Convert.ToHexString(Guid.NewGuid().ToByteArray())[..12].ToLowerInvariant();
        var (dueno, local) = ServicioDatosDemo.ArmarCuenta(ahora, sufijo);
        ServicioDemo.Marcar(local, ahora, ip);
        dueno.HashClave = hashClave;
        db.Locales.Add(local);
        db.Usuarios.Add(dueno);
        await db.SaveChangesAsync();

        local.AliasTienda = ServicioDemo.Alias(local.IdLocal);
        db.UsuarioLocales.Add(new UsuarioLocal { IdUsuario = dueno.Id, IdLocal = local.IdLocal });

        var categorias = ServicioDatosDemo.Categorias();
        foreach (var c in categorias) c.IdLocal = local.IdLocal;
        db.Categorias.AddRange(categorias);
        await db.SaveChangesAsync();

        var productos = ServicioDatosDemo.Productos(ahora);
        foreach (var item in productos)
        {
            item.Producto.IdLocal = local.IdLocal;
            item.Producto.IdCategoria = categorias[ServicioDatosDemo.CategoriaDe(item.Producto.Codigo)].Id;
            db.Productos.Add(item.Producto);
        }
        await db.SaveChangesAsync();

        foreach (var item in productos)
        {
            foreach (var talle in item.Talles)
            {
                talle.IdLocal = local.IdLocal;
                talle.IdProducto = item.Producto.Id;
                db.TallesProducto.Add(talle);
            }
            if (item.ArchivoImagen != null)
            {
                db.ImagenesProducto.Add(new ImagenProducto
                {
                    IdLocal = local.IdLocal,
                    IdProducto = item.Producto.Id,
                    Orden = 1,
                    Archivo = item.ArchivoImagen,
                    TipoContenido = ServicioImagenesTienda.WebP,
                    Origen = ServicioImagenesTienda.OrigenDemo,
                    Fuente = "Demo",
                    Fecha = ahora
                });
            }
        }

        foreach (var medio in ServicioRegistro.MediosIniciales)
            db.MetodosPago.Add(new MetodoPago { IdLocal = local.IdLocal, Descripcion = medio });

        db.ConfiguracionesFiscales.Add(new ConfiguracionFiscal
        {
            IdLocal = local.IdLocal,
            Cuit = ServicioDemo.CuitEjemplo,
            PuntoVenta = 1,
            Activa = false
        });

        db.Configuracion.AddRange(
            new Configuracion { IdLocal = local.IdLocal, Clave = "CantidadCajas", Valor = "1" },
            new Configuracion { IdLocal = local.IdLocal, Clave = "StockRigido", Valor = "0" },
            new Configuracion { IdLocal = local.IdLocal, Clave = "UmbralStockBajo", Valor = "5" },
            new Configuracion { IdLocal = local.IdLocal, Clave = "FormatoTicket", Valor = "POS-80" });

        await db.SaveChangesAsync();

        var porCodigo = productos.ToDictionary(p => p.Producto.Codigo, p => p.Producto);
        foreach (var (codigo, oferta) in ServicioDatosDemo.Ofertas(ahora))
        {
            oferta.IdLocal = local.IdLocal;
            oferta.IdProducto = porCodigo[codigo].Id;
            db.Ofertas.Add(oferta);
        }

        InformeVenta? ventaEntrega = null;
        foreach (var item in ServicioDatosDemo.Ventas(ahora))
        {
            var producto = porCodigo[item.CodigoProducto];
            item.Venta.IdLocal = local.IdLocal;
            item.Venta.IdUsuario = dueno.Id;
            item.Venta.Detalles.Add(new InformeVentaDetalle
            {
                IdLocal = local.IdLocal,
                IdProducto = producto.Id,
                Codigo = producto.Codigo,
                Nombre = producto.Nombre,
                Cantidad = 1,
                Costo = producto.Costo,
                Precio = item.Venta.Total,
                SubTotal = item.Venta.Total,
                PrecioBase = producto.Precio
            });
            db.InformeVenta.Add(item.Venta);
            ventaEntrega = item.Venta;
        }
        await db.SaveChangesAsync();

        var receta = ServicioDatosDemo.Ventas(ahora);
        var guardadas = await db.InformeVenta.IgnoreQueryFilters().Where(v => v.IdLocal == local.IdLocal).OrderBy(v => v.Fecha).ToListAsync();
        foreach (var grupo in receta.Select((item, i) => (item, i)).Where(x => x.item.Cierre != null).GroupBy(x => x.item.Cierre!.Value))
        {
            var ventas = grupo.Where(x => x.i < guardadas.Count).Select(x => guardadas[x.i]).ToList();
            if (ventas.Count == 0) continue;
            var pagos = ventas.ToDictionary(v => v.IdInformeVenta, v => (IReadOnlyList<PagoVenta>)
            [
                new PagoVenta { DescripcionMetodoPago = v.MetodoPago, Importe = v.Total }
            ]);
            var cierre = ServicioCierre.Cerrar(ventas, 1, grupo.Key, local.IdLocal, dueno.Id, dueno.Nombre, ventas[0].Fecha, TipoDesgloseCaja.Medio, pagosPorVenta: pagos);
            db.Cajas.AddRange(cierre.Filas);
        }

        db.AperturasCaja.Add(new AperturaCaja
        {
            IdLocal = local.IdLocal,
            NroCaja = 1,
            IdUsuario = dueno.Id,
            NombreUsuario = dueno.NombreUsuario,
            Fecha = ahora
        });

        foreach (var item in ServicioDatosDemo.Pedidos(ahora))
        {
            var producto = porCodigo[item.CodigoProducto];
            item.Pedido.IdLocal = local.IdLocal;
            item.Pedido.HashCodigo = ServicioDatosDemo.Hash(Guid.NewGuid().ToString("N"));
            item.Pedido.Lineas.Add(new LineaPedidoTienda
            {
                IdLocal = local.IdLocal,
                IdProducto = producto.Id,
                Codigo = producto.Codigo,
                Nombre = producto.Nombre,
                Cantidad = 1,
                PrecioUnitario = producto.Precio,
                PrecioLista = producto.Precio,
                SubTotal = producto.Precio
            });
            if (item.Pedido.Estado == ServicioPedidosTienda.Entregado && ventaEntrega != null)
                item.Pedido.IdInformeVenta = ventaEntrega.IdInformeVenta;
            db.PedidosTienda.Add(item.Pedido);
        }

        await db.SaveChangesAsync();
        return (dueno, local);
    }
}
