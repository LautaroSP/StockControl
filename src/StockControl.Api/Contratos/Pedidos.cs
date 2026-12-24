using System.ComponentModel.DataAnnotations;
using StockControl.Dominio;

namespace StockControl.Api.Contratos;

public class LoginPedido
{
    [Required, MaxLength(80)]
    public string Usuario { get; set; } = "";

    [Required, MaxLength(200)]
    public string Clave { get; set; } = "";
}

public class ProductoPedido
{
    [Required, MaxLength(80)]
    public string Codigo { get; set; } = "";

    [Required, MaxLength(200)]
    public string Nombre { get; set; } = "";

    public decimal Cantidad { get; set; }
    public decimal Costo { get; set; }
    public decimal Precio { get; set; }
    public bool ProductoSector { get; set; }

    [Range(0, 999999)]
    public decimal PrecioPorKilo { get; set; }

    public int? IdGrupoProducto { get; set; }

    /// <summary>null no la toca; 0 la saca (hereda la del grupo).</summary>
    [Range(0, int.MaxValue)]
    public int? IdCategoria { get; set; }

    /// <summary>null no la toca; vacío la borra.</summary>
    [MaxLength(500)]
    public string? Descripcion { get; set; }

    public bool EsIndumentaria { get; set; }

    [MaxLength(20)]
    public string TipoTalle { get; set; } = "";

    public List<TalleProductoPedido> Talles { get; set; } = new();

    public bool EnDolares { get; set; }

    [Range(0, 999999999)]
    public decimal? CostoUsd { get; set; }

    [Range(0, 999999999)]
    public decimal? PrecioUsd { get; set; }
}

public class ConfiguracionDolaresPedido
{
    public bool UsaPreciosDolares { get; set; }

    [Range(0, 999999999)]
    public decimal CotizacionDolar { get; set; }
}

public class TalleProductoPedido
{
    public int Id { get; set; }

    [Required, MaxLength(ServicioTalles.LargoMaximoTalle)]
    public string Talle { get; set; } = "";

    [Range(0, 999999)]
    public decimal Cantidad { get; set; }

    [MaxLength(ServicioTalles.LargoMaximoCodigo)]
    public string Codigo { get; set; } = "";

    public int Orden { get; set; }
}

public class GrupoPedido
{
    [Required, MaxLength(200)]
    public string NombreGrupo { get; set; } = "";

    public decimal Costo { get; set; }
    public decimal PrecioGrupo { get; set; }
    public decimal Ganancia { get; set; }
    public bool GananciaIndividual { get; set; }

    /// <summary>null no la toca; 0 la saca.</summary>
    [Range(0, int.MaxValue)]
    public int? IdCategoria { get; set; }
}

public class CategoriaPedido
{
    [Required, MaxLength(40)]
    public string Nombre { get; set; } = "";

    /// <summary>Null o 0 = raíz. Solo un nivel de hijos.</summary>
    public int? IdPadre { get; set; }
}

public class PlantillaCategoriaPedido
{
    [Required, MaxLength(40)]
    public string Clave { get; set; } = "";
}

public class MiembrosGrupoPedido
{
    public List<int> IdsProducto { get; set; } = new();
}

public class StockPedido
{
    public decimal Cantidad { get; set; }

    public int? IdTalleProducto { get; set; }
}

public class VentaPedido
{
    [Required, MinLength(1)]
    public List<ItemVentaPedido> Items { get; set; } = new();

    [MaxLength(80)]
    public string MetodoPago { get; set; } = "";

    public List<PagoPedido> Pagos { get; set; } = new();

    [Range(0, 100)]
    public int DescuentoPorcentaje { get; set; }

    public bool CobrarAlCosto { get; set; }

    public int? IdPedidoEspera { get; set; }

    public bool SinOfertas { get; set; }

    /// <summary>Guid generado en la caja. Reenviar la misma venta no la duplica.</summary>
    public Guid? IdVentaCliente { get; set; }

    /// <summary>Momento del cobro en la caja (venta sin conexión).</summary>
    public DateTimeOffset? FechaCobro { get; set; }

    /// <summary>Se cobró sin conexión: con stock rígido entra igual y se marca.</summary>
    public bool DesdeSinConexion { get; set; }

