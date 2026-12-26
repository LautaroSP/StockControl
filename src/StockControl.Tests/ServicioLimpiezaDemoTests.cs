using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioLimpiezaDemoTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 26, 18, 0, 0, TimeSpan.FromHours(-3));

    [Fact]
    public void SePuedeBorrar_solo_si_es_demo_y_esta_vencida()
    {
        var local = new Local();
        ServicioDemo.Marcar(local, Ahora, "1.1.1.1");
        Assert.False(ServicioLimpiezaDemo.SePuedeBorrar(local, Ahora));

        local.VenceDemo = Ahora;
        Assert.True(ServicioLimpiezaDemo.SePuedeBorrar(local, Ahora));
    }

    [Fact]
    public void SePuedeBorrar_es_falso_en_un_local_real_aunque_este_inactivo()
    {
        var local = new Local { Activo = false, EsDemo = false };
        Assert.False(ServicioLimpiezaDemo.SePuedeBorrar(local, Ahora));
    }

    [Fact]
    public void Vencer_corta_la_sesion_y_apaga_el_local()
    {
        var local = new Local();
        ServicioDemo.Marcar(local, Ahora, "1.1.1.1");
        var usuario = new Usuario { VersionSesion = 1, Activo = true };

        ServicioLimpiezaDemo.Vencer(local, usuario, Ahora.AddMinutes(10));

        Assert.False(local.Activo);
        Assert.Equal(Ahora.AddMinutes(10), local.VenceDemo);
        Assert.False(usuario.Activo);
        Assert.Equal(2, usuario.VersionSesion);
    }
}
