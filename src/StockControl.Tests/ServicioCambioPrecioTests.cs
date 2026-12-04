using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioCambioPrecioTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    private static PlanAbono Mensual(decimal mes, decimal despues = 0) => new()
    {
        Id = 1,
        Nombre = "Mensual",
        Tipo = PlanAbono.Mensual,
        PrecioMes = mes,
        PrecioDespues = despues,
        Meses = despues > 0 ? 3 : 0,
        Activo = true
    };

    [Fact]
    public void Cambio_de_precio_se_registra_solo_si_sube()
    {
        var cambio = ServicioCambioPrecio.Detectar(Mensual(15000), Mensual(20000), Ahora);
        Assert.NotNull(cambio);
        Assert.Equal(15000, cambio!.PrecioMesAntes);
        Assert.Equal(20000, cambio.PrecioMes);
        Assert.Null(ServicioCambioPrecio.Detectar(Mensual(20000), Mensual(18000), Ahora));
        Assert.Null(ServicioCambioPrecio.Detectar(Mensual(20000), Mensual(20000), Ahora));
    }

    [Fact]
    public void Cambio_de_precio_no_se_registra_por_el_paso_del_precio_de_lanzamiento()
    {
        // El admin no toca el plan: Detectar compara el mismo registro antes/después de un PUT.
        // El paso lanzamiento→lista lo hace CortarDebito, no un CambioPrecio.
        var plan = Mensual(15000, 20000);
        Assert.Null(ServicioCambioPrecio.Detectar(plan, plan, Ahora));
    }

    [Fact]
    public void Suba_pacta_el_precio_viejo_hasta_el_vencimiento_del_local_al_dia()
    {
        var cambio = ServicioCambioPrecio.Detectar(Mensual(15000), Mensual(20000), Ahora)!;
        cambio.Id = 9;
        var vence = Ahora.AddDays(10);
        var local = new Local { IdLocal = 1, Activo = true, EstadoAbono = ServicioAbono.AlDia, Vence = vence };
        var abono = new Abono
        {
            IdLocal = 1,
            IdPlan = 1,
            Estado = Abono.Aprobado,
            Origen = Abono.OrigenMp,
            Meses = 1,
            Importe = 15000,
            VenceNuevo = vence,
            FechaAcreditacion = Ahora.AddDays(-20)
        };

        var pactados = ServicioCambioPrecio.Pactar(cambio, [local], [abono], Ahora);
        Assert.Single(pactados);
        Assert.Equal(15000, pactados[0].Importe);
        Assert.Equal(vence, pactados[0].HastaVence);
    }

    [Fact]
    public void Suba_no_pacta_locales_en_prueba_ni_vencidos()
    {
        var cambio = ServicioCambioPrecio.Detectar(Mensual(15000), Mensual(20000), Ahora)!;
        cambio.Id = 1;
        var prueba = new Local { IdLocal = 1, Activo = true, EstadoAbono = ServicioAbono.Trial, Vence = Ahora.AddDays(3) };
        var vencido = new Local { IdLocal = 2, Activo = true, EstadoAbono = ServicioAbono.Vencido, Vence = Ahora.AddDays(-1) };
        Assert.Empty(ServicioCambioPrecio.Pactar(cambio, [prueba, vencido], [], Ahora));
    }

    [Fact]
    public void Suba_no_pacta_ni_avisa_al_local_con_el_anio_pago()
    {
        var cambio = ServicioCambioPrecio.Detectar(Mensual(15000), Mensual(20000), Ahora)!;
        cambio.Id = 1;
        var vence = Ahora.AddMonths(8);
        var local = new Local { IdLocal = 1, Activo = true, EstadoAbono = ServicioAbono.AlDia, Vence = vence };
        var anual = new Abono
        {
            IdLocal = 1,
            IdPlan = 2,
            Estado = Abono.Aprobado,
            Origen = Abono.OrigenMp,
            Meses = 12,
            Importe = 180000,
            VenceNuevo = vence
        };
        Assert.Empty(ServicioCambioPrecio.Pactar(cambio, [local], [anual], Ahora));
    }

    [Fact]
    public void Renovacion_del_periodo_en_curso_cobra_el_precio_pactado()
    {
        var pactado = new PrecioPactado { Importe = 15000, HastaVence = Ahora.AddDays(5) };
        Assert.Equal(15000, ServicioCambioPrecio.ImporteParaCobro(pactado, Ahora, 20000));
    }

    [Fact]
    public void Cobro_de_un_periodo_que_empieza_en_el_vencimiento_pactado_cobra_el_precio_nuevo()
    {
        var hasta = Ahora.AddDays(5);
        var pactado = new PrecioPactado { Importe = 15000, HastaVence = hasta };
        Assert.Equal(20000, ServicioCambioPrecio.ImporteParaCobro(pactado, hasta, 20000));
    }

    [Fact]
    public void Aviso_de_precio_queda_pendiente_hasta_confirmar_lectura()
    {
        var cambio = new CambioPrecio { Id = 1, IdPlan = 1, PrecioMes = 20000, Fecha = Ahora };
        var pactado = new PrecioPactado { IdCambio = 1, IdLocal = 1, Importe = 15000 };
        var plan = Mensual(20000);
        var local = new Local { IdLocal = 1, EstadoSuscripcion = ServicioAbono.DebitoActivo };
        var pendientes = ServicioCambioPrecio.Pendientes([cambio], [pactado], [], [plan], local, idUsuario: 5, Roles.Dueno);
        Assert.Single(pendientes);

        var lectura = ServicioCambioPrecio.Confirmar(1, 5, 1, Ahora);
        Assert.Empty(ServicioCambioPrecio.Pendientes([cambio], [pactado], [lectura], [plan], local, 5, Roles.Dueno));
    }

    [Fact]
    public void Lectura_de_un_usuario_no_cuenta_para_otro()
    {
        var cambio = new CambioPrecio { Id = 1, IdPlan = 1, PrecioMes = 20000, Fecha = Ahora };
        var pactado = new PrecioPactado { IdCambio = 1, IdLocal = 1, Importe = 15000 };
        var lectura = ServicioCambioPrecio.Confirmar(1, 5, 1, Ahora);
        var local = new Local { IdLocal = 1 };
        var avisos = ServicioCambioPrecio.Pendientes([cambio], [pactado], [lectura], [Mensual(20000)], local, 9, Roles.Socio);
        Assert.Single(avisos);
    }

    [Fact]
    public void Aviso_de_precio_no_se_muestra_a_empleados()
    {
        var cambio = new CambioPrecio { Id = 1, IdPlan = 1, PrecioMes = 20000, Fecha = Ahora };
        var pactado = new PrecioPactado { IdCambio = 1, IdLocal = 1, Importe = 15000 };
        var local = new Local { IdLocal = 1 };
        Assert.Empty(ServicioCambioPrecio.Pendientes([cambio], [pactado], [], [Mensual(20000)], local, 1, Roles.Empleado));
    }
}
