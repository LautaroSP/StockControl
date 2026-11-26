using StockControl.Dominio;

namespace StockControl.Tests;

public class ConfiguracionInicialTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 11, 26, 12, 0, 0, TimeSpan.FromHours(-3));

    [Fact]
    public void Un_local_nuevo_esta_pendiente()
    {
        var local = new Local();

        Assert.False(local.ConfiguracionGuardada);
        Assert.True(ConfiguracionInicial.Pendiente(local));
    }

    [Fact]
    public void Marcar_deja_la_configuracion_guardada()
    {
        var local = new Local();

        ConfiguracionInicial.Marcar(local);

        Assert.True(local.ConfiguracionGuardada);
        Assert.False(ConfiguracionInicial.Pendiente(local));
    }

    [Fact]
    public void Marcar_otra_vez_sigue_guardada()
    {
        var local = new Local { ConfiguracionGuardada = true };

        ConfiguracionInicial.Marcar(local);

        Assert.True(local.ConfiguracionGuardada);
    }

    [Fact]
    public void Registro_alta_y_contratar_nacen_pendientes()
    {
        var (_, registro) = ServicioRegistro.Armar(new RegistroPedido
        {
            Nombre = "Ana",
            Email = "ana@kiosco.com",
            NombreUsuario = "ana",
            NombreLocal = "Lo de Ana",
            Modalidad = ServicioRegistro.Prueba,
            AceptaTerminos = true
        }, Ahora);

        Assert.True(ConfiguracionInicial.Pendiente(registro));
        Assert.True(ConfiguracionInicial.Pendiente(ServicioAdmin.NuevoLocal("Caballito", Ahora)));
        Assert.True(ConfiguracionInicial.Pendiente(ServicioAdmin.ContratarLocal("Belgrano")));
        Assert.True(ConfiguracionInicial.Pendiente(ServicioAdmin.AltaLocal("Flores", Ahora, yaTieneLocal: false)));
        Assert.True(ConfiguracionInicial.Pendiente(ServicioAdmin.AltaLocal("Villa Crespo", Ahora, yaTieneLocal: true)));
    }
}