    /// <summary>Total que vio el cajero; si difiere del del servidor, queda anotado.</summary>
    [Range(0, 999999999)]
    public decimal? TotalVisto { get; set; }
}

public class PedidoEsperaPedido
{
    [Required, MinLength(1)]
    public List<ItemVentaPedido> Items { get; set; } = new();

    [MaxLength(80)]
    public string Nota { get; set; } = "";

    [Range(0, 100)]
    public int DescuentoPorcentaje { get; set; }

    public bool AlCosto { get; set; }
}

public class ClientePedido
{
    [Required, MaxLength(80)]
    public string Nombre { get; set; } = "";

    [MaxLength(30)]
    public string? Telefono { get; set; }
}

public class CuentaPedido
{
    [Required, MinLength(1)]
    public List<ItemVentaPedido> Items { get; set; } = new();

    [Range(0, 100)]
    public int DescuentoPorcentaje { get; set; }

    public bool CobrarAlCosto { get; set; }

    public bool SinOfertas { get; set; }

    public int? IdCliente { get; set; }

    public ClientePedido? ClienteNuevo { get; set; }
}

public class PagoCuentaPedido
{
    [Range(0.01, 999999999)]
    public decimal Importe { get; set; }

    public int IdMetodoPago { get; set; }
}

public class OfertaPedido
{
    [Range(1, int.MaxValue)]
    public int IdProducto { get; set; }

    [Required, MaxLength(20)]
    public string Tipo { get; set; } = "";

    public int Porcentaje { get; set; }

    public int Lleva { get; set; }

    public int Paga { get; set; }

    [Range(0, 999999999)]
    public decimal PrecioUnidad { get; set; }

    public DateOnly FechaDesde { get; set; }

    public DateOnly FechaHasta { get; set; }

    public bool SinFin { get; set; }

    public bool AnulaConDescuentoCaja { get; set; }

    public bool AnulaConAlCosto { get; set; } = true;

    public bool PermiteNoAplicarEnCaja { get; set; }

    public bool EnTienda { get; set; }

    /// <summary>Confirmó el aviso de precio bajo el costo. Sin esto, la API responde 409.</summary>
    public bool ConfirmaBajoCosto { get; set; }
}

public class ComboPedido
{
    [Required, MaxLength(60)]
    public string Nombre { get; set; } = "";

    [Range(0, 999999999)]
    public decimal PrecioTotal { get; set; }

    public DateOnly FechaDesde { get; set; }

    public DateOnly FechaHasta { get; set; }

    public bool SinFin { get; set; }

    [Required, MaxLength(20)]
    public List<ComboLineaPedido> Lineas { get; set; } = [];
}

public class ComboLineaPedido
{
    [Range(1, int.MaxValue)]
    public int IdProducto { get; set; }

    [Range(1, 100)]
    public int Cantidad { get; set; }
}

public class PrecioProductoPedido
{
    [Range(0, 999999999)]
    public decimal Precio { get; set; }
}

public class AumentoPedido
{
    public int? IdCategoria { get; set; }

    public int? IdProveedor { get; set; }

    public List<int> Ids { get; set; } = new();

    [MaxLength(20)]
    public string TipoPrecio { get; set; } = TipoAumento.Ninguno;

    public decimal ValorPrecio { get; set; }

    [MaxLength(20)]
    public string TipoCosto { get; set; } = TipoAumento.Ninguno;

    public decimal ValorCosto { get; set; }

    [Range(0, 100)]
    public int RedondeoPrecio { get; set; }
}

public class UsuarioPedido
{
    [Required, MaxLength(120)]
    public string Nombre { get; set; } = "";

    [Required, MaxLength(80)]
    public string NombreUsuario { get; set; } = "";

    [MaxLength(20)]
    public string Rol { get; set; } = Roles.Empleado;

    public List<int> IdsLocal { get; set; } = new();

    [MinLength(ServicioRegistro.LargoMinimoClave, ErrorMessage = "La clave debe tener al menos 8 caracteres."), MaxLength(200)]
    public string? Clave { get; set; }
}

public class ResetearClavePedido
{
    [Required, MinLength(ServicioRegistro.LargoMinimoClave, ErrorMessage = "La clave debe tener al menos 8 caracteres."), MaxLength(200)]
    public string Clave { get; set; } = "";
}

