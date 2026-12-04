using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioTiendaCuitTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    /// <summary>CUIT de prueba válido (20-12345678-6).</summary>
    private const string CuitOk = "20123456786";

    private static Local Tienda() => new()
    {
        IdLocal = 1,
        Activo = true,
        AliasTienda = "kiosco",
        EstadoTienda = ServicioTienda.Activa,
        EstadoAbono = ServicioAbono.AlDia,
        Vence = Ahora.AddDays(20)
    };

    [Fact]
    public void Tienda_sin_cuit_queda_cerrada_por_datos()
    {
        var local = Tienda();
        Assert.Equal(ServicioTienda.VistaCerrada, ServicioTienda.Vista(local, Ahora, tieneCuit: false));
        Assert.Equal("datos", ServicioTienda.MotivoCierre(local, Ahora, gestionVencida: false, tieneCuit: false));
    }

    [Fact]
    public void Publicar_tienda_sin_cuit_falla()
    {
        Assert.Throws<ErrorNegocio>(() =>
            ServicioTienda.ExigirCuitAlPublicar(ServicioTienda.Activa, null));
    }

    [Fact]
    public void Cuit_invalido_no_se_guarda_en_la_tienda()
    {
        var config = new ConfiguracionFiscal { IdLocal = 1 };
        Assert.Throws<ErrorNegocio>(() => ConfiguracionFiscal.GuardarCuitTienda(config, "123"));
        ConfiguracionFiscal.GuardarCuitTienda(config, CuitOk);
        Assert.Equal(CuitOk, config.Cuit);
        Assert.True(ConfiguracionFiscal.TieneCuit(config));
    }

    [Fact]
    public void Terminos_version_1_obligan_a_reaceptar()
    {
        var dueno = new Usuario { Rol = Roles.Dueno, VersionTerminos = "1" };
        Assert.False(ServicioTerminos.Vigente(dueno));
        Assert.Equal("2", ServicioTerminos.Version);
    }

    [Fact]
    public void Terminos_de_tienda_version_1_obligan_a_reaceptar_al_publicar()
    {
        var local = Tienda();
        local.VersionTerminosTienda = "1";
        Assert.False(ServicioTerminosTienda.Vigente(local));
        Assert.Throws<ErrorNegocio>(() =>
            ServicioTerminosTienda.ExigirAlPublicar(local, ServicioTienda.Activa, acepta: false, Ahora));
    }

    [Fact]
    public void Constancia_de_abono_lleva_plan_importe_fecha_e_id_de_pago()
    {
        var local = new Local { IdLocal = 1, Nombre = "Kiosco" };
        var abono = new Abono
        {
            Id = 8,
            IdLocal = 1,
            Estado = Abono.Aprobado,
            Importe = 20000,
            Descuento = 5000,
            IdPagoMp = "pay-88",
            Origen = Abono.OrigenMp,
            FechaAcreditacion = Ahora
        };
        var plan = new PlanAbono { Nombre = "Mensual" };
        var c = ServicioConstanciaAbono.Armar(abono, local, plan);
        Assert.Equal("Mensual", c.Plan);
        Assert.Equal(20000, c.Importe);
        Assert.Equal(5000, c.Descuento);
        Assert.Equal("pay-88", c.IdPagoMp);
        Assert.Equal(ServicioConstanciaAbono.Identificacion, c.Identificacion);
    }

    [Fact]
    public void Constancia_de_abono_de_otro_local_falla()
    {
        var abono = new Abono { IdLocal = 2, Estado = Abono.Aprobado };
        Assert.Throws<ErrorNegocio>(() =>
            ServicioConstanciaAbono.Armar(abono, new Local { IdLocal = 1 }, null));
    }
}
