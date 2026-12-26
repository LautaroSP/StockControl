using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioTallesTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 20, 12, 0, 0, TimeSpan.FromHours(-3));

    private static Producto Indumentaria(int id = 1, string tipo = ServicioTalles.Ropa, decimal precio = 1500)
    {
        var p = new Producto
        {
            Id = id,
            IdLocal = 1,
            Codigo = "REM-1",
            Nombre = "Remera",
            Precio = precio,
            Costo = 1000,
            EsIndumentaria = true,
            TipoTalle = tipo,
            Publicado = true
        };
        return p;
    }

    private static TalleProducto Talle(int id, string texto, decimal cantidad, string codigo = "", int orden = 0) =>
        new()
        {
            Id = id,
            IdLocal = 1,
            IdProducto = 1,
            Talle = texto,
            Cantidad = cantidad,
            Codigo = codigo,
            Orden = orden
        };

    [Theory]
    [InlineData("REM-1", true)]
    [InlineData("REM-1-M", true)]
    [InlineData("REM-1-XL", false)]
    [InlineData("M", false)]
    public void Buscar_por_codigo_encuentra_el_del_producto_y_el_del_talle(string codigo, bool encuentra)
    {
        var p = ConTalles(Talle(1, "S", 2), Talle(2, "M", 3, "REM-1-M"));

        Assert.Equal(encuentra, ServicioTalles.TieneCodigo(codigo).Compile()(p));
    }

    private static Producto ConTalles(params TalleProducto[] talles)
    {
        var p = Indumentaria();
        p.Talles = talles.ToList();
        ServicioTalles.SincronizarStock(p, talles);
        return p;
    }

    private static Local Tienda() => new()
    {
        IdLocal = 1,
        Nombre = "Almagro",
        EstadoAbono = ServicioAbono.AlDia,
        Vence = Ahora.AddDays(20),
        AliasTienda = "almagro",
        EstadoTienda = ServicioTienda.Activa
    };

    [Fact]
    public void Cobrar_descuenta_el_talle_elegido()
    {
        var p = ConTalles(Talle(11, "M", 5), Talle(12, "L", 3));
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [p],
            Items =
            [
                new ItemCarrito { IdProducto = 1, Codigo = "REM-1", Nombre = "Remera", Cantidad = 2, IdTalleProducto = 11, Talle = "M" }
            ],
            MetodoPago = "Efectivo"
        });

        Assert.Equal(3, p.Talles[0].Cantidad);
        Assert.Equal(3, p.Talles[1].Cantidad);
        Assert.Equal(6, p.Cantidad);
        Assert.Equal("Remera · M", r.Lineas[0].Nombre);
        Assert.Equal(11, r.Lineas[0].IdTalleProducto);
        Assert.Equal("M", r.Lineas[0].Talle);
    }

    [Fact]
    public void Cobrar_sin_talle_en_indumentaria_es_error()
    {
        var p = ConTalles(Talle(11, "M", 5));
        Assert.Throws<ErrorNegocio>(() => ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [p],
            Items = [new ItemCarrito { IdProducto = 1, Codigo = "REM-1", Nombre = "Remera", Cantidad = 1 }],
            MetodoPago = "Efectivo"
        }));
        Assert.Equal(5, p.Talles[0].Cantidad);
    }

    [Fact]
    public void Stock_rigido_controla_por_talle()
    {
        var p = ConTalles(Talle(11, "M", 5), Talle(12, "L", 1));
        // Quedan 0 M disponibles por la reserva, pero hay L: la M no entra y la L sí.
        Assert.Throws<ErrorNegocio>(() => ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [p],
            Items =
            [
                new ItemCarrito { IdProducto = 1, Codigo = "REM-1", Nombre = "Remera", Cantidad = 1, IdTalleProducto = 11 }
            ],
            StockRigido = true,
            ReservadoPorTalle = new Dictionary<int, decimal> { [11] = 5 },
            MetodoPago = "Efectivo"
        }));
        ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [p],
            Items =
            [
                new ItemCarrito { IdProducto = 1, Codigo = "REM-1", Nombre = "Remera", Cantidad = 1, IdTalleProducto = 12 }
            ],
            StockRigido = true,
            ReservadoPorTalle = new Dictionary<int, decimal> { [11] = 5 },
            MetodoPago = "Efectivo"
        });
        Assert.Equal(0, p.Talles[1].Cantidad);
    }

    [Fact]
    public void Anular_devuelve_el_stock_al_talle()
    {
        var p = ConTalles(Talle(11, "M", 3));
        var venta = new InformeVenta
        {
            Detalles =
            [
                new InformeVentaDetalle
                {
                    IdProducto = 1, Codigo = "REM-1", Nombre = "Remera · M", Cantidad = 2,
                    IdTalleProducto = 11, Talle = "M"
                }
            ]
        };
        ServicioAnularVenta.Anular(venta, [p]);
        Assert.Equal(5, p.Talles[0].Cantidad);
        Assert.Equal(5, p.Cantidad);
    }

    [Fact]
    public void El_stock_del_producto_es_la_suma_de_los_talles()
    {
        var p = Indumentaria();
        ServicioTalles.SincronizarStock(p, [Talle(11, "M", 2), Talle(12, "L", 3.5m)]);
        Assert.Equal(5.5m, p.Cantidad);
    }

    [Fact]
    public void Talle_repetido_se_rechaza()
    {
        var p = Indumentaria();
        Assert.Throws<ErrorNegocio>(() => ServicioTalles.Validar(p,
            [Talle(0, "M", 1), Talle(0, "m", 1)], [p], []));
    }

    [Fact]
    public void Codigo_de_talle_repetido_se_rechaza()
    {
        var p = Indumentaria();
        Assert.Throws<ErrorNegocio>(() => ServicioTalles.Validar(p,
            [Talle(0, "M", 1, "7790001"), Talle(0, "L", 1, "7790001")], [p], []));

        var ajeno = Talle(99, "42", 1, "7790002");
        ajeno.IdProducto = 2;
        Assert.Throws<ErrorNegocio>(() => ServicioTalles.Validar(p,
            [Talle(0, "M", 1, "7790002")], [p], [ajeno]));

        Assert.Throws<ErrorNegocio>(() => ServicioTalles.Validar(p,
            [Talle(0, "M", 1, "REM-1")], [p], []));
    }

    [Fact]
    public void Indumentaria_con_sector_se_rechaza()
    {
        var p = Indumentaria();
        p.ProductoSector = true;
        Assert.Throws<ErrorNegocio>(() => ServicioTalles.Validar(p, [Talle(0, "M", 1)], [p], []));
        var q = Indumentaria();
        q.PrecioPorKilo = 100;
        Assert.Throws<ErrorNegocio>(() => ServicioTalles.Validar(q, [Talle(0, "M", 1)], [q], []));
    }

    [Fact]
    public void Sin_talles_se_rechaza()
    {
        var p = Indumentaria();
        Assert.Throws<ErrorNegocio>(() => ServicioTalles.Validar(p, [], [p], []));
    }

    [Theory]
    [InlineData(ServicioTalles.Ropa, "XS", "XXL", 6)]
    [InlineData(ServicioTalles.CalzadoArg, "34", "45", 12)]
    [InlineData(ServicioTalles.CalzadoEur, "35", "46", 12)]
    [InlineData(ServicioTalles.CalzadoUs, "5", "13", 17)]
    [InlineData(ServicioTalles.Pantalon, "36", "50", 8)]
    public void La_precarga_depende_del_tipo(string tipo, string primero, string ultimo, int cantidad)
    {
        var precarga = ServicioTalles.Precarga(tipo);
        Assert.Equal(cantidad, precarga.Count);
        Assert.Equal(primero, precarga[0]);
        Assert.Equal(ultimo, precarga[^1]);
    }

    [Theory]
    [InlineData(ServicioTalles.CalzadoArg, "Talle (ARG)")]
    [InlineData(ServicioTalles.CalzadoEur, "Talle (EUR)")]
    [InlineData(ServicioTalles.CalzadoUs, "Talle (US)")]
    [InlineData(ServicioTalles.Ropa, "Talle")]
    public void La_etiqueta_lleva_la_escala_en_calzado(string tipo, string etiqueta) =>
        Assert.Equal(etiqueta, ServicioTalles.Etiqueta(tipo));

    [Fact]
    public void El_pedido_reserva_y_entrega_por_talle()
    {
        var p = ConTalles(Talle(11, "M", 5), Talle(12, "L", 5));
        var creado = ServicioPedidosTienda.Crear(Tienda(), Ahora, 1,
            new DatosComprador("Ana Pérez", "11 4444-5555", "ana@correo.com"),
            [new ItemPedidoTienda(1, 2, 11), new ItemPedidoTienda(1, 1, 12)],
            [p], new Dictionary<int, decimal>(), true);
        var pedido = creado.Pedido;

        Assert.Equal(2, pedido.Lineas.Count);
        Assert.Equal(11, pedido.Lineas[0].IdTalleProducto);
        Assert.Equal("M", pedido.Lineas[0].Talle);
        Assert.Equal(2, ServicioPedidosTienda.ReservadoPorTalle([pedido])[11]);

        var resultado = ServicioEntregaPedidoTienda.Entregar(pedido, [p], Ahora);
        Assert.Equal(3, p.Talles[0].Cantidad);
        Assert.Equal(4, p.Talles[1].Cantidad);
        Assert.Equal("Remera · M", resultado.Lineas[0].Nombre);
        Assert.Equal(11, resultado.Lineas[0].IdTalleProducto);
    }

    [Fact]
    public void El_pedido_sin_talle_no_esta_disponible()
    {
        var p = ConTalles(Talle(11, "M", 5));
        var cotizacion = ServicioPedidosTienda.Cotizar(1, [new ItemPedidoTienda(1, 1)], [p],
            new Dictionary<int, decimal>(), false);
        Assert.Equal([1], cotizacion.NoDisponibles);
        Assert.Empty(cotizacion.Lineas);
    }

    [Fact]
    public void La_oferta_cuenta_las_unidades_de_varios_talles()
    {
        var p = ConTalles(Talle(11, "M", 5), Talle(12, "L", 5));
        var oferta = new Oferta
        {
            IdProducto = 1,
            Tipo = TipoOferta.LlevaPaga,
            Lleva = 3,
            Paga = 2,
            FechaDesde = new DateOnly(2026, 12, 1),
            FechaHasta = new DateOnly(2026, 12, 31)
        };
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [p],
            Items =
            [
                new ItemCarrito { IdProducto = 1, Codigo = "REM-1", Nombre = "Remera", Cantidad = 2, IdTalleProducto = 11 },
                new ItemCarrito { IdProducto = 1, Codigo = "REM-1", Nombre = "Remera", Cantidad = 1, IdTalleProducto = 12 }
            ],
            Ofertas = [oferta],
            Hoy = new DateOnly(2026, 12, 20),
            MetodoPago = "Efectivo"
        });

        // 3 unidades entre los dos talles: se pagan 2.
        Assert.Equal(3000, r.Total);
        Assert.Equal(3, p.Talles[0].Cantidad);
        Assert.Equal(4, p.Talles[1].Cantidad);
    }

    [Fact]
    public void El_catalogo_muestra_los_talles_con_stock()
    {
        var p = ConTalles(Talle(11, "M", 2), Talle(12, "L", 0));
        var enTienda = ServicioCatalogoTienda.AProductoTienda(p, null, null,
            new Dictionary<int, decimal>(), null, default, p.Talles,
            new Dictionary<int, decimal>());

        Assert.True(enTienda.EsIndumentaria);
        Assert.Equal("Talle", enTienda.EtiquetaTalle);
        Assert.Equal(2, enTienda.Talles!.Count);
        Assert.True(enTienda.Talles[0].HayStock);
        Assert.False(enTienda.Talles[1].HayStock);
        Assert.True(enTienda.HayStock);

        var calzado = Indumentaria(tipo: ServicioTalles.CalzadoUs);
        calzado.Talles = [Talle(21, "9", 1)];
        var enTiendaCalzado = ServicioCatalogoTienda.AProductoTienda(calzado, null, null,
            new Dictionary<int, decimal>(), null, default, calzado.Talles, new Dictionary<int, decimal>());
        Assert.Equal("Talle (US)", enTiendaCalzado.EtiquetaTalle);
    }

    [Fact]
    public void Recibir_una_orden_no_suma_stock_a_indumentaria()
    {
        var p = ConTalles(Talle(11, "M", 2));
        var orden = new OrdenCompra
        {
            Lineas =
            [
                new OrdenCompraLinea { Id = 7, IdProducto = 1, Cantidad = 4, UnidadesPack = 1 }
            ]
        };
        var resultado = ServicioRecepcionOrden.Recibir(orden,
            [new LineaRecibida { IdLinea = 7, Cantidad = 4 }], [p], 3, "ana", Ahora);

        Assert.Equal(2, p.Talles[0].Cantidad);
        Assert.Equal(2, p.Cantidad);
        Assert.Equal(1, resultado.LineasIndumentaria);
        Assert.Equal(0, resultado.ProductosActualizados);
    }
}
