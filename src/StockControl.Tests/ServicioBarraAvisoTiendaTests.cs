using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioBarraAvisoTiendaTests
{
    private static Local Local() => new()
    {
        IdLocal = 1,
        Nombre = "Almagro",
        MensajeBarraTienda = "Envío gratis",
        ColorBarraTienda = "#2a6b52"
    };

    [Fact]
    public void Asignar_vacio_deja_sin_barra()
    {
        var local = Local();

        ServicioBarraAvisoTienda.Asignar(local, "   ", null);

        Assert.Equal("", local.MensajeBarraTienda);
        Assert.False(ServicioBarraAvisoTienda.Tiene(local));
    }

    [Fact]
    public void Asignar_recorta_espacios()
    {
        var local = Local();

        ServicioBarraAvisoTienda.Asignar(local, "  3 cuotas sin interés  ", null);

        Assert.Equal("3 cuotas sin interés", local.MensajeBarraTienda);
        Assert.True(ServicioBarraAvisoTienda.Tiene(local));
    }

    [Fact]
    public void Asignar_pasa_saltos_de_linea_a_espacio()
    {
        var local = Local();

        ServicioBarraAvisoTienda.Asignar(local, "Envío gratis\r\nAbrimos el domingo", null);

        Assert.Equal("Envío gratis Abrimos el domingo", local.MensajeBarraTienda);
    }

    [Fact]
    public void Asignar_acepta_mensaje_de_120()
    {
        var local = Local();
        var texto = new string('a', ServicioBarraAvisoTienda.LargoMaximo);

        ServicioBarraAvisoTienda.Asignar(local, texto, null);

        Assert.Equal(texto, local.MensajeBarraTienda);
    }

    [Fact]
    public void Asignar_rechaza_mensaje_de_mas_de_120()
    {
        var local = Local();
        var largo = new string('a', ServicioBarraAvisoTienda.LargoMaximo + 1);

        Assert.Throws<ErrorNegocio>(() => ServicioBarraAvisoTienda.Asignar(local, largo, null));
        Assert.Equal("Envío gratis", local.MensajeBarraTienda);
    }

    [Fact]
    public void Asignar_rechaza_color_invalido_y_no_cambia_nada()
    {
        var local = Local();

        Assert.Throws<ErrorNegocio>(() => ServicioBarraAvisoTienda.Asignar(local, "Otro mensaje", "rojo"));
        Assert.Equal("Envío gratis", local.MensajeBarraTienda);
        Assert.Equal("#2a6b52", local.ColorBarraTienda);
    }

    [Fact]
    public void Asignar_guarda_el_color_en_minusculas()
    {
        var local = Local();

        ServicioBarraAvisoTienda.Asignar(local, "Promo", " #FFCC00 ");

        Assert.Equal("#ffcc00", local.ColorBarraTienda);
    }

    [Fact]
    public void Asignar_vacia_el_color_si_viene_vacio()
    {
        var local = Local();

        ServicioBarraAvisoTienda.Asignar(local, "Promo", "");

        Assert.Null(local.ColorBarraTienda);
    }

    [Fact]
    public void TextoClaro_es_blanco_sobre_fondo_oscuro()
    {
        var local = Local();
        ServicioBarraAvisoTienda.Asignar(local, "Promo", "#1b3a2f");

        Assert.True(ServicioBarraAvisoTienda.TextoClaro(local));
    }

    [Fact]
    public void TextoClaro_es_oscuro_sobre_fondo_claro()
    {
        var local = Local();
        ServicioBarraAvisoTienda.Asignar(local, "Promo", "#ffcc00");

        Assert.False(ServicioBarraAvisoTienda.TextoClaro(local));
    }

    [Fact]
    public void TextoClaro_sin_color_es_blanco()
    {
        var local = Local();
        ServicioBarraAvisoTienda.Asignar(local, "Promo", null);

        Assert.True(ServicioBarraAvisoTienda.TextoClaro(local));
    }
}
