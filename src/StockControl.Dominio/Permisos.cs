namespace StockControl.Dominio;

public static class Permisos
{
    public static bool PuedeCrearProducto(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeEditarProducto(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeModificarPrecioEmpleado(string rol, bool habilitado) =>
        rol == Roles.Empleado && habilitado;

    public static bool PuedeCobrarAlCosto(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeAnularVenta(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeVerCostoEnInforme(string rol) =>
        EsDuenoOperativo(rol);

    public static decimal? CostoVisible(string rol, decimal costo) =>
        PuedeVerCostoEnInforme(rol) ? costo : null;

    public static bool PuedeVerEstadisticas(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeImprimirCarteles(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeAdministrarGrupos(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeAdministrarCategorias(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeConfigurarCajas(string rol) =>
        rol is Roles.Dueno or Roles.Socio;

    public static bool PuedeConfigurarLocal(string rol) =>
        rol is Roles.Dueno or Roles.Socio;

    public static bool PuedeAdministrarProveedores(string rol) =>
        rol is Roles.Dueno or Roles.Socio;

    public static bool PuedeAdministrarMetodosPago(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeAdministrarOfertas(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeFiar(string rol, bool empleadoHabilitado) =>
        EsDuenoOperativo(rol) || (rol == Roles.Empleado && empleadoHabilitado);

    public const string ClaveEmpleadoVeVentasCaja = "EmpleadoVeVentasCaja";

    /// <summary>Con el permiso, el empleado ve en Informes las ventas de su caja (de todos los usuarios del puesto), no solo las suyas.</summary>
    public static bool PuedeVerVentasDeLaCaja(string rol, bool empleadoHabilitado) =>
        EsDuenoOperativo(rol) || (rol == Roles.Empleado && empleadoHabilitado);

    public const string ClaveEmpleadoPuedeSumarStock = "EmpleadoPuedeSumarStock";

    public static bool PuedeSumarStock(string rol, bool empleadoHabilitado) =>
        EsDuenoOperativo(rol) || (rol == Roles.Empleado && empleadoHabilitado);

    public static bool PuedeAnularCuenta(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeGestionarPedidosTienda(string rol, bool empleadoHabilitado) =>
        EsDuenoOperativo(rol) || (rol == Roles.Empleado && empleadoHabilitado);

    public static bool PuedeFacturar(string rol) =>
        rol is Roles.Dueno or Roles.Socio;

    public static bool PuedeRevisarVentas(string rol) =>
        rol is Roles.Dueno or Roles.Socio;

    public static bool PuedeAnularVentaFacturada(string rol) =>
        PuedeFacturar(rol);

    public static bool EsDuenoOperativo(string rol) =>
        rol is Roles.Dueno or Roles.Socio or Roles.Admin;

    public static bool PuedeAdministrarUsuarios(string rol) =>
        EsDuenoOperativo(rol);

    public static bool PuedeAdministrarPlataforma(string rol) =>
        ServicioAdmin.PuedeEntrar(rol);

    public static bool PuedeAsignarSocio(string rol) =>
        rol is Roles.Dueno or Roles.Admin;

    public static bool EsRolGestionable(string rol) =>
        rol is Roles.Empleado or Roles.Socio;
}
