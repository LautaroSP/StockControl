using StockControl.Dominio;

namespace StockControl.Tests;

public class TextoGestionTests
{
    [Fact]
    public void Validar_recorta_espacios()
    {
        Assert.Equal("Gestión de $ 700 por pedido.", ServicioTextoGestion.Validar("  Gestión de $ 700 por pedido.  "));
    }

    [Fact]
    public void Validar_rechaza_texto_vacio()
    {
        Assert.Throws<ErrorNegocio>(() => ServicioTextoGestion.Validar("   "));
    }

    [Fact]
    public void Validar_rechaza_texto_largo()
    {
        Assert.Throws<ErrorNegocio>(() => ServicioTextoGestion.Validar(new string('a', ServicioTextoGestion.LargoMaximo + 1)));
    }

    [Fact]
    public void Mostrar_sin_texto_guardado_usa_el_de_por_defecto_sin_importe()
    {
        var texto = ServicioTextoGestion.Mostrar(null);
        Assert.Equal(ServicioTextoGestion.PorDefecto, texto);
        Assert.DoesNotContain("$", texto);
    }
}
