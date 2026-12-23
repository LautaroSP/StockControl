using StockControl.Dominio;

namespace StockControl.Tests;

public class LecturaEscritorioTests
{
    [Fact]
    public void AsignarLocal_pone_IdLocal_en_productos()
    {
        var lectura = new LecturaEscritorio();
        lectura.Productos.Add(new Producto { Codigo = "A", Nombre = "A" });
        lectura.AsignarLocal(7);
        Assert.All(lectura.Productos, p => Assert.Equal(7, p.IdLocal));
    }

    [Fact]
    public void Fechas_van_a_utc_para_postgres()
    {
        var lectura = new LecturaEscritorio();
        lectura.Ventas.Add(new InformeVenta
        {
            Fecha = new DateTimeOffset(2024, 6, 1, 18, 0, 0, TimeSpan.FromHours(-3))
        });
        lectura.Productos.Add(new Producto
        {
            FechaModificacion = new DateTimeOffset(2024, 6, 1, 18, 0, 0, TimeSpan.FromHours(-3))
        });
        lectura.PasarFechasAUtc();
        Assert.Equal(TimeSpan.Zero, lectura.Ventas[0].Fecha.Offset);
        Assert.Equal(TimeSpan.Zero, lectura.Productos[0].FechaModificacion!.Value.Offset);
    }

    [Fact]
    public void QuitarIds_deja_cada_detalle_colgado_de_su_venta()
    {
        var lectura = new LecturaEscritorio();
        lectura.Ventas.Add(new InformeVenta { IdInformeVenta = 50 });
        lectura.Ventas.Add(new InformeVenta { IdInformeVenta = 51 });
        lectura.Detalles.Add(new InformeVentaDetalle { IdInformeVentaDetalle = 1, IdInformeVenta = 51, Codigo = "B" });
        lectura.QuitarIds();
        Assert.Empty(lectura.Ventas[0].Detalles);
        Assert.Equal("B", Assert.Single(lectura.Ventas[1].Detalles).Codigo);
        Assert.All(lectura.Ventas, v => Assert.Equal(0, v.IdInformeVenta));
        Assert.Equal(0, lectura.Detalles[0].IdInformeVentaDetalle);
    }

    [Fact]
    public void ReasignarGrupos_apunta_al_id_nuevo_y_sin_grupo_queda_en_cero()
    {
        var lectura = new LecturaEscritorio();
        lectura.Productos.Add(new Producto { Codigo = "A", IdGrupoProducto = 4 });
        lectura.Productos.Add(new Producto { Codigo = "B", IdGrupoProducto = 0 });
        lectura.ReasignarGrupos(new Dictionary<int, int> { [4] = 900 });
        Assert.Equal(900, lectura.Productos[0].IdGrupoProducto);
        Assert.Equal(0, lectura.Productos[1].IdGrupoProducto);
    }

    [Fact]
    public void FusionarProductos_pisa_el_del_local_con_mismo_codigo()
    {
        var lectura = new LecturaEscritorio();
        lectura.Productos.Add(new Producto { Codigo = "779", Nombre = "Coca 2lt", Precio = 2900, Cantidad = 452 });
        lectura.Productos.Add(new Producto { Codigo = "NUEVO", Nombre = "Yerba" });
        var existente = new Producto { Id = 186, Codigo = "779", Nombre = "CocaCola", Precio = 4000, Publicado = true };
        var nuevos = lectura.FusionarProductos([existente]);
        Assert.Equal("NUEVO", Assert.Single(nuevos).Codigo);
        Assert.Equal(186, existente.Id);
        Assert.Equal("Coca 2lt", existente.Nombre);
        Assert.Equal(2900, existente.Precio);
        Assert.Equal(452, existente.Cantidad);
        Assert.True(existente.Publicado);
    }

    [Fact]
    public void MetodosNuevos_saltea_los_que_el_local_ya_tiene()
    {
        var lectura = new LecturaEscritorio();
        lectura.Metodos.Add(new MetodoPago { Descripcion = "Efectivo" });
        lectura.Metodos.Add(new MetodoPago { Descripcion = "Tarjeta" });
        var nuevos = lectura.MetodosNuevos([new MetodoPago { Descripcion = "efectivo " }]);
        Assert.Equal("Tarjeta", Assert.Single(nuevos).Descripcion);
    }

    [Fact]
    public void FusionarConfiguracion_pisa_valor_y_pasa_coma_a_punto()
    {
        var lectura = new LecturaEscritorio();
        lectura.Configuraciones.Add(new Configuracion { Clave = "FactorGanancia", Valor = "1,4" });
        lectura.Configuraciones.Add(new Configuracion { Clave = "NombreLocal", Valor = "Don Sabio" });
        var existente = new Configuracion { Clave = "FactorGanancia", Valor = "1" };
        var nuevas = lectura.FusionarConfiguracion([existente]);
        Assert.Equal("1.4", existente.Valor);
        Assert.Equal("NombreLocal", Assert.Single(nuevas).Clave);
    }

    [Fact]
    public void Codigo_duplicado_falla()
    {
        var lectura = new LecturaEscritorio();
        lectura.Productos.Add(new Producto { Codigo = "A" });
        lectura.Productos.Add(new Producto { Codigo = "A" });
        Assert.Throws<ErrorNegocio>(lectura.ValidarCodigosUnicos);
    }
}
