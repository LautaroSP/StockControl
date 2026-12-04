using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioPlanesTests
{
    private static PlanAbono Mensual() => new()
    {
        Id = 1,
        Nombre = "Mensual",
        Tipo = PlanAbono.Mensual,
        PrecioMes = ServicioPlanes.PrecioLanzamiento,
        PrecioDespues = ServicioPlanes.PrecioLista,
        Meses = ServicioPlanes.MesesLanzamiento,
        Activo = true
    };

    private static PlanAbono Anual() => new()
    {
        Id = 2,
        Nombre = "Anual",
        Tipo = PlanAbono.Anual,
        PrecioMes = ServicioPlanes.PrecioLanzamiento,
        Meses = ServicioPlanes.MesesAnual,
        Activo = true
    };

    private static PlanAbono Promo() => new()
    {
        Id = 3,
        Nombre = "Lanzamiento extra",
        Tipo = PlanAbono.Promo,
        PrecioMes = 10_000m,
        PrecioDespues = ServicioPlanes.PrecioLista,
        Meses = 1,
        Activo = true
    };

    [Fact]
    public void El_mes_sale_quince_mil_los_primeros_tres_y_despues_veinte_mil()
    {
        var plan = Mensual();

        Assert.Equal(15_000m, ServicioPlanes.Importe(plan, 0));
        Assert.Equal(15_000m, ServicioPlanes.Importe(plan, 2));
        Assert.Equal(20_000m, ServicioPlanes.Importe(plan, 3));
    }

    [Fact]
    public void El_anio_se_cobra_de_una_vez_y_no_entra_en_el_conteo_del_mes()
    {
        var anual = Anual();

        Assert.Equal(180_000m, ServicioPlanes.Importe(anual, 0));
        Assert.Equal(12, ServicioPlanes.MesesQueSuma(anual));
        Assert.Equal(0, ServicioPlanes.MesesCobrados(new[]
        {
            new Abono { Estado = Abono.Aprobado, Origen = Abono.OrigenMp, IdPlan = anual.Id, Meses = 12 }
        }, Mensual()));
    }

    [Fact]
    public void Una_promo_se_ofrece_hasta_agotar_sus_meses()
    {
        var promo = Promo();
        var usada = new Abono { Estado = Abono.Aprobado, Origen = Abono.OrigenMp, IdPlan = promo.Id, Meses = 1 };

        Assert.True(ServicioPlanes.SeOfrece(promo, 0));
        Assert.False(ServicioPlanes.SeOfrece(promo, ServicioPlanes.MesesCobrados(new[] { usada }, promo)));
        Assert.True(ServicioPlanes.SeOfrece(Mensual(), 9));
    }

    [Fact]
    public void Los_meses_viejos_sin_plan_cuentan_para_el_mensual()
    {
        var viejos = new[]
        {
            new Abono { Estado = Abono.Aprobado, Origen = Abono.OrigenMp, Meses = 1 },
            new Abono { Estado = Abono.Aprobado, Origen = Abono.OrigenDebito, Meses = 1 },
            new Abono { Estado = Abono.Aprobado, Origen = Abono.OrigenGestion, Meses = 1 }
        };

        Assert.Equal(2, ServicioPlanes.MesesCobrados(viejos, Mensual()));
    }

    [Fact]
    public void El_debito_se_corta_al_tercer_mes_de_quince_mil()
    {
        var plan = Mensual();

        Assert.False(ServicioPlanes.CortarDebito(plan, 2, 15_000m));
        Assert.True(ServicioPlanes.CortarDebito(plan, 3, 15_000m));
        Assert.False(ServicioPlanes.CortarDebito(plan, 3, 14_999m));
    }

    [Fact]
    public void El_plan_mensual_no_se_puede_apagar()
    {
        var plan = Mensual();
        plan.Activo = false;

        var error = Assert.Throws<ErrorNegocio>(() => ServicioPlanes.Validar(plan));

        Assert.Equal("El plan mensual queda siempre publicado.", error.Message);
    }

    [Fact]
    public void Elegir_sin_id_devuelve_el_mensual_y_una_promo_apagada_no()
    {
        var promo = Promo();
        promo.Activo = false;
        var planes = new[] { Mensual(), Anual(), promo };

        Assert.Equal(PlanAbono.Mensual, ServicioPlanes.Elegir(planes, 0).Tipo);
        Assert.Equal(2, ServicioPlanes.Elegir(planes, 2).Id);
        Assert.Throws<ErrorNegocio>(() => ServicioPlanes.Elegir(planes, 3));
    }
}
