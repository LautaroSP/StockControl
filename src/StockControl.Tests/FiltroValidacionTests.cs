using StockControl.Api;
using StockControl.Api.Contratos;

namespace StockControl.Tests;

public class FiltroValidacionTests
{
    [Fact]
    public void Pedido_sin_nombre_dice_falta_el_nombre()
    {
        var errores = FiltroValidacion.ErroresDe(new ProductoPedido { Codigo = "779", Nombre = "" });
        Assert.Contains(errores, e => e.Campo == "nombre" && e.Mensaje == "Falta el nombre.");
    }

    [Fact]
    public void Pedido_sin_codigo_dice_falta_el_codigo()
    {
        var errores = FiltroValidacion.ErroresDe(new ProductoPedido { Codigo = "", Nombre = "Agua" });
        Assert.Contains(errores, e => e.Campo == "codigo" && e.Mensaje == "Falta el código.");
    }

    [Fact]
    public void Pedido_sin_codigo_y_sin_nombre_devuelve_los_dos()
    {
        var errores = FiltroValidacion.ErroresDe(new ProductoPedido { Codigo = "", Nombre = "" });
        Assert.Contains(errores, e => e.Campo == "codigo" && e.Mensaje == "Falta el código.");
        Assert.Contains(errores, e => e.Campo == "nombre" && e.Mensaje == "Falta el nombre.");
    }

    [Fact]
    public void Pedido_precio_por_kilo_fuera_de_rango_nombra_el_campo()
    {
        var errores = FiltroValidacion.ErroresDe(new ProductoPedido { Codigo = "779", Nombre = "Agua", PrecioPorKilo = -1 });
        Assert.Contains(errores, e => e.Campo == "precioPorKilo" && e.Mensaje == "El precio por kilo no es válido.");
    }

    [Fact]
    public void Talle_sin_nombre_dice_falta_el_talle()
    {
        var errores = FiltroValidacion.ErroresDe(new ProductoPedido
        {
            Codigo = "REMERA",
            Nombre = "Remera",
            EsIndumentaria = true,
            Talles = [new TalleProductoPedido { Talle = "" }]
        });
        Assert.Contains(errores, e => e.Campo == "talle" && e.Mensaje == "Falta el talle.");
    }

    [Fact]
    public void Mensaje_custom_se_respeta()
    {
        var armado = FiltroValidacion.Armar(new System.ComponentModel.DataAnnotations.ValidationResult("El código ya está en uso.", ["Codigo"]));
        Assert.Equal("codigo", armado.Campo);
        Assert.Equal("El código ya está en uso.", armado.Mensaje);
    }

    [Fact]
    public void Mensaje_ingles_de_fabrica_no_se_muestra()
    {
        var armado = FiltroValidacion.Armar(new System.ComponentModel.DataAnnotations.ValidationResult("The Nombre field is required.", ["Nombre"]));
        Assert.Equal("Falta el nombre.", armado.Mensaje);
        Assert.DoesNotContain("The ", armado.Mensaje);
    }

    [Fact]
    public void Pedido_valido_no_devuelve_error()
    {
        var errores = FiltroValidacion.ErroresDe(new ProductoPedido { Codigo = "779", Nombre = "Agua" });
        Assert.Empty(errores);
    }

    [Fact]
    public void Login_sin_usuario_dice_falta_el_usuario()
    {
        var errores = FiltroValidacion.ErroresDe(new LoginPedido { Usuario = "", Clave = "secreto12" });
        Assert.Contains(errores, e => e.Campo == "usuario" && e.Mensaje == "Falta el usuario.");
    }
}
