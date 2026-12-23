using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioPacksTiendaTests
{
    private static readonly Dictionary<int, decimal> SinReservas = new();

    private static Producto Producto(decimal precio = 26265m, decimal cantidad = 10m) => new()
    {
        Id = 1,
        IdLocal = 1,
        Codigo = "VASO-1",
        Nombre = "Vaso térmico",
        Precio = precio,
        Cantidad = cantidad,
        Publicado = true
    };

    [Fact]
    public void Armar_sin_oferta_devuelve_vacio()
    {
        var packs = ServicioPacksTienda.Armar(Producto(), null, SinReservas, stockRigido: false);

        Assert.Empty(packs);
    }

    [Fact]
    public void Armar_descuento_porcentaje_no_arma_packs()
    {
        var oferta = new Oferta { IdProducto = 1, Tipo = TipoOferta.Descuento, Porcentaje = 15, EnTienda = true };

        var packs = ServicioPacksTienda.Armar(Producto(), oferta, SinReservas, stockRigido: false);

        Assert.Empty(packs);
    }

    [Fact]
    public void Armar_oferta_a_un_precio_no_arma_packs()
    {
        var oferta = new Oferta { IdProducto = 1, Tipo = TipoOferta.Precio, PrecioUnidad = 20000m, EnTienda = true };

        var packs = ServicioPacksTienda.Armar(Producto(), oferta, SinReservas, stockRigido: false);

        Assert.Empty(packs);
    }

    [Fact]
    public void Armar_lleva_paga_devuelve_uno_y_pack_con_importe_y_ahorro()
    {
        var oferta = new Oferta { IdProducto = 1, Tipo = TipoOferta.LlevaPaga, Lleva = 3, Paga = 2, EnTienda = true };

        var packs = ServicioPacksTienda.Armar(Producto(26265m), oferta, SinReservas, stockRigido: true);

        Assert.Equal(2, packs.Count);
        Assert.Equal(1, packs[0].Cantidad);
        Assert.Equal("1 unidad", packs[0].Etiqueta);
        Assert.Equal(26265m, packs[0].Importe);
        Assert.Equal(0m, packs[0].Ahorro);
        Assert.True(packs[0].HayStock);

        Assert.Equal(3, packs[1].Cantidad);
        Assert.Equal("Llevás 3, pagás 2", packs[1].Etiqueta);
        Assert.Equal(52530m, packs[1].Importe);
        Assert.Equal(26265m, packs[1].Ahorro);
        Assert.True(packs[1].HayStock);
    }

    [Fact]
    public void Armar_precio_desde_devuelve_uno_y_pack_con_importe_y_ahorro()
    {
        var oferta = new Oferta { IdProducto = 1, Tipo = TipoOferta.PrecioDesde, Lleva = 3, PrecioUnidad = 20000m, EnTienda = true };

        var packs = ServicioPacksTienda.Armar(Producto(25000m), oferta, SinReservas, stockRigido: false);

        Assert.Equal(2, packs.Count);
        Assert.Equal(25000m, packs[0].Importe);
        Assert.Equal(0m, packs[0].Ahorro);
        Assert.Equal(3, packs[1].Cantidad);
        Assert.Equal("Llevás 3 o más", packs[1].Etiqueta);
        Assert.Equal(60000m, packs[1].Importe);
        Assert.Equal(15000m, packs[1].Ahorro);
    }

    [Fact]
    public void Armar_precio_exacto_devuelve_uno_y_pack_con_importe_y_ahorro()
    {
        var oferta = new Oferta { IdProducto = 1, Tipo = TipoOferta.PrecioExacto, Lleva = 2, PrecioUnidad = 22425m, EnTienda = true };

        var packs = ServicioPacksTienda.Armar(Producto(26265m), oferta, SinReservas, stockRigido: false);

        Assert.Equal(2, packs.Count);
        Assert.Equal(2, packs[1].Cantidad);
        Assert.Equal("Pack de 2", packs[1].Etiqueta);
        Assert.Equal(44850m, packs[1].Importe);
        Assert.Equal(7680m, packs[1].Ahorro);
    }

    [Fact]
    public void Armar_stock_rigido_deshabilita_pack_si_no_alcanza()
    {
        var oferta = new Oferta { IdProducto = 1, Tipo = TipoOferta.LlevaPaga, Lleva = 3, Paga = 2, EnTienda = true };
        var reservado = new Dictionary<int, decimal> { [1] = 1m };

        var packs = ServicioPacksTienda.Armar(Producto(cantidad: 3m), oferta, reservado, stockRigido: true);

        Assert.True(packs[0].HayStock);
        Assert.False(packs[1].HayStock);
    }

    [Fact]
    public void Armar_sin_stock_rigido_habilita_pack_si_hay_stock()
    {
        var oferta = new Oferta { IdProducto = 1, Tipo = TipoOferta.LlevaPaga, Lleva = 3, Paga = 2, EnTienda = true };

        var packs = ServicioPacksTienda.Armar(Producto(cantidad: 1m), oferta, SinReservas, stockRigido: false);

        Assert.True(packs[0].HayStock);
        Assert.True(packs[1].HayStock);
    }

    [Fact]
    public void Armar_indumentaria_filtra_talles_con_stock_en_stock_rigido()
    {
        var producto = Producto();
        producto.EsIndumentaria = true;
        var talles = new List<TalleProducto>
        {
            new() { Id = 10, IdProducto = 1, Talle = "S", Cantidad = 1m, Orden = 1 },
            new() { Id = 11, IdProducto = 1, Talle = "M", Cantidad = 4m, Orden = 2 }
        };
        var oferta = new Oferta { IdProducto = 1, Tipo = TipoOferta.LlevaPaga, Lleva = 3, Paga = 2, EnTienda = true };

        var packs = ServicioPacksTienda.Armar(producto, oferta, SinReservas, stockRigido: true, talles);

        Assert.Equal([10, 11], packs[0].TallesConStock);
        Assert.Equal([11], packs[1].TallesConStock);
    }

    [Fact]
    public void Armar_descarta_oferta_que_supera_maximo_del_carrito()
    {
        var oferta = new Oferta { IdProducto = 1, Tipo = TipoOferta.PrecioDesde, Lleva = 100, PrecioUnidad = 1000m, EnTienda = true };

        var packs = ServicioPacksTienda.Armar(Producto(2000m), oferta, SinReservas, stockRigido: false);

        Assert.Empty(packs);
    }
}
