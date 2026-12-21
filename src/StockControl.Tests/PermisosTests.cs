using StockControl.Dominio;

namespace StockControl.Tests;

public class PermisosTests
{
    [Fact]
    public void Empleado_no_crea_producto()
    {
        Assert.False(Permisos.PuedeCrearProducto(Roles.Empleado));
        Assert.True(Permisos.PuedeCrearProducto(Roles.Dueno));
    }

    [Fact]
    public void El_empleado_no_ve_el_costo_y_el_dueno_si()
    {
        Assert.Null(Permisos.CostoVisible(Roles.Empleado, 12.5m));
        Assert.Equal(12.5m, Permisos.CostoVisible(Roles.Dueno, 12.5m));
        Assert.Equal(12.5m, Permisos.CostoVisible(Roles.Socio, 12.5m));
    }

    [Fact]
    public void Empleado_no_cobra_al_costo()
    {
        Assert.False(Permisos.PuedeCobrarAlCosto(Roles.Empleado));
        Assert.True(Permisos.PuedeCobrarAlCosto(Roles.Dueno));
    }

    [Fact]
    public void Empleado_no_anula_venta()
    {
        Assert.False(Permisos.PuedeAnularVenta(Roles.Empleado));
        Assert.True(Permisos.PuedeAnularVenta(Roles.Dueno));
        Assert.False(Permisos.PuedeVerCostoEnInforme(Roles.Empleado));
        Assert.True(Permisos.PuedeVerCostoEnInforme(Roles.Dueno));
    }

    [Fact]
    public void Empleado_no_administra_grupos()
    {
        Assert.False(Permisos.PuedeAdministrarGrupos(Roles.Empleado));
        Assert.True(Permisos.PuedeAdministrarGrupos(Roles.Dueno));
    }

    [Fact]
    public void Empleado_no_administra_categorias()
    {
        Assert.False(Permisos.PuedeAdministrarCategorias(Roles.Empleado));
        Assert.True(Permisos.PuedeAdministrarCategorias(Roles.Dueno));
        Assert.True(Permisos.PuedeAdministrarCategorias(Roles.Socio));
    }

    [Fact]
    public void Empleado_no_administra_medios_de_pago()
    {
        Assert.False(Permisos.PuedeAdministrarMetodosPago(Roles.Empleado));
        Assert.True(Permisos.PuedeAdministrarMetodosPago(Roles.Dueno));
    }

    [Fact]
    public void Socio_tiene_permisos_operativos_pero_no_asigna_socios()
    {
        Assert.True(Permisos.EsDuenoOperativo(Roles.Socio));
        Assert.True(Permisos.PuedeAdministrarUsuarios(Roles.Socio));
        Assert.False(Permisos.PuedeAsignarSocio(Roles.Socio));
        Assert.True(Permisos.PuedeAsignarSocio(Roles.Dueno));
    }

    [Fact]
    public void Admin_no_modifica_configuracion_del_local()
    {
        Assert.False(Permisos.PuedeConfigurarLocal(Roles.Admin));
        Assert.True(Permisos.PuedeConfigurarLocal(Roles.Dueno));
        Assert.True(Permisos.PuedeConfigurarLocal(Roles.Socio));
    }

    [Fact]
    public void Empleado_modifica_precio_solo_si_el_local_lo_habilita()
    {
        Assert.False(Permisos.PuedeModificarPrecioEmpleado(Roles.Empleado, false));
        Assert.True(Permisos.PuedeModificarPrecioEmpleado(Roles.Empleado, true));
        Assert.False(Permisos.PuedeModificarPrecioEmpleado(Roles.Socio, true));
    }

    [Fact]
    public void Empleado_no_ve_estadisticas()
    {
        Assert.False(Permisos.PuedeVerEstadisticas(Roles.Empleado));
        Assert.True(Permisos.PuedeVerEstadisticas(Roles.Dueno));
        Assert.True(Permisos.PuedeVerEstadisticas(Roles.Socio));
        Assert.True(Permisos.PuedeVerEstadisticas(Roles.Admin));
    }

    [Fact]
    public void Empleado_no_imprime_carteles()
    {
        Assert.False(Permisos.PuedeImprimirCarteles(Roles.Empleado));
        Assert.True(Permisos.PuedeImprimirCarteles(Roles.Dueno));
        Assert.True(Permisos.PuedeImprimirCarteles(Roles.Socio));
    }

    [Fact]
    public void Solo_dueno_y_socio_administran_proveedores()
    {
        Assert.True(Permisos.PuedeAdministrarProveedores(Roles.Dueno));
        Assert.True(Permisos.PuedeAdministrarProveedores(Roles.Socio));
        Assert.False(Permisos.PuedeAdministrarProveedores(Roles.Admin));
        Assert.False(Permisos.PuedeAdministrarProveedores(Roles.Empleado));
    }

    [Fact]
    public void Empleado_ve_ventas_de_la_caja_solo_si_el_local_lo_habilita()
    {
        Assert.False(Permisos.PuedeVerVentasDeLaCaja(Roles.Empleado, false));
        Assert.True(Permisos.PuedeVerVentasDeLaCaja(Roles.Empleado, true));
        Assert.True(Permisos.PuedeVerVentasDeLaCaja(Roles.Dueno, false));
        Assert.True(Permisos.PuedeVerVentasDeLaCaja(Roles.Socio, false));
        Assert.False(Permisos.PuedeVerVentasDeLaCaja("", true));
    }

    [Fact]
    public void Empleado_suma_stock_solo_si_el_local_lo_habilita()
    {
        Assert.False(Permisos.PuedeSumarStock(Roles.Empleado, false));
        Assert.True(Permisos.PuedeSumarStock(Roles.Empleado, true));
        Assert.True(Permisos.PuedeSumarStock(Roles.Dueno, false));
        Assert.True(Permisos.PuedeSumarStock(Roles.Socio, false));
        Assert.False(Permisos.PuedeSumarStock("", true));
    }
}