public class ContratarLocalPedido
{
    public string Nombre { get; set; } = "";
    public bool AceptaTerminos { get; set; }
    public int IdPlan { get; set; }
}

public class ElegirPlanPedido
{
    public int IdPlan { get; set; }
}

public class PlanPedido
{
    public string Nombre { get; set; } = "";
    public decimal PrecioMes { get; set; }
    public decimal PrecioDespues { get; set; }
    public int Meses { get; set; }
    public bool Activo { get; set; } = true;
    public string Clave { get; set; } = "";
}

public class AceptarTerminosPedido
{
    public bool Acepta { get; set; }
}

public class ArrepentimientoPedido
{
    [MaxLength(120)]
    public string Nombre { get; set; } = "";

    [MaxLength(200)]
    public string Correo { get; set; } = "";

    [MaxLength(200)]
    public string Local { get; set; } = "";

    [MaxLength(2000)]
    public string Mensaje { get; set; } = "";

    public int? IdLocal { get; set; }
    public int? NumeroPedido { get; set; }

    /// <summary>Campo oculto contra bots: una persona lo deja vacío.</summary>
    public string? Sitio { get; set; }
}

public class ResolverArrepentimientoPedido
{
    /// <summary>reintegrar o rechazar.</summary>
    public string Accion { get; set; } = "";
    [MaxLength(500)]
    public string Motivo { get; set; } = "";
    [MaxLength(500)]
    public string Nota { get; set; } = "";
    public bool AMano { get; set; }
    public string Clave { get; set; } = "";
}

public class CortePedido
{
    public DateTimeOffset Inicio { get; set; }
    public DateTimeOffset Fin { get; set; }
    [MaxLength(200)]
    public string Descripcion { get; set; } = "";
    public string Clave { get; set; } = "";
}

public class AltaLocalAdminPedido
{
    public string Nombre { get; set; } = "";
    public int IdDueno { get; set; }
    public string NombreDueno { get; set; } = "";
    public string Email { get; set; } = "";
    public string NombreUsuario { get; set; } = "";
    public string ClaveDueno { get; set; } = "";
    public int IdLocalOrigen { get; set; }
    public bool CopiarStock { get; set; }
}

public class PagoAdminPedido
{
    public string Clave { get; set; } = "";
    public string Canal { get; set; } = "";
}

public class VencimientoAdminPedido
{
    public string Vence { get; set; } = "";
    public string Clave { get; set; } = "";
}

public class TelefonoVentasPedido
{
    public string Telefono { get; set; } = "";
    public string Email { get; set; } = "";
    public string Clave { get; set; } = "";
}

public class MensajeContactoPedido
{
    [MaxLength(120)]
    public string Nombre { get; set; } = "";

    [MaxLength(200)]
    public string Correo { get; set; } = "";

    [MaxLength(2000)]
    public string Mensaje { get; set; } = "";

    [MaxLength(200)]
    public string? Sitio { get; set; }

    [MaxLength(400)]
    public string? Apertura { get; set; }

    [MaxLength(2048)]
    public string? Captcha { get; set; }
}

public class FormularioContactoPedido
{
    public bool Activo { get; set; }
    public string Clave { get; set; } = "";
}

public class ClaveAdminPedido
{
    public string Clave { get; set; } = "";
}

public class GestionAdminPedido
{
    public string Clave { get; set; } = "";
    public bool Exento { get; set; }

    /// <summary>Pesos enteros por pedido. Se guarda aunque el local esté exento.</summary>
    [Range(0, 100_000)]
    public decimal Importe { get; set; } = ServicioGestionTienda.ImportePorDefecto;
}

public class CambioClaveAdminPedido
{
    public string Clave { get; set; } = "";
    public string ClaveSecreta { get; set; } = "";
}

public class ConfiguracionLocalPedido
{
    [Required, MaxLength(200)]
    public string NombreLocal { get; set; } = "";

    [Range(0.0001, 999999)]
    public decimal FactorGanancia { get; set; }

    [Range(0.0001, 999999)]
    public decimal FactorGananciaSector { get; set; } = 1;

    [Range(0.0001, 999999)]
    public decimal FactorGananciaGenerico { get; set; } = 1;

    [Range(0, 999999)]
    public decimal Iva { get; set; }

    public bool StockRigido { get; set; }

