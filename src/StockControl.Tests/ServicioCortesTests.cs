using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioCortesTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Corte_de_48_horas_justas_no_da_descuento() =>
        Assert.Equal(0, ServicioCortes.Porcentaje(TimeSpan.FromHours(48)));

    [Fact]
    public void Corte_de_48_horas_y_un_minuto_da_25() =>
        Assert.Equal(25, ServicioCortes.Porcentaje(TimeSpan.FromHours(48).Add(TimeSpan.FromMinutes(1))));

    [Fact]
    public void Corte_de_72_horas_y_un_minuto_da_50() =>
        Assert.Equal(50, ServicioCortes.Porcentaje(TimeSpan.FromHours(72).Add(TimeSpan.FromMinutes(1))));

    [Fact]
    public void Corte_de_5_dias_y_un_minuto_da_75() =>
        Assert.Equal(75, ServicioCortes.Porcentaje(TimeSpan.FromHours(120).Add(TimeSpan.FromMinutes(1))));

    [Fact]
    public void Corte_de_7_dias_y_un_minuto_es_gratis() =>
        Assert.Equal(100, ServicioCortes.Porcentaje(TimeSpan.FromHours(168).Add(TimeSpan.FromMinutes(1))));

    [Fact]
    public void Corte_alcanza_solo_locales_al_dia_al_empezar()
    {
        var alDia = new Local { IdLocal = 1, Activo = true, EstadoAbono = ServicioAbono.AlDia, Vence = Ahora.AddDays(10) };
        var vencido = new Local { IdLocal = 2, Activo = true, EstadoAbono = ServicioAbono.Vencido, Vence = Ahora.AddDays(-1) };
        var afectados = ServicioCortes.Afectados([alDia, vencido], Ahora);
        Assert.Single(afectados);
        Assert.Equal(1, afectados[0].IdLocal);
    }

    [Fact]
    public void Corte_no_alcanza_locales_en_prueba()
    {
        var prueba = new Local { IdLocal = 1, Activo = true, EstadoAbono = ServicioAbono.Trial, Vence = Ahora.AddDays(5) };
        Assert.Empty(ServicioCortes.Afectados([prueba], Ahora));
    }

    [Fact]
    public void Descuento_del_mensual_es_sobre_el_importe_del_cobro()
    {
        var d = new DescuentoAbono { Porcentaje = 25 };
        var plan = new PlanAbono { Tipo = PlanAbono.Mensual, PrecioMes = 20000 };
        Assert.Equal(5000, ServicioCortes.Importe(d, plan, 20000));
    }

    [Fact]
    public void Descuento_del_anual_es_sobre_un_mes()
    {
        var d = new DescuentoAbono { Porcentaje = 50 };
        var plan = new PlanAbono { Tipo = PlanAbono.Anual, PrecioMes = 15000, Meses = 12 };
        Assert.Equal(7500, ServicioCortes.Importe(d, plan, 180000));
    }

    [Fact]
    public void Descuento_gratis_en_el_mensual_acredita_el_mes_sin_cobro()
    {
        var local = new Local
        {
            IdLocal = 1,
            EstadoAbono = ServicioAbono.AlDia,
            Vence = Ahora.AddDays(2),
            Renueva = true
        };
        var abono = ServicioAbono.AcreditarCompensacion(local, Ahora, idPlan: 1, descuento: 20000);
        Assert.Equal(Abono.OrigenCompensacion, abono.Origen);
        Assert.Equal(0, abono.Importe);
        Assert.Equal(20000, abono.Descuento);
        Assert.Equal(Abono.Aprobado, abono.Estado);
        Assert.True(local.Vence > Ahora.AddDays(2));
    }

    [Fact]
    public void Dos_descuentos_pendientes_se_usan_de_a_uno()
    {
        var a = new DescuentoAbono { Id = 1, Estado = DescuentoAbono.Pendiente, Creado = Ahora };
        var b = new DescuentoAbono { Id = 2, Estado = DescuentoAbono.Pendiente, Creado = Ahora.AddHours(1) };
        Assert.Equal(1, ServicioCortes.Siguiente([b, a])!.Id);

        var abono = new Abono { Id = 9 };
        ServicioCortes.Usar(a, abono, Ahora);
        Assert.Equal(DescuentoAbono.Usado, a.Estado);
        Assert.Equal(9, a.IdAbono);
        Assert.Equal(2, ServicioCortes.Siguiente([a, b])!.Id);
    }

    [Fact]
    public void Corte_con_fin_antes_del_inicio_falla()
    {
        Assert.Throws<ErrorNegocio>(() =>
            ServicioCortes.Nuevo(Ahora, Ahora.AddHours(-1), "caída", Ahora));
    }
}
