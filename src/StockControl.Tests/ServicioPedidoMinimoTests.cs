using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioPedidoMinimoTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 11, 25, 12, 0, 0, TimeSpan.FromHours(-3));

    private static Local Tienda() => new()
    {
        IdLocal = 1,
        Nombre = "Almagro",
        EstadoAbono = ServicioAbono.AlDia,
        Vence = Ahora.AddDays(20),
        AliasTienda = "almagro",
        EstadoTienda = ServicioTienda.Activa
    };

    private static Producto Producto(decimal precio) => new()
    {
        Id = 1,
        IdLocal = 1,
        Codigo = "7791",
        Nombre = "Yerba",
        Cantidad = 10,
        Precio = precio,
        Costo = 100,
        Publicado = true
    };

    [Fact]
    public void Asignar_cero_deja_la_tienda_sin_minimo()
    {
        var local = Tienda();
        local.PedidoMinimo = 1500;

        ServicioPedidoMinimo.Asignar(local, 0);

        Assert.Equal(0, local.PedidoMinimo);
        Assert.Equal(0, ServicioPedidoMinimo.Falta(local.PedidoMinimo, 0));
        Assert.Null(ServicioPedidoMinimo.Aviso(local.PedidoMinimo, 0, visto: 0));
    }

    [Fact]
    public void Falta_debajo_igual_y_arriba()
    {
        Assert.Equal(100m, ServicioPedidoMinimo.Falta(1500, 1400));
        Assert.Equal(0.50m, ServicioPedidoMinimo.Falta(1500, 1499.50m));
        Assert.Equal(0, ServicioPedidoMinimo.Falta(1500, 1500));
        Assert.Equal(0, ServicioPedidoMinimo.Falta(1500, 1500.01m));
    }

    [Fact]
    public void Falta_no_suma_envio_ni_gestion()
    {
        Assert.Equal(100m, ServicioPedidoMinimo.Falta(1000, 900));
    }

    [Fact]
    public void Asignar_rechaza_un_importe_fuera_de_rango()
    {
        var local = Tienda();

        Assert.Throws<ErrorNegocio>(() => ServicioPedidoMinimo.Asignar(local, -1));
        Assert.Throws<ErrorNegocio>(() => ServicioPedidoMinimo.Asignar(local, 10.5m));
        Assert.Throws<ErrorNegocio>(() => ServicioPedidoMinimo.Asignar(local, 1_000_001));
        Assert.Equal(0, local.PedidoMinimo);
    }

    [Fact]
    public void Aviso_dice_cuanto_falta_si_el_minimo_es_el_que_vio()
    {
        var aviso = ServicioPedidoMinimo.Aviso(1500, 1300, visto: 1500);

        Assert.NotNull(aviso);
        Assert.Equal(1500, aviso.PedidoMinimo);
        Assert.Equal("Te faltan $ 200,00 para el pedido mínimo.", aviso.Mensaje);
    }

    [Fact]
    public void Aviso_si_el_minimo_cambio_informa_el_nuevo()
    {
        var aviso = ServicioPedidoMinimo.Aviso(2000, 1500, visto: 1000);

        Assert.NotNull(aviso);
        Assert.Equal(2000, aviso.PedidoMinimo);
        Assert.Equal("El pedido mínimo cambió. Ahora es $ 2.000.", aviso.Mensaje);
    }

    [Fact]
    public void Crear_rechaza_aunque_envio_y_gestion_superen_el_minimo()
    {
        var local = Tienda();
        local.PedidoMinimo = 2000;
        local.GestionACargoComprador = true;
        local.HaceEnvios = true;
        local.PrecioEnvioKm = 100;
        local.Latitud = 0;
        local.Longitud = 0;

        var error = Assert.Throws<PedidoMinimoInsuficiente>(() => ServicioPedidosTienda.Crear(
            local, Ahora, 1, new DatosComprador("Ana Pérez", "11 4444-5555", "ana@correo.com"),
            [new ItemPedidoTienda(1, 1)], [Producto(1500)], new Dictionary<int, decimal>(), false,
            ServicioPagoPedidoTienda.Coordinar, false,
            new DatosEnvio(ServicioEnvioTienda.Envio, "Av. Rivadavia 1234", 0, 1, 2),
            pedidoMinimoVisto: 2000));

        Assert.Equal(2000, error.PedidoMinimo);
        Assert.Contains("faltan", error.Message);
    }

    [Fact]
    public void Crear_acepta_el_subtotal_igual_al_minimo()
    {
        var local = Tienda();
        local.PedidoMinimo = 1500;
        local.GestionACargoComprador = true;

        var pedido = ServicioPedidosTienda.Crear(
            local, Ahora, 1, new DatosComprador("Ana Pérez", "11 4444-5555", "ana@correo.com"),
            [new ItemPedidoTienda(1, 1)], [Producto(1500)], new Dictionary<int, decimal>(), false).Pedido;

        Assert.Equal(1500, pedido.Subtotal);
        Assert.True(pedido.Total > pedido.Subtotal);
    }

    [Fact]
    public void Crear_avisa_el_minimo_nuevo_si_cambio()
    {
        var local = Tienda();
        local.PedidoMinimo = 3000;

        var error = Assert.Throws<PedidoMinimoInsuficiente>(() => ServicioPedidosTienda.Crear(
            local, Ahora, 1, new DatosComprador("Ana Pérez", "11 4444-5555", "ana@correo.com"),
            [new ItemPedidoTienda(1, 1)], [Producto(1500)], new Dictionary<int, decimal>(), false,
            pedidoMinimoVisto: 1000));

        Assert.Equal(3000, error.PedidoMinimo);
        Assert.Equal("El pedido mínimo cambió. Ahora es $ 3.000.", error.Message);
    }
}