    [Range(0, 999999)]
    public decimal UmbralStockBajo { get; set; }

    public bool EmpleadoPuedeModificarPrecios { get; set; }

    public bool EmpleadoPuedeFiar { get; set; }

    public bool EmpleadoVePedidosTienda { get; set; }

    public bool EmpleadoVeVentasCaja { get; set; }

    public bool EmpleadoPuedeSumarStock { get; set; }

    [Required, MaxLength(10)]
    public string FormatoTicket { get; set; } = "POS-80";

    public bool ImprimirTicketAlCobrar { get; set; }
    public bool PermitirCantidadesNegativas { get; set; }

    [Range(1, 50)]
    public int CantidadCajas { get; set; } = 1;

    public bool RecalcularPrecios { get; set; }
}

public class PagoPedido
{
    public int IdMetodoPago { get; set; }

    [Range(0.01, 999999999)]
    public decimal Importe { get; set; }
}

public class MetodoPagoPedido
{
    [Required, MaxLength(80)]
    public string Descripcion { get; set; } = "";

    [MaxLength(20)]
    public string Integracion { get; set; } = IntegracionPago.Manual;

    [Range(0, 99)]
    public int DescuentoPorcentaje { get; set; }

    [Range(0, 100)]
    public int RecargoPorcentaje { get; set; }
}

public class LectorMercadoPagoPedido
{
    [MaxLength(80)]
    public string IdLector { get; set; } = "";
}

public class ItemVentaPedido
{
    public int IdProducto { get; set; }

    [Required]
    public string Codigo { get; set; } = "";

    public string Nombre { get; set; } = "";

    [Range(0.001, 999999)]
    public decimal Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public bool PorKilo { get; set; }

    public int IdTalleProducto { get; set; }

    [MaxLength(ServicioTalles.LargoMaximoTalle)]
    public string Talle { get; set; } = "";
}

public class FondoCajaLineaPedido
{
    [Range(1, int.MaxValue)]
    public int IdMetodoPago { get; set; }

    [Range(0, 999999999)]
    public decimal Importe { get; set; }
}

public class AbrirCajaPedido
{
    public List<FondoCajaLineaPedido> Lineas { get; set; } = new();
}

public class FondoCajaPorPuestoPedido
{
    [Range(1, 50)]
    public int NroCaja { get; set; }

    public List<FondoCajaLineaPedido> Lineas { get; set; } = new();
}

public class CerrarCajaPedido
{
    public DateOnly? Fecha { get; set; }

    /// <summary>medio | usuario</summary>
    public string Desglose { get; set; } = "medio";

    public bool Todas { get; set; }

    public List<FondoCajaPorPuestoPedido>? Fondos { get; set; }
}

public class CantidadCajasPedido
{
    [Range(1, 50)]
    public int Cantidad { get; set; } = 1;
}

public class UnificarCajasPedido
{
    [Required, MinLength(2)]
    public List<int> IdsCierre { get; set; } = new();
}

public class CartelesPedido
{
    [Required, MinLength(1), MaxLength(300)]
    public List<int> IdsProducto { get; set; } = new();

    [Required, MaxLength(10)]
    public string Tamano { get; set; } = "grande";
}

public class PlantillaCartelPedido
{
    /// <summary>Base64 de la imagen (acepta el prefijo data:image/...;base64,).</summary>
    [Required, MaxLength(1_500_000)]
    public string Imagen { get; set; } = "";
}

public class ProveedorPedido
{
    [Required, MaxLength(200)]
    public string Nombre { get; set; } = "";

    [MaxLength(200)]
    public string TipoProductos { get; set; } = "";

    [MaxLength(30)]
    public string Telefono { get; set; } = "";
}

public class ArchivoExcelPedido
{
    /// <summary>Base64 del .xlsx (acepta el prefijo data:...;base64,).</summary>
    [Required, MaxLength(3_000_000)]
    public string Archivo { get; set; } = "";
}

public class FilaCatalogoPedido
{
    public int Fila { get; set; }

    [MaxLength(80)]
    public string Codigo { get; set; } = "";

    [MaxLength(200)]
    public string Nombre { get; set; } = "";

    public decimal? Costo { get; set; }
    public decimal? Cantidad { get; set; }
}

public class ConfirmarCatalogoPedido
{
    [Required, MaxLength(2000)]
    public List<FilaCatalogoPedido> Filas { get; set; } = new();
}

