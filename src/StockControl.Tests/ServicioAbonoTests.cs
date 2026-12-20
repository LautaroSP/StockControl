using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioAbonoTests
{
    private static readonly TimeSpan Ar = TimeSpan.FromHours(-3);
    private static readonly DateTimeOffset Ahora = new(2026, 10, 10, 19, 45, 0, Ar);

    private static Local Local(DateTimeOffset? vence, string estado = ServicioAbono.AlDia) =>
        new() { IdLocal = 1, Nombre = "Almagro", EstadoAbono = estado, Vence = vence };

    [Fact]
    public void Pago_vence_el_mismo_dia_del_mes_siguiente_a_la_misma_hora()
    {
        var vence = ServicioAbono.VencePorPago(Ahora);

        Assert.Equal(new DateTimeOffset(2026, 11, 10, 19, 45, 0, Ar), vence);
    }

    [Fact]
    public void Pago_del_31_vence_el_ultimo_dia_del_mes_siguiente()
    {
        var vence = ServicioAbono.VencePorPago(new DateTimeOffset(2027, 1, 31, 10, 0, 0, Ar));

        Assert.Equal(new DateTimeOffset(2027, 2, 28, 10, 0, 0, Ar), vence);
    }

    [Fact]
    public void Pago_a_la_noche_no_corre_el_dia()
    {
        var vence = ServicioAbono.VencePorPago(new DateTimeOffset(2027, 1, 30, 22, 0, 0, Ar));

        Assert.Equal(new DateTimeOffset(2027, 2, 28, 22, 0, 0, Ar), vence);
    }

    [Fact]
    public void Faltando_5_dias_esta_por_vencer()
    {
        var estado = ServicioAbono.Estado(Local(Ahora.AddDays(5)), Ahora);

        Assert.Equal(ServicioAbono.PorVencer, estado.Estado);
        Assert.Equal(5, estado.DiasRestantes);
        Assert.True(estado.PuedeOperarCaja);
    }

    [Fact]
    public void Faltando_6_dias_esta_al_dia()
    {
        var estado = ServicioAbono.Estado(Local(Ahora.AddDays(6)), Ahora);

        Assert.Equal(ServicioAbono.AlDia, estado.Estado);
    }

    [Fact]
    public void Al_llegar_la_hora_del_vencimiento_no_opera_caja()
    {
        var estado = ServicioAbono.Estado(Local(Ahora), Ahora);

        Assert.Equal(ServicioAbono.Vencido, estado.Estado);
        Assert.False(estado.PuedeOperarCaja);
    }

    [Fact]
    public void Un_minuto_antes_del_vencimiento_opera_caja()
    {
        var estado = ServicioAbono.Estado(Local(Ahora.AddMinutes(1)), Ahora);

        Assert.True(estado.PuedeOperarCaja);
    }

    [Fact]
    public void Trial_vigente_muestra_dias_restantes()
    {
        var inicio = Ahora.AddDays(-2);
        var estado = ServicioAbono.Estado(Local(ServicioAbono.VenceTrial(inicio), ServicioAbono.Trial), Ahora);

        Assert.Equal(ServicioAbono.Trial, estado.Estado);
        Assert.Equal(5, estado.DiasRestantes);
        Assert.True(estado.PuedeOperarCaja);
    }

    [Fact]
    public void Trial_vencido_no_opera_caja()
    {
        var inicio = Ahora.AddDays(-8);
        var estado = ServicioAbono.Estado(Local(ServicioAbono.VenceTrial(inicio), ServicioAbono.Trial), Ahora);

        Assert.Equal(ServicioAbono.Vencido, estado.Estado);
        Assert.False(estado.PuedeOperarCaja);
    }

    [Fact]
    public void Local_sin_vencimiento_cuenta_como_vencido()
    {
        var estado = ServicioAbono.Estado(Local(null), Ahora);

        Assert.Equal(ServicioAbono.Vencido, estado.Estado);
        Assert.False(estado.PuedeOperarCaja);
    }

    [Fact]
    public void Total_mensual_es_locales_por_el_precio_de_lista()
    {
        Assert.Equal(60_000m, ServicioAbono.TotalMensual(3));
    }

    private static Local ConDebito(DateTimeOffset? vence, string debito = ServicioAbono.DebitoActivo)
    {
        var local = Local(vence);
        local.EstadoSuscripcion = debito;
        return local;
    }

    [Fact]
    public void Renovar_antes_de_vencer_suma_un_mes_desde_el_vencimiento()
    {
        var vence = Ahora.AddDays(3);

        var nuevo = ServicioAbono.VencePorRenovacion(Local(vence), Ahora);

        Assert.Equal(ServicioAbono.VencePorPago(vence), nuevo);
    }

    [Fact]
    public void Renovar_vencido_cuenta_desde_el_pago()
    {
        var nuevo = ServicioAbono.VencePorRenovacion(Local(Ahora.AddDays(-2)), Ahora);

        Assert.Equal(ServicioAbono.VencePorPago(Ahora), nuevo);
    }

    [Fact]
    public void Pagar_en_trial_corta_el_trial_y_cuenta_desde_el_pago()
    {
        var nuevo = ServicioAbono.VencePorRenovacion(Local(Ahora.AddDays(4), ServicioAbono.Trial), Ahora);

        Assert.Equal(ServicioAbono.VencePorPago(Ahora), nuevo);
    }

    [Fact]
    public void Acreditar_deja_el_local_al_dia_y_guarda_vencimientos()
    {
        var vence = Ahora.AddDays(-1);
        var local = Local(vence);
        var abono = ServicioAbono.NuevoAbono(local.IdLocal, Abono.OrigenMp, Ahora);

        ServicioAbono.Acreditar(local, abono, Ahora, "123");

        Assert.Equal(Abono.Aprobado, abono.Estado);
        Assert.Equal("123", abono.IdPagoMp);
        Assert.Equal(vence, abono.VenceAnterior);
        Assert.Equal(ServicioAbono.VencePorPago(Ahora), abono.VenceNuevo);
        Assert.Equal(ServicioAbono.AlDia, local.EstadoAbono);
        Assert.Equal(abono.VenceNuevo, local.Vence);
    }

    [Fact]
    public void Acreditar_el_anio_suma_doce_meses_y_no_renueva()
    {
        var local = Local(null, ServicioAbono.Trial);
        var abono = ServicioAbono.NuevoAbono(local.IdLocal, Abono.OrigenMp, Ahora, 180_000m, 12, 2);

        ServicioAbono.Acreditar(local, abono, Ahora, "9");

        Assert.False(local.Renueva);
        Assert.Equal(ServicioAbono.VencePorMeses(Ahora, 12), local.Vence);
        Assert.Equal(180_000m, abono.Importe);
    }

    [Fact]
    public void Abono_ya_aprobado_no_se_acredita_dos_veces()
    {
        var local = Local(Ahora.AddDays(-1));
        var abono = ServicioAbono.NuevoAbono(local.IdLocal, Abono.OrigenMp, Ahora);
        ServicioAbono.Acreditar(local, abono, Ahora, "123");
        var venceTrasPrimerPago = local.Vence;

        Assert.Throws<ErrorNegocio>(() => ServicioAbono.Acreditar(local, abono, Ahora, "123"));
        Assert.Equal(venceTrasPrimerPago, local.Vence);
    }

    [Theory]
    [InlineData("rejected", "ARS", 14999)]
    [InlineData("approved", "USD", 14999)]
    [InlineData("approved", "ARS", 100)]
    public void Pago_no_aprobado_o_con_otro_importe_no_activa(string estado, string moneda, decimal importe)
    {
        Assert.Throws<ErrorNegocio>(() => ServicioAbono.ValidarPagoMp(estado, moneda, importe));
    }

    [Fact]
    public void Debito_activo_da_3_dias_de_gracia_despues_del_vencimiento()
    {
        var local = ConDebito(Ahora.AddDays(-2));

        var estado = ServicioAbono.Estado(local, Ahora);

        Assert.True(estado.PuedeOperarCaja);
        Assert.True(estado.EnGracia);
        Assert.Equal(1, estado.DiasRestantes);
        Assert.False(ServicioAbono.Estado(local, Ahora.AddDays(1)).PuedeOperarCaja);
    }

    [Theory]
    [InlineData(ServicioAbono.DebitoPausado)]
    [InlineData(ServicioAbono.DebitoCancelado)]
    public void Debito_pausado_o_cancelado_no_da_gracia(string debito)
    {
        var estado = ServicioAbono.Estado(ConDebito(Ahora.AddMinutes(-1), debito), Ahora);

        Assert.Equal(ServicioAbono.Vencido, estado.Estado);
        Assert.False(estado.PuedeOperarCaja);
    }

    [Fact]
    public void Cobro_del_debito_en_la_gracia_renueva_desde_el_vencimiento()
    {
        var vence = Ahora.AddDays(-2);

        var nuevo = ServicioAbono.VencePorRenovacion(ConDebito(vence), Ahora);

        Assert.Equal(ServicioAbono.VencePorPago(vence), nuevo);
    }

    [Fact]
    public void Debito_activo_no_deja_pagar_este_mes()
    {
        var error = Assert.Throws<ErrorNegocio>(() => ServicioAbono.ValidarPagoManual(ConDebito(Ahora.AddDays(10))));

        Assert.Equal("Cancelá el débito automático para pagar este mes.", error.Message);
    }

    [Fact]
    public void Pago_del_admin_deja_el_local_al_dia_un_mes()
    {
        var local = Local(Ahora.AddDays(4), ServicioAbono.Trial);

        var abono = ServicioAbono.RegistrarPagoAdmin(local, Ahora, ServicioAdmin.CanalTransferencia);

        Assert.Equal(Abono.OrigenAdmin, abono.Origen);
        Assert.Equal(Abono.Aprobado, abono.Estado);
        Assert.Null(abono.IdPagoMp);
        Assert.Equal(ServicioAbono.PrecioMensual, abono.Importe);
        Assert.Equal(ServicioAbono.Trial, abono.EstadoAnterior);
        Assert.Equal(ServicioAdmin.CanalTransferencia, abono.Canal);
        Assert.Equal(ServicioAbono.AlDia, local.EstadoAbono);
        Assert.Equal(ServicioAbono.VencePorPago(Ahora), local.Vence);
    }

    [Fact]
    public void Anular_pago_admin_vuelve_al_trial_y_al_vencimiento_anterior()
    {
        var vence = Ahora.AddDays(4);
        var local = Local(vence, ServicioAbono.Trial);
        var abono = ServicioAbono.RegistrarPagoAdmin(local, Ahora, ServicioAdmin.CanalTransferencia);

        ServicioAbono.AnularPagoAdmin(local, abono);

        Assert.Equal(Abono.Anulado, abono.Estado);
        Assert.Equal(ServicioAbono.Trial, local.EstadoAbono);
        Assert.Equal(vence, local.Vence);
    }

    [Fact]
    public void Anular_dos_veces_el_mismo_pago_no_cambia_el_local()
    {
        var vence = Ahora.AddDays(4);
        var local = Local(vence, ServicioAbono.Trial);
        var abono = ServicioAbono.RegistrarPagoAdmin(local, Ahora, ServicioAdmin.CanalTransferencia);
        ServicioAbono.AnularPagoAdmin(local, abono);

        var error = Assert.Throws<ErrorNegocio>(() => ServicioAbono.AnularPagoAdmin(local, abono));

        Assert.Equal("No hay un pago para anular.", error.Message);
        Assert.Equal(vence, local.Vence);
        Assert.Equal(ServicioAbono.Trial, local.EstadoAbono);
    }

    [Fact]
    public void Anular_un_pago_de_mercado_pago_no_lo_permite()
    {
        var vence = Ahora.AddDays(20);
        var local = Local(vence);
        var abono = ServicioAbono.NuevoAbono(local.IdLocal, Abono.OrigenMp, Ahora);
        abono.Estado = Abono.Aprobado;
        abono.VenceNuevo = vence;

        var error = Assert.Throws<ErrorNegocio>(() => ServicioAbono.AnularPagoAdmin(local, abono));

        Assert.Equal("Ese pago lo hizo Mercado Pago.", error.Message);
        Assert.Equal(vence, local.Vence);
        Assert.Equal(Abono.Aprobado, abono.Estado);
    }

    [Fact]
    public void Pago_del_admin_con_debito_activo_no_cambia_el_vencimiento()
    {
        var vence = Ahora.AddDays(10);
        var local = ConDebito(vence);

        var error = Assert.Throws<ErrorNegocio>(() => ServicioAbono.RegistrarPagoAdmin(local, Ahora, ServicioAdmin.CanalEfectivo));

        Assert.Equal("Cancelá el débito automático para pagar este mes.", error.Message);
        Assert.Equal(vence, local.Vence);
    }

    [Fact]
    public void Sin_debito_activo_se_puede_pagar_este_mes()
    {
        var local = ConDebito(Ahora.AddDays(10), ServicioAbono.DebitoCancelado);

        ServicioAbono.ValidarPagoManual(local);
    }

    [Fact]
    public void Debito_de_local_al_dia_arranca_en_el_vencimiento()
    {
        var vence = Ahora.AddDays(10);

        Assert.Equal(vence, ServicioAbono.InicioDebito(Local(vence), Ahora));
    }

    [Fact]
    public void Debito_de_local_vencido_o_en_prueba_arranca_ya()
    {
        Assert.Equal(Ahora, ServicioAbono.InicioDebito(Local(Ahora.AddDays(-1)), Ahora));
        Assert.Equal(Ahora, ServicioAbono.InicioDebito(Local(Ahora.AddDays(4), ServicioAbono.Trial), Ahora));
    }

    [Theory]
    [InlineData("pending", ServicioAbono.DebitoPendiente)]
    [InlineData("authorized", ServicioAbono.DebitoActivo)]
    [InlineData("paused", ServicioAbono.DebitoPausado)]
    [InlineData("cancelled", ServicioAbono.DebitoCancelado)]
    public void Estado_de_suscripcion_de_mp_se_traduce(string estadoMp, string esperado)
    {
        Assert.Equal(esperado, ServicioAbono.EstadoSuscripcionMp(estadoMp));
    }

    [Fact]
    public void Estado_de_suscripcion_desconocido_da_error()
    {
        Assert.Throws<ErrorNegocio>(() => ServicioAbono.EstadoSuscripcionMp("raro"));
    }

    [Fact]
    public void El_mes_suma_solo_los_locales_pagos()
    {
        string[] estados = [ServicioAbono.AlDia, ServicioAbono.PorVencer, ServicioAbono.Trial, ServicioAbono.Vencido];

        Assert.Equal(ServicioAbono.PrecioMensual * 2, ServicioAbono.TotalDelMes(estados));
    }

    [Fact]
    public void Acreditar_un_local_pendiente_lo_deja_al_dia_un_mes()
    {
        var local = ServicioAdmin.ContratarLocal("Sur");
        local.IdLocal = 4;
        var abono = ServicioAbono.NuevoAbono(local.IdLocal, Abono.OrigenMp, Ahora);
        ServicioAbono.Acreditar(local, abono, Ahora, "mp-1");

        Assert.Equal(ServicioAbono.AlDia, local.EstadoAbono);
        Assert.Equal(ServicioAbono.VencePorPago(Ahora), local.Vence);
        Assert.True(ServicioAbono.Estado(local, Ahora).PuedeOperarCaja);
    }

    [Fact]
    public void Marcar_pago_de_un_local_pendiente_lo_deja_al_dia_un_mes()
    {
        var local = ServicioAdmin.ContratarLocal("Sur");
        var abono = ServicioAbono.RegistrarPagoAdmin(local, Ahora, ServicioAdmin.CanalTransferencia);

        Assert.Equal(ServicioAbono.AlDia, local.EstadoAbono);
        Assert.Equal(ServicioAbono.VencePorPago(Ahora), local.Vence);
        Assert.Equal(abono.VenceNuevo, local.Vence);
    }

    [Fact]
    public void El_pendiente_no_suma_en_el_total_del_mes()
    {
        string[] estados = [ServicioAbono.Trial, ServicioAbono.Pendiente, ServicioAbono.AlDia];

        Assert.Equal(ServicioAbono.PrecioMensual, ServicioAbono.TotalDelMes(estados));
    }

    [Theory]
    [InlineData(Abono.OrigenMp)]
    [InlineData(Abono.OrigenGestion)]
    public void Pago_unico_pendiente_y_reciente_se_concilia(string origen)
    {
        var abono = new Abono { Estado = Abono.Pendiente, Origen = origen, FechaCreacion = Ahora.AddHours(-2) };

        Assert.True(ServicioAbono.EsperaPagoMp(abono, Ahora));
    }

    [Fact]
    public void Abono_aprobado_no_se_concilia()
    {
        var abono = new Abono { Estado = Abono.Aprobado, Origen = Abono.OrigenMp, FechaCreacion = Ahora.AddHours(-2) };

        Assert.False(ServicioAbono.EsperaPagoMp(abono, Ahora));
    }

    [Theory]
    [InlineData(Abono.OrigenAdmin)]
    [InlineData(Abono.OrigenDebito)]
    public void Abono_sin_pago_unico_de_mercado_pago_no_se_concilia(string origen)
    {
        var abono = new Abono { Estado = Abono.Pendiente, Origen = origen, FechaCreacion = Ahora.AddHours(-2) };

        Assert.False(ServicioAbono.EsperaPagoMp(abono, Ahora));
    }

    [Fact]
    public void Abono_pendiente_viejo_deja_de_conciliarse()
    {
        var abono = new Abono
        {
            Estado = Abono.Pendiente,
            Origen = Abono.OrigenMp,
            FechaCreacion = Ahora.AddDays(-ServicioAbono.DiasConciliacion - 1)
        };

        Assert.False(ServicioAbono.EsperaPagoMp(abono, Ahora));
    }
}
