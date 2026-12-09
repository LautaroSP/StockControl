using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioTiempoPreparacionTests
{
    private static Local Local() => new()
    {
        IdLocal = 1,
        Nombre = "Almagro",
        MinutosPreparacion = 45
    };

    [Fact]
    public void Asignar_deja_en_cero()
    {
        var local = Local();

        ServicioTiempoPreparacion.Asignar(local, 0);

        Assert.Equal(0, local.MinutosPreparacion);
    }

    [Fact]
    public void Asignar_rechaza_negativo_y_fuera_de_rango()
    {
        var local = Local();

        Assert.Throws<ErrorNegocio>(() => ServicioTiempoPreparacion.Asignar(local, -1));
        Assert.Throws<ErrorNegocio>(() => ServicioTiempoPreparacion.Asignar(local, 1000));
        Assert.Equal(45, local.MinutosPreparacion);
    }

    [Fact]
    public void TextoAviso_con_cero_no_arma_mensaje()
    {
        Assert.Null(ServicioTiempoPreparacion.TextoAviso("Almagro", "Ana", 12, 0, ServicioEnvioTienda.Retiro));
        Assert.Null(ServicioTiempoPreparacion.TextoAviso("Almagro", "Ana", 12, -5, ServicioEnvioTienda.Envio));
    }

    [Fact]
    public void TextoAviso_retiro_dice_listo_para_retirar()
    {
        var texto = ServicioTiempoPreparacion.TextoAviso("Almagro", "Ana", 12, 30, ServicioEnvioTienda.Retiro);

        Assert.Equal(
            "Hola Ana, tu pedido N° 12 de Almagro va a estar listo para retirar en aprox. 30 minutos.",
            texto);
    }

    [Fact]
    public void TextoAviso_envio_dice_listo_para_enviar()
    {
        var texto = ServicioTiempoPreparacion.TextoAviso("Almagro", "Ana", 12, 45, ServicioEnvioTienda.Envio);

        Assert.Equal(
            "Hola Ana, tu pedido N° 12 de Almagro va a estar listo para enviar en aprox. 45 minutos.",
            texto);
    }

    [Fact]
    public void TextoAviso_incluye_aproximado_y_minutos()
    {
        var texto = ServicioTiempoPreparacion.TextoAviso("Almagro", "Luis", 3, 15, ServicioEnvioTienda.Retiro);

        Assert.Contains("aprox.", texto!);
        Assert.Contains("15 minutos", texto);
    }
}