public class LineaOrdenCompraPedido
{
    public int IdProducto { get; set; }

    [Range(0.001, 999999)]
    public decimal Cantidad { get; set; }

    [MaxLength(30)]
    public string NombrePack { get; set; } = "";

    [Range(1, 10000)]
    public int UnidadesPack { get; set; } = 1;
}

public class PackProductoPedido
{
    [MaxLength(30)]
    public string NombrePack { get; set; } = "";

    [Range(1, 10000)]
    public int UnidadesPack { get; set; } = 1;
}

public class LineaRecibidaPedido
{
    public int IdLinea { get; set; }

    [Range(0, 999999)]
    public decimal Cantidad { get; set; }
}

public class RecibirOrdenPedido
{
    [MaxLength(500)]
    public List<LineaRecibidaPedido> Lineas { get; set; } = new();
}

public class OrdenCompraPedido
{
    [Required, MinLength(1), MaxLength(500)]
    public List<LineaOrdenCompraPedido> Lineas { get; set; } = new();
}

public class ConfirmarCorreoPedido
{
    [MaxLength(128)]
    public string Token { get; set; } = "";
}

public class RecuperarClavePedido
{
    /// <summary>Mail o nombre de usuario.</summary>
    [Required, MaxLength(200)]
    public string Identificador { get; set; } = "";
}

public class NuevaClavePedido
{
    [Required, MaxLength(128)]
    public string Token { get; set; } = "";

    [Required, MaxLength(200)]
    public string Clave { get; set; } = "";
}

public class RegistroCuentaPedido : RegistroPedido
{
    [Required, MaxLength(200)]
    public string Clave { get; set; } = "";

    /// <summary>Campo oculto contra bots: una persona lo deja vacío.</summary>
    public string? Sitio { get; set; }

    [MaxLength(2048)]
    public string? Captcha { get; set; }
}

public class DebitoPedido
{
    [Required, MaxLength(200)]
    public string MailPagador { get; set; } = "";
}

public class TiendaPedido
{
    [MaxLength(ServicioTienda.LargoMaximoAlias)]
    public string? Alias { get; set; }

    /// <summary>Vacío: los botones usan el verde de TiendaCaja.</summary>
    [MaxLength(ServicioPaletaTienda.Largo)]
    public string? ColorMarca { get; set; }

    /// <summary>Vacío: el fondo de la tienda es el crema de TiendaCaja.</summary>
    [MaxLength(ServicioPaletaTienda.Largo)]
    public string? ColorFondo { get; set; }

    /// <summary>Vacío: la ficha de producto queda clara.</summary>
    [MaxLength(ServicioPaletaTienda.Largo)]
    public string? ColorFicha { get; set; }

    public bool SoloPaletaTienda { get; set; } = true;

    [Required, MaxLength(20)]
    public string Estado { get; set; } = ServicioTienda.Inactiva;

    [MaxLength(ServicioTienda.LargoMaximoDato)]
    public string? Direccion { get; set; }

    [MaxLength(ServicioTienda.LargoMaximoDato)]
    public string? Horario { get; set; }

    [MaxLength(30)]
    public string? WhatsApp { get; set; }

    /// <summary>Opcional. Vacío no se muestra en la tienda.</summary>
    [MaxLength(ServicioTienda.LargoMaximoCorreo)]
    public string? Correo { get; set; }

    /// <summary>Opcional. Usuario o link de Instagram.</summary>
    [MaxLength(ServicioTienda.LargoMaximoInstagram)]
    public string? Instagram { get; set; }

    public bool HaceEnvios { get; set; }

    public bool EnvioGratisSiempre { get; set; }

    public decimal? PrecioEnvioKm { get; set; }

    public decimal? EnvioMinimo { get; set; }

    public decimal? RadioEnvioKm { get; set; }

    public decimal? EnvioGratisDesde { get; set; }

    [Range(-90, 90)]
    public decimal? Latitud { get; set; }

    [Range(-180, 180)]
    public decimal? Longitud { get; set; }

    public bool GestionACargoComprador { get; set; }

    /// <summary>Pesos enteros. 0 no exige mínimo.</summary>
    public decimal PedidoMinimo { get; set; }

