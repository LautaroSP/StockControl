using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioArrepentimientoTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 3, 15, 0, 0, TimeSpan.Zero);

    private static Abono Pago(DateTimeOffset acreditado, string origen = Abono.OrigenMp) => new()
    {
        Id = 7,
        IdLocal = 1,
        Estado = Abono.Aprobado,
        Origen = origen,
        IdPagoMp = "pay-1",
        Importe = 20000,
        FechaAcreditacion = acreditado,
        VenceNuevo = acreditado.AddDays(30),
        VenceAnterior = acreditado
    };

    private static PedidoTienda Pedido(int idLocal = 1, string mail = "ana@kiosco.com") => new()
    {
        Id = 3,
        IdLocal = idLocal,
        Numero = 42,
        Email = mail,
        Nombre = "Ana",
        Estado = ServicioPedidosTienda.Nuevo,
        EstadoPago = ServicioPagoPedidoTienda.Pagado,
        MedioPago = ServicioPagoPedidoTienda.MercadoPago,
        Creado = Ahora.AddDays(-2),
        Gestion = 500
    };

    [Fact]
    public void Arrepentimiento_del_abono_dentro_de_los_10_dias_queda_en_plazo()
    {
        var pago = Pago(Ahora.AddDays(-3));
        var t = ServicioArrepentimiento.Nuevo("Ana", "ana@kiosco.com", "Lo de Ana", "", Ahora, pago);
        Assert.True(t.DentroDePlazo);
        Assert.Equal(7, t.IdAbono);
    }

    [Fact]
    public void Arrepentimiento_del_abono_al_dia_11_queda_fuera_de_plazo()
    {
        var pago = Pago(Ahora.AddDays(-11));
        var t = ServicioArrepentimiento.Nuevo("Ana", "ana@kiosco.com", "Lo de Ana", "", Ahora, pago);
        Assert.False(t.DentroDePlazo);
    }

    [Fact]
    public void Arrepentimiento_sin_pago_asociado_no_calcula_plazo()
    {
        var t = ServicioArrepentimiento.Nuevo("Ana", "ana@kiosco.com", "Lo de Ana", "", Ahora);
        Assert.Null(t.DentroDePlazo);
        Assert.Null(t.IdAbono);
    }

    [Fact]
    public void Arrepentimiento_acepta_mensaje_vacio()
    {
        var t = ServicioArrepentimiento.Nuevo("Ana", "ana@kiosco.com", "Lo de Ana", "  ", Ahora);
        Assert.Equal("", t.Mensaje);
        Assert.Equal(Arrepentimiento.Pendiente, t.Estado);
    }

    [Fact]
    public void PagoAsociado_toma_el_ultimo_aprobado_de_mercado_pago()
    {
        var viejo = Pago(Ahora.AddDays(-20));
        viejo.Id = 1;
        var nuevo = Pago(Ahora.AddDays(-1));
        nuevo.Id = 2;
        var admin = Pago(Ahora);
        admin.Id = 3;
        admin.Origen = Abono.OrigenAdmin;
        admin.IdPagoMp = null;

        var elegido = ServicioArrepentimiento.PagoAsociado([viejo, nuevo, admin]);
        Assert.Equal(2, elegido!.Id);
    }

    [Fact]
    public void PagoAsociado_ignora_pagos_del_admin_y_de_gestion()
    {
        var admin = Pago(Ahora);
        admin.Origen = Abono.OrigenAdmin;
        admin.IdPagoMp = "x";
        var gestion = Pago(Ahora);
        gestion.Origen = Abono.OrigenGestion;
        Assert.Null(ServicioArrepentimiento.PagoAsociado([admin, gestion]));
    }

    [Fact]
    public void Reintegrar_pasa_de_pendiente_a_reintegrado()
    {
        var t = ServicioArrepentimiento.Nuevo("Ana", "ana@kiosco.com", "A", "", Ahora);
        ServicioArrepentimiento.Reintegrar(t, "ok", aMano: true, Ahora, "admin");
        Assert.Equal(Arrepentimiento.Reintegrado, t.Estado);
        Assert.Equal("ok", t.Nota);
        Assert.Equal(Ahora, t.Resuelto);
    }

    [Fact]
    public void Rechazar_sin_motivo_falla()
    {
        var t = ServicioArrepentimiento.Nuevo("Ana", "ana@kiosco.com", "A", "", Ahora);
        Assert.Throws<ErrorNegocio>(() => ServicioArrepentimiento.Rechazar(t, "no", Ahora, "admin"));
    }

    [Fact]
    public void Resolver_un_tramite_ya_resuelto_falla()
    {
        var t = ServicioArrepentimiento.Nuevo("Ana", "ana@kiosco.com", "A", "", Ahora);
        ServicioArrepentimiento.Rechazar(t, "Fuera de plazo", Ahora, "admin");
        Assert.Throws<ErrorNegocio>(() => ServicioArrepentimiento.Reintegrar(t, null, false, Ahora, "admin"));
    }

    [Fact]
    public void Reintegrar_a_mano_sin_nota_falla()
    {
        var t = ServicioArrepentimiento.Nuevo("Ana", "ana@kiosco.com", "A", "", Ahora);
        Assert.Throws<ErrorNegocio>(() => ServicioArrepentimiento.Reintegrar(t, "", aMano: true, Ahora, "admin"));
    }

    [Fact]
    public void Reintegrar_abono_vuelve_al_vencimiento_anterior_y_no_renueva()
    {
        var venceAnterior = Ahora.AddDays(-5);
        var venceNuevo = Ahora.AddDays(25);
        var local = new Local
        {
            IdLocal = 1,
            Vence = venceNuevo,
            EstadoAbono = ServicioAbono.AlDia,
            Renueva = true,
            EstadoSuscripcion = ServicioAbono.DebitoActivo
        };
        var abono = new Abono
        {
            Id = 1,
            IdLocal = 1,
            Estado = Abono.Aprobado,
            Origen = Abono.OrigenMp,
            IdPagoMp = "pay",
            VenceAnterior = venceAnterior,
            VenceNuevo = venceNuevo,
            EstadoAnterior = ServicioAbono.AlDia
        };

        ServicioAbono.Reintegrar(local, abono);

        Assert.Equal(Abono.Reembolsado, abono.Estado);
        Assert.Equal(venceAnterior, local.Vence);
        Assert.False(local.Renueva);
        Assert.Equal(ServicioAbono.DebitoCancelado, local.EstadoSuscripcion);
    }

    [Fact]
    public void Reintegrar_abono_con_otro_pago_posterior_falla()
    {
        var local = new Local { IdLocal = 1, Vence = Ahora.AddDays(40), EstadoAbono = ServicioAbono.AlDia };
        var abono = new Abono
        {
            IdLocal = 1,
            Estado = Abono.Aprobado,
            VenceNuevo = Ahora.AddDays(20),
            VenceAnterior = Ahora
        };
        Assert.Throws<ErrorNegocio>(() => ServicioAbono.Reintegrar(local, abono));
    }

    [Fact]
    public void Arrepentimiento_de_tienda_con_pedido_de_otro_local_falla()
    {
        var pedido = Pedido(idLocal: 2);
        Assert.Throws<ErrorNegocio>(() =>
            ServicioArrepentimiento.DeLaTienda(1, "Kiosco", pedido, "Ana", "ana@kiosco.com", "", Ahora));
    }

    [Fact]
    public void Arrepentimiento_de_tienda_con_mail_distinto_al_del_pedido_falla()
    {
        var pedido = Pedido();
        Assert.Throws<ErrorNegocio>(() =>
            ServicioArrepentimiento.DeLaTienda(1, "Kiosco", pedido, "Ana", "otra@mail.com", "", Ahora));
    }

    [Fact]
    public void Arrepentimiento_de_tienda_con_pedido_cancelado_falla()
    {
        var pedido = Pedido();
        pedido.Estado = ServicioPedidosTienda.Cancelado;
        Assert.Throws<ErrorNegocio>(() =>
            ServicioArrepentimiento.DeLaTienda(1, "Kiosco", pedido, "Ana", "ana@kiosco.com", "", Ahora));
    }

    [Fact]
    public void Plazo_de_tienda_corre_desde_la_entrega()
    {
        var pedido = Pedido();
        pedido.Creado = Ahora.AddDays(-20);
        pedido.Entregado = Ahora.AddDays(-2);
        var t = ServicioArrepentimiento.DeLaTienda(1, "Kiosco", pedido, "Ana", "ana@kiosco.com", "", Ahora);
        Assert.True(t.DentroDePlazo);
        Assert.Equal(3, t.IdPedidoTienda);
    }

    [Fact]
    public void Plazo_de_tienda_sin_entregar_corre_desde_la_creacion()
    {
        var pedido = Pedido();
        pedido.Creado = Ahora.AddDays(-11);
        var t = ServicioArrepentimiento.DeLaTienda(1, "Kiosco", pedido, "Ana", "ana@kiosco.com", "", Ahora);
        Assert.False(t.DentroDePlazo);
    }

    [Fact]
    public void Reintegro_de_tienda_por_transferencia_anula_la_deuda_de_gestion()
    {
        var pedido = Pedido();
        pedido.MedioPago = ServicioPagoPedidoTienda.Transferencia;
        pedido.EstadoPago = ServicioPagoPedidoTienda.Pagado;
        var r = ServicioPagoPedidoTienda.ReintegrarPorArrepentimiento(pedido, Ahora);
        Assert.False(r.ReembolsarMp);
        Assert.True(r.AnularGestion);
        Assert.Equal(ServicioPagoPedidoTienda.Reembolsado, pedido.EstadoPago);
    }

    [Fact]
    public void Reintegro_de_tienda_por_efectivo_anula_la_deuda_de_gestion()
    {
        var pedido = Pedido();
        pedido.MedioPago = ServicioPagoPedidoTienda.Coordinar;
        pedido.Estado = ServicioPedidosTienda.Entregado;
        pedido.EstadoPago = ServicioPagoPedidoTienda.SinPago;
        pedido.Gestion = 500;
        var r = ServicioPagoPedidoTienda.ReintegrarPorArrepentimiento(pedido, Ahora);
        Assert.False(r.ReembolsarMp);
        Assert.True(r.AnularGestion);
    }

    [Fact]
    public void Reintegro_de_tienda_pagado_y_sin_entregar_cancela_con_reembolso()
    {
        var pedido = Pedido();
        pedido.IdPagoMp = "mp-1";
        var r = ServicioPagoPedidoTienda.ReintegrarPorArrepentimiento(pedido, Ahora);
        Assert.True(r.ReembolsarMp);
        Assert.False(r.AnularGestion);
        Assert.Equal(ServicioPedidosTienda.Cancelado, pedido.Estado);
        Assert.Equal(ServicioPagoPedidoTienda.Reembolsado, pedido.EstadoPago);
    }

    [Fact]
    public void Reintegro_de_tienda_sin_gestion_no_toca_deudas()
    {
        var pedido = Pedido();
        pedido.Gestion = 0;
        pedido.MedioPago = ServicioPagoPedidoTienda.Transferencia;
        var r = ServicioPagoPedidoTienda.ReintegrarPorArrepentimiento(pedido, Ahora);
        Assert.False(r.AnularGestion);
    }

    [Fact]
    public void Aviso_de_arrepentimiento_va_a_los_usuarios_con_permiso_de_pedidos()
    {
        var pedido = Pedido();
        var dueno = new Usuario { Id = 1, Rol = Roles.Dueno, Activo = true };
        var empleado = new Usuario { Id = 2, Rol = Roles.Empleado, Activo = true };
        var vinculos = new[]
        {
            new UsuarioLocal { IdUsuario = 1, IdLocal = 1 },
            new UsuarioLocal { IdUsuario = 2, IdLocal = 1 }
        };
        var avisos = ServicioAvisos.DePedido(
            ServicioAvisos.Arrepentimiento, pedido, vinculos, [dueno, empleado], [], empleadoVePedidos: false, Ahora);
        Assert.Single(avisos.Avisos);
        Assert.Equal(1, avisos.Avisos[0].IdUsuario);
        Assert.Equal(ServicioAvisos.Arrepentimiento, avisos.Avisos[0].Tipo);
    }
}
