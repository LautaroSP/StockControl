using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioClavesProductoTests
{
    private static Producto Producto(bool publicado = true) => new()
    {
        Id = 1,
        IdLocal = 1,
        Codigo = "VASO-1",
        Nombre = "Vaso térmico",
        Publicado = publicado,
        ClavesTienda = "Frío 24 h"
    };

    [Fact]
    public void Asignar_guarda_hasta_tres_claves()
    {
        var producto = Producto();

        ServicioClavesProducto.Asignar(producto, ["Frío 24 h y caliente 12 h", "Tapa hermética", "Entra en el portavasos"]);

        Assert.Equal(["Frío 24 h y caliente 12 h", "Tapa hermética", "Entra en el portavasos"], ServicioClavesProducto.Leer(producto));
    }

    [Fact]
    public void Asignar_descarta_vacias_y_recorta_espacios()
    {
        var producto = Producto();

        ServicioClavesProducto.Asignar(producto, ["  No gotea  ", "", null, "   "]);

        Assert.Equal(["No gotea"], ServicioClavesProducto.Leer(producto));
    }

    [Fact]
    public void Asignar_pasa_saltos_de_linea_a_espacio()
    {
        var producto = Producto();

        ServicioClavesProducto.Asignar(producto, ["Tapa\r\nhermética"]);

        Assert.Equal(["Tapa hermética"], ServicioClavesProducto.Leer(producto));
    }

    [Fact]
    public void Asignar_rechaza_mas_de_tres()
    {
        var producto = Producto();

        Assert.Throws<ErrorNegocio>(() => ServicioClavesProducto.Asignar(producto, ["a", "b", "c", "d"]));
        Assert.Equal("Frío 24 h", producto.ClavesTienda);
    }

    [Fact]
    public void Asignar_rechaza_clave_de_mas_de_60_y_no_cambia_nada()
    {
        var producto = Producto();
        var larga = new string('a', ServicioClavesProducto.LargoMaximo + 1);

        Assert.Throws<ErrorNegocio>(() => ServicioClavesProducto.Asignar(producto, ["Corta", larga]));
        Assert.Equal("Frío 24 h", producto.ClavesTienda);
    }

    [Fact]
    public void Asignar_acepta_clave_de_60()
    {
        var producto = Producto();
        var justa = new string('a', ServicioClavesProducto.LargoMaximo);

        ServicioClavesProducto.Asignar(producto, [justa, justa, justa]);

        Assert.Equal(3, ServicioClavesProducto.Leer(producto).Count);
        Assert.True(producto.ClavesTienda.Length <= ServicioClavesProducto.LargoColumna);
    }

    [Fact]
    public void Asignar_rechaza_producto_no_publicado()
    {
        var producto = Producto(publicado: false);

        Assert.Throws<ErrorNegocio>(() => ServicioClavesProducto.Asignar(producto, ["No gotea"]));
        Assert.Equal("Frío 24 h", producto.ClavesTienda);
    }

    [Fact]
    public void Asignar_vacio_deja_sin_claves()
    {
        var producto = Producto();

        ServicioClavesProducto.Asignar(producto, []);

        Assert.Equal("", producto.ClavesTienda);
        Assert.Empty(ServicioClavesProducto.Leer(producto));
    }

    [Fact]
    public void Leer_devuelve_las_claves_en_orden()
    {
        var producto = Producto();
        producto.ClavesTienda = "Primera\nSegunda\nTercera";

        Assert.Equal(["Primera", "Segunda", "Tercera"], ServicioClavesProducto.Leer(producto));
    }
}