    /// <summary>Minutos. 0: no se muestra ni se precarga.</summary>
    [Range(0, ServicioTiempoPreparacion.Maximo)]
    public int MinutosPreparacion { get; set; }

    /// <summary>Opcional. Vacío: el pie no muestra el link.</summary>
    [MaxLength(ServicioPoliticasDevolucion.LargoMaximo)]
    public string? PoliticasDevolucion { get; set; }

    /// <summary>Opcional. Vacío: no hay barra de aviso.</summary>
    [MaxLength(ServicioBarraAvisoTienda.LargoMaximo)]
    public string? MensajeBarra { get; set; }

    /// <summary>Vacío: la barra usa el color de los botones.</summary>
    [MaxLength(ServicioPaletaTienda.Largo)]
    public string? ColorBarra { get; set; }

    [MaxLength(ServicioDominioTienda.LargoMaximoDominio)]
    public string? DominioTienda { get; set; }

    [MaxLength(ServicioDominioTienda.LargoMaximoId)]
    public string? MetaPixelId { get; set; }

    [MaxLength(ServicioDominioTienda.LargoMaximoId)]
    public string? GoogleAnalyticsId { get; set; }

    /// <summary>chips o menu.</summary>
    [MaxLength(20)]
    public string? FiltroCategorias { get; set; }

    /// <summary>Obligatorio al pasar la tienda a activa si todavía no aceptó los términos vigentes.</summary>
    public bool AceptaTerminosTienda { get; set; }

    /// <summary>CUIT del local para la tienda pública. Sin él no se publica.</summary>
    [MaxLength(13)]
    public string? Cuit { get; set; }

    [MaxLength(30)]
    public string? Cbu { get; set; }

    [MaxLength(ServicioTransferenciaTienda.LargoMaximoAlias)]
    public string? AliasCbu { get; set; }

    [MaxLength(ServicioTransferenciaTienda.LargoMaximoTitular)]
    public string? Titular { get; set; }

    /// <summary>Null: la transferencia no vence.</summary>
    [Range(1, ServicioTransferenciaTienda.PlazoMaximoHoras)]
    public int? PlazoTransferenciaHoras { get; set; }

    /// <summary>Sale en /tiendas. Sin el campo, queda tildada.</summary>
    public bool AparecerEnTiendas { get; set; } = true;
}

public class PublicarProductosPedido
{
    [Required, MinLength(1), MaxLength(ServicioCatalogoTienda.MaximoPorVez)]
    public List<int> Ids { get; set; } = new();

    public bool Publicado { get; set; }
}

public class ClavesProductoPedido
{
    /// <summary>Hasta 3 frases de hasta 60 caracteres. Vacías se descartan.</summary>
    [MaxLength(ServicioClavesProducto.Maximo)]
    public List<string?> Claves { get; set; } = new();
}

public class PrecioDominioPropioPedido
{
    public int Precio { get; set; }
    [Required]
    public string Clave { get; set; } = "";
}

public class TextoGestionPedido
{
    [Required, MaxLength(ServicioTextoGestion.LargoMaximo)]
    public string Texto { get; set; } = "";
    [Required]
    public string Clave { get; set; } = "";
}

public class DominioPropioLocalPedido
{
    public bool Habilitado { get; set; }
    [Required]
    public string Clave { get; set; } = "";
}

public class DestacarProductosPedido
{
    [Required, MinLength(1), MaxLength(ServicioCatalogoTienda.MaximoPorVez)]
    public List<int> Ids { get; set; } = new();

    public bool Destacado { get; set; }
}

public class BannerTiendaPedido
{
    /// <summary>Base64 de la imagen (acepta el prefijo data:image/...;base64,).</summary>
    [Required]
    public string Imagen { get; set; } = "";

    /// <summary>estirado, centrado, izquierda o derecha. Vacío: centrado.</summary>
    [MaxLength(20)]
    public string? Ajuste { get; set; }
}

public class AjusteBannerPedido
{
    [Required, MaxLength(20)]
    public string Ajuste { get; set; } = "";
}

/// <summary>0 en IdCategoria = sin categoría propia.</summary>
public class AsignarCategoriaProductosPedido
{
    [Required, MinLength(1), MaxLength(ServicioCatalogoTienda.MaximoPorVez)]
    public List<int> Ids { get; set; } = new();

