using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioTiendasCercaTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 11, 26, 15, 0, 0, TimeSpan.Zero);
    private const decimal Lat = -34.60m;
    private const decimal Lon = -58.40m;

    private static Local Abierta() => new()
    {
        IdLocal = 1,
        Nombre = "Almagro",
        Activo = true,
        AliasTienda = "almagro",
        EstadoTienda = ServicioTienda.Activa,
        EstadoAbono = ServicioAbono.AlDia,
        Vence = Ahora.AddDays(20),
        Latitud = Lat,
        Longitud = Lon,
        AparecerEnTiendas = true,
        Direccion = "Calle 1",
        Horario = "9 a 20",
        PedidoMinimo = 1500
    };

    private static Local A(decimal dLat) 
    {
        var local = Abierta();
        local.Latitud = Lat + dLat;
        return local;
    }

    [Fact]
    public void La_abierta_con_punto_y_casilla_aparece()
    {
        Assert.True(ServicioTiendasCerca.Visible(Abierta(), Ahora, gestionVencida: false));
    }

    [Fact]
    public void Pausada_vencida_gestion_sin_punto_o_sin_casilla_no_aparece()
    {
        var pausada = Abierta();
        pausada.EstadoTienda = ServicioTienda.Pausada;
        var vencida = Abierta();
        vencida.Vence = Ahora.AddDays(-1);
        var sinPunto = Abierta();
        sinPunto.Latitud = null;
        sinPunto.Longitud = null;
        var oculta = Abierta();
        oculta.AparecerEnTiendas = false;
        var inactiva = Abierta();
        inactiva.EstadoTienda = ServicioTienda.Inactiva;

        Assert.False(ServicioTiendasCerca.Visible(pausada, Ahora, false));
        Assert.False(ServicioTiendasCerca.Visible(vencida, Ahora, false));
        Assert.False(ServicioTiendasCerca.Visible(Abierta(), Ahora, gestionVencida: true));
        Assert.False(ServicioTiendasCerca.Visible(sinPunto, Ahora, false));
        Assert.False(ServicioTiendasCerca.Visible(oculta, Ahora, false));
        Assert.False(ServicioTiendasCerca.Visible(inactiva, Ahora, false));
    }

    [Fact]
    public void La_prueba_aparece()
    {
        var local = Abierta();
        local.EstadoAbono = ServicioAbono.Trial;

        Assert.True(ServicioTiendasCerca.Visible(local, Ahora, false));
    }

    [Fact]
    public void Lista_por_distancia_dentro_del_radio()
    {
        var cerca = A(0.02m);
        cerca.Nombre = "Cerca";
        cerca.AliasTienda = "cerca";
        var lejos = A(0.10m);
        lejos.Nombre = "Lejos";
        lejos.AliasTienda = "lejos";
        lejos.IdLocal = 2;

        var lista = ServicioTiendasCerca.Listar([(lejos, false), (cerca, false), (Abierta(), false)], Lat, Lon, 5, Ahora);

        Assert.Equal(2, lista.Items.Count);
        Assert.Equal("Almagro", lista.Items[0].Nombre);
        Assert.Equal("Cerca", lista.Items[1].Nombre);
        Assert.False(lista.HayMas);
    }

    [Fact]
    public void El_tope_deja_las_mas_cercanas()
    {
        var locales = Enumerable.Range(0, 31).Select(i =>
        {
            var local = A(i * 0.001m);
            local.IdLocal = i + 1;
            local.Nombre = $"T{i:00}";
            local.AliasTienda = $"t{i:00}";
            return (local, false);
        });

        var lista = ServicioTiendasCerca.Listar(locales, Lat, Lon, 5, Ahora);

        Assert.Equal(ServicioTiendasCerca.Tope, lista.Items.Count);
        Assert.True(lista.HayMas);
        Assert.Equal("T00", lista.Items[0].Nombre);
        Assert.Equal("T29", lista.Items[^1].Nombre);
    }

    [Fact]
    public void Envia_si_entra_en_el_radio_de_la_tienda()
    {
        var envia = Abierta();
        envia.HaceEnvios = true;
        envia.EnvioGratisSiempre = true;
        envia.RadioEnvioKm = 3;
        var lejos = A(0.05m);
        lejos.HaceEnvios = true;
        lejos.EnvioGratisSiempre = true;
        lejos.RadioEnvioKm = 3;
        lejos.AliasTienda = "lejos";
        var retiro = Abierta();
        retiro.AliasTienda = "retiro";
        retiro.IdLocal = 3;

        var lista = ServicioTiendasCerca.Listar([(envia, false), (lejos, false), (retiro, false)], Lat, Lon, 10, Ahora);

        Assert.True(lista.Items.Single(t => t.Alias == "almagro").Envia);
        Assert.False(lista.Items.Single(t => t.Alias == "lejos").Envia);
        Assert.False(lista.Items.Single(t => t.Alias == "retiro").Envia);
        Assert.Equal(1500, lista.Items[0].PedidoMinimo);
    }

    [Fact]
    public void Sin_radio_de_envio_no_hay_tope()
    {
        var local = A(0.08m);
        local.HaceEnvios = true;
        local.PrecioEnvioKm = 100;

        Assert.True(ServicioTiendasCerca.Envia(local, 20));
    }

    [Fact]
    public void El_radio_y_el_punto_se_rechazan_si_no_sirven()
    {
        Assert.Equal(5, ServicioTiendasCerca.ExigirRadio(5));
        Assert.Throws<ErrorNegocio>(() => ServicioTiendasCerca.ExigirRadio(7));
        Assert.Throws<ErrorNegocio>(() => ServicioTiendasCerca.ExigirPunto(91, 0));
    }

    [Fact]
    public void La_ficha_copia_el_logo()
    {
        var local = Abierta();
        local.LogoTienda = "logo-1.webp";

        var lista = ServicioTiendasCerca.Listar([(local, false)], Lat, Lon, 5, Ahora);

        Assert.Equal("logo-1.webp", lista.Items[0].Logo);
    }

    [Fact]
    public void La_direccion_pide_provincia_partido_calle_y_numero()
    {
        var direccion = ServicioTiendasCerca.ExigirDireccion(
            "Ciudad Autónoma de Buenos Aires", " Almagro ", "Mariquita Thompson", "345");

        Assert.Equal("Mariquita Thompson", direccion.Calle);
        Assert.Equal("345", direccion.Numero);
        Assert.Equal("Almagro", direccion.Localidad);
        Assert.Equal("Ciudad Autónoma de Buenos Aires", direccion.Provincia);
        Assert.Throws<ErrorNegocio>(() => ServicioTiendasCerca.ExigirDireccion("Narnia", "Centro", "Calle", "1"));
        Assert.Throws<ErrorNegocio>(() => ServicioTiendasCerca.ExigirDireccion("Buenos Aires", "", "Calle", "1"));
    }
}
