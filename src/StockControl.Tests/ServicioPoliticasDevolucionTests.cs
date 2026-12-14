using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioPoliticasDevolucionTests
{
    private static Local Local() => new()
    {
        IdLocal = 1,
        Nombre = "Almagro",
        PoliticasDevolucion = "Cambio en 7 días"
    };

    [Fact]
    public void Asignar_vacio_deja_sin_politicas()
    {
        var local = Local();

        ServicioPoliticasDevolucion.Asignar(local, "   ");
        Assert.Equal("", local.PoliticasDevolucion);
        Assert.False(ServicioPoliticasDevolucion.Tiene(local));

        ServicioPoliticasDevolucion.Asignar(local, null);
        Assert.Equal("", local.PoliticasDevolucion);
    }

    [Fact]
    public void Asignar_recorta_espacios()
    {
        var local = Local();

        ServicioPoliticasDevolucion.Asignar(local, "  Cambio en 15 días.  ");

        Assert.Equal("Cambio en 15 días.", local.PoliticasDevolucion);
        Assert.True(ServicioPoliticasDevolucion.Tiene(local));
        Assert.Equal("Cambio en 15 días.", ServicioPoliticasDevolucion.Publico(local));
    }

    [Fact]
    public void Asignar_rechaza_si_pasa_el_tope()
    {
        var local = Local();
        var largo = new string('a', ServicioPoliticasDevolucion.LargoMaximo + 1);

        Assert.Throws<ErrorNegocio>(() => ServicioPoliticasDevolucion.Asignar(local, largo));
        Assert.Equal("Cambio en 7 días", local.PoliticasDevolucion);
    }

    [Fact]
    public void Asignar_guarda_texto()
    {
        var local = Local();
        var texto = new string('b', ServicioPoliticasDevolucion.LargoMaximo);

        ServicioPoliticasDevolucion.Asignar(local, texto);

        Assert.Equal(texto, local.PoliticasDevolucion);
        Assert.Equal(texto, ServicioPoliticasDevolucion.Publico(local));
    }
}