    public int IdCategoria { get; set; }
}

/// <summary>Filtros de la lista de Productos, por query string.</summary>
public class FiltroProductos
{
    [MaxLength(100)]
    public string? Q { get; set; }

    [MaxLength(80)]
    public string? Codigo { get; set; }

    public bool? Sector { get; set; }

    [MaxLength(20)]
    public string? Tipo { get; set; }

    public int? IdGrupo { get; set; }
    public bool? SinGrupo { get; set; }
    public bool? StockBajo { get; set; }
    public int? IdProveedor { get; set; }
    public int? IdCategoria { get; set; }
    public bool? Publicado { get; set; }
}

/// <summary>Publica u oculta todo lo que cumple los filtros, no solo la página que se ve.</summary>
public class PublicarListaPedido
{
    public bool Publicado { get; set; }
}

public class ImagenProductoPedido
{
    /// <summary>Base64 de la imagen (acepta el prefijo data:image/...;base64,).</summary>
    [Required]
    public string Imagen { get; set; } = "";

    /// <summary>Dirección de la propuesta que el dueño descartó al subir la propia.</summary>
    [MaxLength(500)]
    public string? Rechazada { get; set; }
}

public class AceptarImagenPedido
{
    [Range(1, ServicioImagenesTienda.MaximoPorProducto)]
    public int Orden { get; set; } = 1;
}

public class CarritoTiendaPedido
{
    [Required, MinLength(1), MaxLength(ServicioPedidosTienda.MaximoLineas)]
    public List<ItemPedidoTiendaPedido> Items { get; set; } = new();

    [Range(-90, 90)]
    public decimal? Latitud { get; set; }

    [Range(-180, 180)]
    public decimal? Longitud { get; set; }
}

/// <summary>Pedido de la tienda pública. Sin importes: los pone el servidor.</summary>
public class PedidoTiendaPedido
{
    [Required, MaxLength(ServicioPedidosTienda.LargoMaximoNombre)]
    public string Nombre { get; set; } = "";

    [Required, MaxLength(30)]
    public string Telefono { get; set; } = "";

    [Required, MaxLength(ServicioPedidosTienda.LargoMaximoEmail)]
    public string Email { get; set; } = "";

    [Required, MinLength(1), MaxLength(ServicioPedidosTienda.MaximoLineas)]
    public List<ItemPedidoTiendaPedido> Items { get; set; } = new();

    /// <summary>coordinar, mercadopago o transferencia.</summary>
    [MaxLength(20)]
    public string? MedioPago { get; set; }

    /// <summary>Campo oculto contra bots: una persona lo deja vacío.</summary>
    [MaxLength(200)]
    public string? Sitio { get; set; }

    /// <summary>retiro o envio. Vacío: retiro.</summary>
    [MaxLength(20)]
    public string? Modalidad { get; set; }

    [MaxLength(ServicioTienda.LargoMaximoDato)]
    public string? DireccionEnvio { get; set; }

    [Range(-90, 90)]
    public decimal? Latitud { get; set; }

    [Range(-180, 180)]
    public decimal? Longitud { get; set; }

    /// <summary>Mínimo que vio el comprador al abrir la tienda. No decide el pedido.</summary>
    [Range(0, ServicioPedidoMinimo.Maximo)]
    public int? PedidoMinimoVisto { get; set; }
}

public class EstadoPedidoTiendaPedido
{
    [Required, MaxLength(20)]
    public string Estado { get; set; } = "";
}

public class EntregarPedidoTiendaPedido
{
    public int IdMetodoPago { get; set; }
}

public class PreferenciasAvisoPedido
{
    public bool Sonido { get; set; }
    public bool PushNuevos { get; set; }
    public bool PushCancelados { get; set; }
}

public class SuscripcionPushPedido
{
    [Required, MaxLength(ServicioPush.LargoMaximoEndpoint)]
    public string Endpoint { get; set; } = "";

    [Required, MaxLength(100)]
    public string P256dh { get; set; } = "";

    [Required, MaxLength(30)]
    public string Auth { get; set; } = "";
}

public class ItemPedidoTiendaPedido
{
    public int IdProducto { get; set; }

    [Range(1, ServicioPedidosTienda.MaximoCantidad)]
    public int Cantidad { get; set; }

    public int? IdTalleProducto { get; set; }
}
