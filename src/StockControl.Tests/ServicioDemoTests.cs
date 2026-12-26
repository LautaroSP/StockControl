using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioDemoTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 26, 15, 0, 0, TimeSpan.FromHours(-3));

    [Fact]
    public void Marcar_deja_el_local_como_demo_con_vencimiento_de_cuatro_horas()
    {
        var local = new Local { Nombre = "Demo" };
        ServicioDemo.Marcar(local, Ahora, "127.0.0.1");

        Assert.True(local.EsDemo);
        Assert.Equal(Ahora.AddHours(4), local.VenceDemo);
        Assert.Equal("127.0.0.1", local.IpDemo);
        Assert.True(ServicioDemo.EstaViva(local, Ahora));
        Assert.False(local.AparecerEnTiendas);
        Assert.True(local.ExentoGestion);
    }

    [Fact]
    public void EstaViva_es_falso_despues_del_vencimiento()
    {
        var local = new Local();
        ServicioDemo.Marcar(local, Ahora, "1.1.1.1");

        Assert.False(ServicioDemo.EstaViva(local, Ahora.AddHours(4)));
    }

    [Fact]
    public void EstaViva_es_falso_si_el_local_no_es_demo()
    {
        var local = new Local { Activo = true, VenceDemo = Ahora.AddHours(-1) };
        Assert.False(ServicioDemo.EstaViva(local, Ahora));
    }

    [Fact]
    public void HayCupo_rechaza_al_llegar_al_tope_global()
    {
        Assert.False(ServicioDemo.HayCupo(80, 0, 80, 1));
        Assert.True(ServicioDemo.HayCupo(79, 0, 80, 1));
    }

    [Fact]
    public void HayCupo_rechaza_si_la_ip_ya_tiene_una_copia_viva()
    {
        Assert.False(ServicioDemo.HayCupo(3, 1, 80, 1));
        Assert.True(ServicioDemo.HayCupo(3, 0, 80, 1));
    }

    [Fact]
    public void OperacionExternaBloqueada_en_un_local_demo()
    {
        var local = new Local();
        ServicioDemo.Marcar(local, Ahora, "");
        Assert.True(ServicioDemo.OperacionExternaBloqueada(local));
    }

    [Fact]
    public void OperacionExternaBloqueada_es_falso_en_un_local_real()
    {
        Assert.False(ServicioDemo.OperacionExternaBloqueada(new Local()));
    }

    [Fact]
    public void Alias_usa_el_id_del_local()
    {
        Assert.Equal("demo-42", ServicioDemo.Alias(42));
    }
}
