using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioDatosDemoTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 26, 15, 0, 0, TimeSpan.FromHours(-3));

    [Fact]
    public void Armado_tiene_cerca_de_treinta_productos_con_categoria_y_costo()
    {
        var productos = ServicioDatosDemo.Productos(Ahora);
        Assert.InRange(productos.Count, 28, 34);
        Assert.All(productos, p => Assert.True(p.Producto.Costo > 0));
        Assert.All(productos, p => Assert.InRange(ServicioDatosDemo.CategoriaDe(p.Producto.Codigo), 0, 5));
    }

    [Fact]
    public void Armado_incluye_sector_talles_kilo_y_stock_bajo()
    {
        var productos = ServicioDatosDemo.Productos(Ahora);
        Assert.Contains(productos, p => p.Producto.ProductoSector);
        Assert.Contains(productos, p => p.Producto.EsIndumentaria && p.Talles.Count == 3);
        Assert.Contains(productos, p => p.Producto.PrecioPorKilo > 0);
        Assert.Contains(productos, p => !p.Producto.ProductoSector && !p.Producto.EsIndumentaria && p.Producto.Cantidad <= 5);
    }

    [Fact]
    public void Armado_incluye_descuento_y_lleva_paga_vigentes_hoy()
    {
        var hoy = DiaArgentina.Hoy(Ahora);
        var ofertas = ServicioDatosDemo.Ofertas(Ahora);
        Assert.Contains(ofertas, o => o.Oferta.Tipo == TipoOferta.Descuento && o.Oferta.FechaDesde <= hoy && o.Oferta.FechaHasta >= hoy);
        Assert.Contains(ofertas, o => o.Oferta.Tipo == TipoOferta.LlevaPaga && o.Oferta.EnTienda);
    }

    [Fact]
    public void Armado_tiene_un_pedido_en_cada_estado()
    {
        var estados = ServicioDatosDemo.Pedidos(Ahora).Select(p => p.Pedido.Estado).ToHashSet();
        Assert.Contains(ServicioPedidosTienda.Nuevo, estados);
        Assert.Contains(ServicioPedidosTienda.Preparando, estados);
        Assert.Contains(ServicioPedidosTienda.Listo, estados);
        Assert.Contains(ServicioPedidosTienda.Entregado, estados);
        Assert.Contains(ServicioPedidosTienda.Cancelado, estados);
    }

    [Fact]
    public void Armado_tiene_ventas_en_los_ultimos_treinta_dias_con_varios_medios()
    {
        var ventas = ServicioDatosDemo.Ventas(Ahora);
        Assert.Equal(30, ventas.Count);
        Assert.True(ventas.Select(v => v.Venta.MetodoPago).Distinct().Count() >= 3);
        var hoy = DiaArgentina.Hoy(Ahora);
        Assert.All(ventas, v => Assert.True(DiaArgentina.Hoy(v.Venta.Fecha) >= hoy.AddDays(-29)));
    }

    [Fact]
    public void Armado_tiene_cajas_cerradas_y_una_apertura_del_dia()
    {
        var ventas = ServicioDatosDemo.Ventas(Ahora);
        Assert.Contains(ventas, v => v.Cierre == 1);
        Assert.Contains(ventas, v => v.Cierre == 2);
        Assert.Contains(ventas, v => v.Cierre == null && DiaArgentina.Hoy(v.Venta.Fecha) == DiaArgentina.Hoy(Ahora));
    }

    [Fact]
    public void Fechas_son_relativas_al_dia_del_ingreso()
    {
        var a = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);
        var b = new DateTimeOffset(2026, 8, 20, 12, 0, 0, TimeSpan.Zero);
        var ventaA = ServicioDatosDemo.Ventas(a).Max(v => v.Venta.Fecha);
        var ventaB = ServicioDatosDemo.Ventas(b).Max(v => v.Venta.Fecha);
        Assert.Equal(DiaArgentina.Hoy(a), DiaArgentina.Hoy(ventaA));
        Assert.Equal(DiaArgentina.Hoy(b), DiaArgentina.Hoy(ventaB));
    }

    [Fact]
    public void La_tienda_queda_activa_exenta_de_gestion_y_fuera_de_tiendas()
    {
        var (_, local) = ServicioDatosDemo.ArmarCuenta(Ahora, "abc");
        ServicioDemo.Marcar(local, Ahora, "10.0.0.1");
        local.AliasTienda = ServicioDemo.Alias(7);
        local.EstadoTienda = ServicioTienda.Activa;

        Assert.Equal(ServicioTienda.Activa, local.EstadoTienda);
        Assert.True(local.ExentoGestion);
        Assert.False(local.AparecerEnTiendas);
        Assert.Equal("demo-7", local.AliasTienda);
        Assert.True(Cuit.EsValido(ServicioDemo.CuitEjemplo));
    }
}
