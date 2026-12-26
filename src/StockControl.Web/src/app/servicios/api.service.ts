import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from '../../environments/environment';

export const TEXTO_GESTION_POR_DEFECTO =
  'Por cada pedido concretado hay una gestión. El dueño elige si la paga él o el comprador. Un pedido cancelado no la paga.';

export interface TalleProductoDto {
  id: number;
  idProducto?: number;
  talle: string;
  cantidad: number;
  codigo: string;
  orden: number;
}

export interface ProductoDto {
  id: number;
  idLocal: number;
  codigo: string;
  nombre: string;
  cantidad: number;
  costo: number;
  precio: number;
  productoSector: boolean;
  precioPorKilo?: number;
  idGrupoProducto?: number;
  nombreGrupo?: string | null;
  /** Categoría propia. Al guardar: 0 la saca, sin valor no la toca. */
  idCategoria?: number | null;
  /** Efectiva: la propia o la del grupo. */
  nombreCategoria?: string | null;
  categoriaDelGrupo?: boolean;
  fechaModificacion?: string | null;
  usuarioModificacion?: string | null;
  puedeModificarPrecio?: boolean;
  publicado?: boolean;
  publicable?: boolean;
  /** Carrusel de la tienda. Hasta 10, y solo si está publicado. */
  destacado?: boolean;
  /** Texto de la ficha de la tienda. Al guardar: vacío la borra. */
  descripcion?: string | null;
  esIndumentaria?: boolean;
  tipoTalle?: string;
  talles?: TalleProductoDto[];
  enDolares?: boolean;
  costoUsd?: number | null;
  precioUsd?: number | null;
}

export type OrdenTienda = 'nombre' | 'precio';

export type EstadoTienda = 'inactiva' | 'activa' | 'pausada';

export type VistaTienda = 'catalogo' | 'pausada' | 'cerrada';

/** estirado llena el ancho. El resto muestra la imagen a su tamaño. */
export type AjusteBanner = 'estirado' | 'centrado' | 'izquierda' | 'derecha';

export interface ConfiguracionTiendaDto {
  alias: string;
  estado: EstadoTienda;
  direccion: string;
  horario: string;
  whatsApp: string;
  /** Opcional. Vacío: no se muestra en la tienda. */
  correo: string;
  /** Usuario de Instagram, sin @. */
  instagram: string;
  haceEnvios: boolean;
  envioGratisSiempre: boolean;
  precioEnvioKm: number | null;
  envioMinimo: number | null;
  radioEnvioKm: number | null;
  envioGratisDesde: number | null;
  latitud: number | null;
  longitud: number | null;
  gestionACargoComprador: boolean;
  /** chips = pocas; menu = lateral con subcategorías. */
  filtroCategorias: 'chips' | 'menu';
  /** Solo al guardar: acepta los términos de la tienda online. */
  aceptaTerminosTienda?: boolean;
  cbu: string;
  aliasCbu: string;
  titular: string;
  /** Null: la transferencia no vence. */
  plazoTransferenciaHoras: number | null;
  /** Pesos enteros. 0: sin mínimo. */
  pedidoMinimo: number;
  /** Minutos. 0: no se muestra ni se precarga. */
  minutosPreparacion: number;
  /** Opcional. Vacío: el pie no muestra el link. */
  politicasDevolucion: string;
  /** Opcional. Vacío: no hay barra de aviso. */
  mensajeBarra: string;
  /** Vacío: la barra usa el color de los botones. */
  colorBarra: string | null;
  dominioTienda?: string;
  dominioTiendaVerificado?: boolean;
  dominioPropioHabilitado?: boolean;
  metaPixelId?: string;
  googleAnalyticsId?: string;
  precioDominioPropio?: number;
  ipPublica?: string;
  /** Vacío: botones verdes de TiendaCaja. */
  colorMarca: string | null;
  /** Vacío: fondo crema de TiendaCaja. */
  colorFondo: string | null;
  /** Vacío: la ficha de producto queda clara. */
  colorFicha: string | null;
  soloPaletaTienda?: boolean;
  soloPaleta?: boolean;
  /** Sale en /tiendas. Sin tildar, el link propio sigue andando. */
  aparecerEnTiendas: boolean;
  /** CUIT o CUIL del local. Sin valor, la tienda no se publica. */
  cuit?: string;
}

export interface LugarEncontradoDto {
  nombre: string;
  latitud: number;
  longitud: number;
}

export interface TiendaCercaDto {
  alias: string;
  nombre: string;
  direccion: string;
  horario: string;
  latitud: number;
  longitud: number;
  distanciaKm: number;
  envia: boolean;
  pedidoMinimo: number;
  logo: string | null;
}

export interface BarraAvisoTiendaDto {
  mensaje: string;
  /** Null: el color de los botones. */
  color: string | null;
  textoClaro: boolean;
}

export interface TiendaPublicaDto {
  alias: string;
  demo?: boolean;
  nombre: string;
  colorMarca: string | null;
  colorFondo: string | null;
  colorFicha: string | null;
  soloPaletaTienda?: boolean;
  soloPaleta?: boolean;
  logo: string | null;
  banner: string | null;
  ajusteBanner: AjusteBanner;
  /** Null: sin mensaje o la tienda no está en catálogo. */
  barra: BarraAvisoTiendaDto | null;
  metaPixelId?: string | null;
  googleAnalyticsId?: string | null;
  dominioPropio?: string | null;
  destacados: ProductoTiendaDto[];
  /** Hay publicados con oferta de tienda vigente: muestra el filtro Promociones. */
  hayPromociones?: boolean;
  textoClaro: boolean;
  textoClaroFicha: boolean;
  vista: VistaTienda;
  horario: string;
  direccion: string;
  whatsApp: string;
  correo: string;
  instagram: string;
  haceEnvios: boolean;
  latitud: number | null;
  longitud: number | null;
  filtroCategorias: 'chips' | 'menu';
  /** Pesos enteros que vinieron al abrir la tienda. 0: sin mínimo. */
  pedidoMinimo: number;
  /** Minutos estimados. 0: no se muestra. */
  minutosPreparacion: number;
  /** Políticas del local. Vacío: el pie no muestra el link. */
  politicasDevolucion?: string;
  /** Formateado 20-12345678-9. Vacío si la tienda no está en catálogo. */
  cuit?: string;
  /** Gestión que paga el comprador. 0 si la absorbe el local o está exento. */
  gestionComprador?: number;
  categorias: { id: number; nombre: string; idPadre: number | null; cantidad: number }[];
}

export interface ImagenTiendaDto {
  id: number;
  origen: string;
  fuente: string;
  enlace: string;
  licencia: string;
}

export interface PackTiendaDto {
  cantidad: number;
  etiqueta: string;
  importe: number;
  ahorro: number;
  hayStock: boolean;
  tallesConStock?: number[] | null;
}

export interface ProductoTiendaDto {
  id: number;
  codigo: string;
  nombre: string;
  precio: number;
  idCategoria: number | null;
  hayStock: boolean;
  imagenes: ImagenTiendaDto[];
  descripcion: string;
  /** Precio de lista. `precio` ya trae la oferta. */
  precioLista: number;
  oferta: string;
  ahorro: number;
  esIndumentaria?: boolean;
  tipoTalle?: string;
  etiquetaTalle?: string;
  talles?: { id: number; talle: string; hayStock: boolean }[];
  packs?: PackTiendaDto[];
  /** Solo en la ficha. Hasta 3 frases cortas. */
  claves?: string[];
}

export interface FiltroProductos {
  sector?: boolean;
  codigo?: string;
  idGrupo?: number;
  sinGrupo?: boolean;
  stockBajo?: boolean;
  idProveedor?: number;
  idCategoria?: number;
  publicado?: boolean;
}

export interface ItemCarritoTienda {
  idProducto: number;
  cantidad: number;
  idTalleProducto?: number | null;
}

export interface EnvioTiendaDto {
  ofrece: boolean;
  disponible: boolean;
  distanciaKm: number | null;
  importe: number;
  origen: 'recorrido' | 'recta' | null;
  motivo: string | null;
}

export interface CotizacionTiendaDto {
  lineas: { idProducto: number; nombre: string; cantidad: number; precioUnitario: number; subTotal: number; maximo: number | null; precioLista: number; oferta: string; ahorro: number; idTalleProducto: number | null; talle: string }[];
  noDisponibles: number[];
  total: number;
  /** Destacados con stock que no están en el carrito, hasta 3. */
  sugeridos?: ProductoTiendaDto[];
  /** Gestión a cargo del comprador (0 si la absorbe el local) y total de productos + gestión. El envío se suma aparte. */
  comprador: { gestion: number; total: number };
  envio: EnvioTiendaDto;
  /** Null si el local no conectó Mercado Pago. */
  mercadoPago: { gestion: number; total: number } | null;
  /** Null si el local no cargó CBU o alias y titular. */
  transferencia: { gestion: number; total: number } | null;
}

export type EstadoPedidoTienda = 'nuevo' | 'preparando' | 'listo' | 'entregado' | 'cancelado';

export type MedioPagoTienda = 'coordinar' | 'mercadopago' | 'transferencia';

export type EstadoPagoTienda = 'sinpago' | 'pendiente' | 'pagado' | 'reembolsado';

export interface PedidoPanelListaDto {
  id: number;
  numero: number;
  estado: EstadoPedidoTienda;
  medioPago: MedioPagoTienda;
  estadoPago: EstadoPagoTienda;
  creado: string;
  nombre: string;
  total: number;
  modalidad: string;
  productos: number;
}

export interface PedidoPanelDto {
  id: number;
  numero: number;
  estado: EstadoPedidoTienda;
  creado: string;
  actualizado: string | null;
  cancelado: string | null;
  entregado: string | null;
  idInformeVenta: number | null;
  nombre: string;
  telefono: string;
  telefonoVisible: string;
  email: string;
  subtotal: number;
  envio: number;
  total: number;
  modalidad: string;
  direccionEnvio: string;
  distanciaKm: number | null;
  origenDistancia: string;
  medioPago: MedioPagoTienda;
  estadoPago: EstadoPagoTienda;
  gestion: number;
  gestionACargoComprador: boolean;
  pagado: string | null;
  vencePago: string | null;
  esperaPago: boolean;
  siguientes: EstadoPedidoTienda[];
  lineas: { id: number; codigo: string; nombre: string; cantidad: number; precioUnitario: number; subTotal: number; idTalleProducto: number | null; talle: string }[];
}

export interface AvisoDto {
  id: number;
  tipo: string;
  texto: string;
  idPedidoTienda: number;
  creado: string;
  leido: boolean;
}

export interface ContadorAvisosDto {
  puedeVerPedidos: boolean;
  noLeidos: number;
  ultimo: number;
  sonido: boolean;
}

export interface PreferenciasAvisoDto {
  sonido: boolean;
  pushNuevos: boolean;
  pushCancelados: boolean;
  clavePush: string | null;
}

export interface SuscripcionPushDto {
  endpoint: string;
  p256dh: string;
  auth: string;
}

export interface PedidoTiendaDto {
  numero: number;
  estado: EstadoPedidoTienda;
  puedeCancelar: boolean;
  creado: string;
  nombre: string;
  subtotal: number;
  gestion: number;
  envio: number;
  total: number;
  modalidad: string;
  direccionEnvio: string;
  distanciaKm: number | null;
  origenDistancia: string;
  medioPago: MedioPagoTienda;
  estadoPago: EstadoPagoTienda;
  urlPago: string | null;
  venceElPago: string | null;
  /** Solo mientras el local no confirmó la transferencia. */
  transferencia: { cbu: string; alias: string; titular: string } | null;
  lineas: { nombre: string; cantidad: number; precioUnitario: number; subTotal: number; precioLista: number; oferta: string | null; ahorro: number; idTalleProducto: number | null; talle: string }[];
  local: { nombre: string; direccion: string; horario: string; whatsApp: string; correo: string; instagram: string; colorMarca: string | null; colorFondo: string | null; colorFicha: string | null; logo: string | null; textoClaro: boolean; textoClaroFicha: boolean; soloPaleta?: boolean };
}

export interface ImagenProductoDto {
  orden: number;
  origen: string;
  fuente: string;
  enlace: string;
  licencia: string;
  datos: string | null;
}

export interface PropuestaImagenDto {
  disponible: boolean;
  sinRespuesta: boolean;
  url: string;
  fuente: string;
  enlace: string;
  licencia: string;
}

export type EstadoAbono = 'pendiente' | 'trial' | 'al_dia' | 'por_vencer' | 'vencido';

export type EstadoDebito = '' | 'pendiente' | 'activa' | 'pausada' | 'cancelada';

export interface LocalAdminDto {
  idLocal: number;
  nombre: string;
  estado: EstadoAbono;
  vence: string | null;
}

export interface UsuarioAdminDto {
  id: number;
  nombre: string;
  nombreUsuario: string;
  email: string;
  rol: string;
  activo: boolean;
  locales: LocalAdminDto[];
}

export interface GestionTiendaAdminDto {
  mes: string;
  importe: number;
  total: number;
  totalPendiente: number;
  totalSaldada: number;
  items: {
    idLocal: number;
    nombre: string;
    pedidos: number;
    gestion: number;
    fueraDeMp: number;
    pendiente: number;
    saldada: number;
    puedeAnularSaldo: boolean;
  }[];
}

export interface LocalPlataformaDto {
  idLocal: number;
  nombre: string;
  activo: boolean;
  cliente: string;
  estado: string;
  vence: string | null;
  exentoGestion: boolean;
  importeGestion: number;
  dominioPropioHabilitado?: boolean;
  dominioTienda?: string | null;
  dominioTiendaVerificado?: boolean;
  empleados: number;
}

export interface MensajeContactoDto {
  id: number;
  nombre: string;
  correo: string;
  mensaje: string;
  creado: string;
  leido: string | null;
  vence: string | null;
}

export interface ResumenLocalesAdmin {
  totalMes: number;
  precioMensual: number;
  localesPagos: number;
  telefono: string;
  email: string;
  items: LocalPlataformaDto[];
}

export interface UsuarioCreadoDto {
  id: number;
  nombre: string;
  nombreUsuario: string;
  rol: string;
  activo: boolean;
}

export interface LocalDto {
  idLocal: number;
  nombre: string;
  estado: EstadoAbono;
  vence: string | null;
  diasRestantes: number;
  puedeOperarCaja: boolean;
  debito: EstadoDebito;
  configuracionGuardada: boolean;
}

export interface PlanPublico {
  id: number;
  nombre: string;
  tipo: string;
  precioMes: number;
  precioDespues: number;
  meses: number;
  importe: number;
  bajada: string;
  activo: boolean;
}

export interface OpcionAbono {
  id: number;
  nombre: string;
  tipo: string;
  precio: number;
  meses: number;
  bajada: string;
  porMes: boolean;
}

export interface AbonoDto {
  estado: EstadoAbono;
  vence: string | null;
  limite: string | null;
  diasRestantes: number;
  puedeOperarCaja: boolean;
  enGracia: boolean;
  pagoPendiente: boolean;
  debito: EstadoDebito;
  email: string;
  precioMensual: number;
  precioDebito: number;
  precioIntroductorio: boolean;
  opciones: OpcionAbono[];
  ventasWhatsApp: string | null;
  gestionPendiente: number;
  gestionPedidos: number;
  gestionLimite: string | null;
  gestionVencida: boolean;
  pagoGestionPendiente: boolean;
  renueva: boolean;
  precioPactado?: number | null;
  precioPactadoHasta?: string | null;
  descuentoPendiente?: { porcentaje: number; inicio: string | null; fin: string | null; descripcion: string } | null;
}

export interface ArrepentimientoAdminDto {
  codigo: string;
  nombre: string;
  correo: string;
  local: string;
  mensaje: string;
  estado: string;
  creado: string;
  idAbono: number | null;
  dentroDePlazo: boolean | null;
  motivo: string;
  nota: string;
  mailEnviado: boolean;
  diasRestantes: number | null;
}

export interface ArrepentimientoTiendaDto {
  codigo: string;
  nombre: string;
  correo: string;
  mensaje: string;
  estado: string;
  creado: string;
  idPedidoTienda: number | null;
  dentroDePlazo: boolean | null;
  motivo: string;
  nota: string;
  mailEnviado: boolean;
  diasRestantes: number | null;
}

export interface ResolverArrepentimientoDto {
  accion: string;
  motivo?: string;
  nota?: string;
  aMano?: boolean;
  clave?: string;
}

export interface AvisoPrecioDto {
  idCambio: number;
  nombrePlan: string;
  precioNuevo: number;
  precioHoy: number;
  tieneDebito: boolean;
}

export interface PagoAbonoDto {
  id: number;
  importe: number;
  descuento: number;
  meses: number;
  origen: string;
  idPagoMp: string | null;
  fechaAcreditacion: string | null;
  idPlan: number | null;
}

export interface ConstanciaAbonoDto {
  id: number;
  titular: string;
  identificacion: string;
  nombreLocal: string;
  plan: string;
  importe: number;
  descuento: number;
  fecha: string | null;
  idPagoMp: string;
  origen: string;
}

export interface CorteAdminDto {
  id: number;
  inicio: string;
  fin: string;
  descripcion: string;
  creado: string;
  porcentaje: number;
  pendientes: number;
  usados: number;
}

export interface RegistroPedidoDto {
  nombre: string;
  email: string;
  nombreUsuario: string;
  nombreLocal: string;
  modalidad: 'prueba' | 'pagar';
  clave: string;
  sitio: string;
  captcha: string;
  aceptaTerminos: boolean;
}

/** Venta que se manda a POST /ventas. Con IdVentaCliente, reenviarla no la duplica. */
export interface VentaPedidoDto {
  items: ItemVenta[];
  pagos: PagoVenta[];
  descuentoPorcentaje: number;
  cobrarAlCosto: boolean;
  idPedidoEspera?: number;
  sinOfertas: boolean;
  idVentaCliente: string;
  fechaCobro?: string;
  desdeSinConexion?: boolean;
  totalVisto?: number;
}

export interface ItemVenta {
  idProducto: number;
  codigo: string;
  nombre: string;
  cantidad: number;
  precioUnitario: number;
  porKilo?: boolean;
  idTalleProducto?: number;
  talle?: string;
}

export interface ConfiguracionLocalDto {
  nombreLocal: string;
  factorGanancia: number;
  factorGananciaSector: number;
  factorGananciaGenerico: number;
  iva: number;
  stockRigido: boolean;
  umbralStockBajo: number;
  empleadoPuedeModificarPrecios: boolean;
  empleadoPuedeFiar: boolean;
  empleadoVePedidosTienda: boolean;
  empleadoVeVentasCaja: boolean;
  empleadoPuedeSumarStock: boolean;
  formatoTicket: string;
  imprimirTicketAlCobrar: boolean;
  permitirCantidadesNegativas: boolean;
  cantidadCajas: number;
}

export interface ConfiguracionTicketDto {
  formatoTicket: string;
  imprimirTicketAlCobrar: boolean;
  permitirCantidadesNegativas: boolean;
  nombreLocal: string;
}

export interface UsuarioDto {
  id: number;
  nombre: string;
  nombreUsuario: string;
  rol: string;
  activo: boolean;
  locales: { idLocal: number; nombre: string }[];
}

export interface PagoVenta {
  idMetodoPago: number;
  importe: number;
}

export interface MetodoPagoDto {
  id: number;
  descripcion: string;
  activo: boolean;
  integracion: string;
  descuentoPorcentaje: number;
  recargoPorcentaje: number;
}

export interface CuentaMercadoPagoDto {
  vinculada: boolean;
  vinculadaPoint: boolean;
  puestos: { nroCaja: number; listo: boolean; urlQr: string; idLector: string }[];
}

export interface LectorMercadoPagoDto {
  id: string;
  serial: string;
  modelo: string;
  modo: string;
}

export type TipoOferta = 'descuento' | 'llevaPaga' | 'precioDesde' | 'precioExacto' | 'precio';

export interface OpcionesOfertaDto {
  anulaConDescuentoCaja: boolean;
  anulaConAlCosto: boolean;
  permiteNoAplicarEnCaja: boolean;
  /** «También en la tienda»: la tienda pública aplica solo estas. */
  enTienda: boolean;
}

export interface OfertaVigenteDto extends OpcionesOfertaDto {
  idProducto: number;
  tipo: TipoOferta;
  porcentaje: number;
  lleva: number;
  paga: number;
  precioUnidad: number;
  descripcion: string;
}

export interface OfertaPedidoDto extends OpcionesOfertaDto {
  idProducto: number;
  tipo: TipoOferta;
  porcentaje: number;
  lleva: number;
  paga: number;
  precioUnidad: number;
  fechaDesde: string;
  fechaHasta: string;
  sinFin: boolean;
  /** Confirmó el aviso de precio bajo el costo. */
  confirmaBajoCosto?: boolean;
}

export interface OfertaDto extends OfertaPedidoDto {
  id: number;
  codigo: string;
  nombre: string;
  descripcion: string;
  vigente: boolean;
}

export interface ComboLineaDto {
  idProducto: number;
  cantidad: number;
}

export interface ComboVigenteDto {
  id: number;
  nombre: string;
  precioTotal: number;
  lineas: ComboLineaDto[];
}

export interface ComboPedidoDto {
  nombre: string;
  precioTotal: number;
  fechaDesde: string;
  fechaHasta: string;
  sinFin: boolean;
  lineas: ComboLineaDto[];
}

export interface ComboDto extends Omit<ComboPedidoDto, 'lineas'> {
  id: number;
  vigente: boolean;
  lineas: (ComboLineaDto & { nombre: string })[];
}

export interface PedidoEsperaDto {
  id: number;
  nota: string;
  fecha: string;
  productos: number;
}

export interface LineaPedidoCargadaDto {
  idProducto: number;
  codigo: string;
  nombre: string;
  cantidad: number;
  precioUnitario: number;
  costo: number;
  sector: boolean;
  generico: boolean;
  porKilo?: boolean;
  precioAnterior: number | null;
  idTalleProducto: number;
  talle: string;
}

export interface PedidoCargadoDto {
  id: number;
  nota: string;
  descuentoPorcentaje: number;
  alCosto: boolean;
  lineas: LineaPedidoCargadaDto[];
  faltantes: string[];
}

export interface CobroMercadoPagoDto {
  id: number;
  estado: string;
  modo: string;
  importe: number;
  qrData: string;
  idInformeVenta: number | null;
}

export interface FilaListaEncontradaDto {
  fila: number;
  codigo: string;
  nombre: string;
  costoPack: number;
  unidadesPack: number;
  costoAntes: number;
  costoNuevo: number;
  precioAntes: number;
  precioNuevo: number;
  aviso: string;
}

export interface RevisionListaDto {
  encontrados: FilaListaEncontradaDto[];
  noEncontrados: { fila: number; codigo: string }[];
  salteados: { fila: number; codigo: string; motivo: string }[];
}

export interface PedidoAumento {
  idCategoria?: number;
  idProveedor?: number;
  ids?: number[];
  tipoPrecio: string;
  valorPrecio: number;
  tipoCosto: string;
  valorCosto: number;
  redondeoPrecio: number;
}

export interface FilaAumentoDto {
  idProducto: number | null;
  idGrupoProducto: number | null;
  nombre: string;
  precioAntes: number;
  precioDespues: number;
  costoAntes: number;
  costoDespues: number;
}

export interface VistaPreviaAumentoDto {
  cantidad: number;
  total: number;
  filas: FilaAumentoDto[];
}

export interface UltimoAumentoDto {
  fecha: string;
  usuario: string;
  cantidad: number;
  redondeo: number;
  deshecho: boolean;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly base = environment.apiUrl;

  constructor(private readonly http: HttpClient) {}

  login(usuario: string, clave: string) {
    return this.http.post<{ token: string; rol: string; nombre: string; terminosVigentes: boolean }>(
      `${this.base}/auth/login`,
      { usuario, clave }
    );
  }

  entrarDemo() {
    return this.http.post<{
      token: string;
      rol: string;
      nombre: string;
      idLocal: number;
      nombreLocal: string;
      nroCaja: number;
      configuracionGuardada: boolean;
      aliasTienda: string;
      demo: boolean;
      terminosVigentes: boolean;
    }>(`${this.base}/demo/entrar`, {});
  }

  salirDemo() {
    return this.http.post(`${this.base}/demo/salir`, {});
  }

  terminosSesion() {
    return this.http.get<{ vigente: boolean }>(`${this.base}/auth/terminos`);
  }

  aceptarTerminos() {
    return this.http.post<{ vigente: boolean }>(`${this.base}/auth/terminos`, { acepta: true });
  }

  locales() {
    return this.http.get<{ totalMensual: number; precioMensual: number; items: LocalDto[] }>(`${this.base}/locales`);
  }

  contratarLocal(nombre: string, aceptaTerminos: boolean, idPlan: number) {
    return this.http.post<{ idLocal: number; nombre: string; urlPago: string }>(`${this.base}/locales/contratar`, { nombre, aceptaTerminos, idPlan });
  }

  pagarContratacion(idLocal: number, idPlan: number) {
    return this.http.post<{ idLocal: number; nombre: string; urlPago: string }>(`${this.base}/locales/${idLocal}/contratar/pago`, { idPlan });
  }

  usuariosAdmin() {
    return this.http.get<UsuarioAdminDto[]>(`${this.base}/admin/usuarios`);
  }

  usuariosDelDueno(id: number) {
    return this.http.get<UsuarioCreadoDto[]>(`${this.base}/admin/usuarios/${id}/creados`);
  }

  localesAdmin() {
    return this.http.get<ResumenLocalesAdmin>(`${this.base}/admin/locales`);
  }

  altaLocalAdmin(idUsuario: number, nombre: string) {
    return this.http.post(`${this.base}/admin/usuarios/${idUsuario}/locales`, { nombre });
  }

  altaLocalConDueno(pedido: { nombre: string; idDueno: number; nombreDueno: string; email: string; nombreUsuario: string; claveDueno: string; idLocalOrigen: number; copiarStock: boolean }) {
    return this.http.post<{ idLocal: number; nombre: string; cantidadProductos: number }>(`${this.base}/admin/locales`, pedido);
  }

  marcarPagoAdmin(idLocal: number, clave: string, canal: string) {
    return this.http.post<{ idLocal: number; estado: string; vence: string }>(`${this.base}/admin/locales/${idLocal}/pago`, { clave, canal });
  }

  cambiarVencimientoAdmin(idLocal: number, vence: string, clave: string) {
    return this.http.post(`${this.base}/admin/locales/${idLocal}/vencimiento`, { vence, clave });
  }

  desactivarLocal(idLocal: number, clave: string) {
    return this.http.post(`${this.base}/admin/locales/${idLocal}/desactivar`, { clave });
  }

  activarLocal(idLocal: number, clave: string) {
    return this.http.post(`${this.base}/admin/locales/${idLocal}/activar`, { clave });
  }

  configurarGestionAdmin(idLocal: number, importe: number, exento: boolean, clave: string) {
    return this.http.post(`${this.base}/admin/locales/${idLocal}/gestion`, { importe, exento, clave });
  }

  precioDominioPropioAdmin() {
    return this.http.get<{ precioDominioPropio: number }>(`${this.base}/admin/dominio-propio/precio`);
  }

  /** Si falla, las páginas muestran TEXTO_GESTION_POR_DEFECTO. */
  textoGestion() {
    return this.http.get<{ texto: string }>(`${this.base}/textos/gestion`);
  }

  guardarTextoGestionAdmin(texto: string, clave: string) {
    return this.http.put<{ texto: string }>(`${this.base}/admin/textos/gestion`, { texto, clave });
  }

  guardarPrecioDominioPropioAdmin(precio: number, clave: string) {
    return this.http.put<{ precioDominioPropio: number }>(`${this.base}/admin/dominio-propio/precio`, { precio, clave });
  }

  habilitarDominioPropioAdmin(idLocal: number, habilitado: boolean, clave: string) {
    return this.http.put<{ idLocal: number; dominioPropioHabilitado: boolean; dominioTienda: string | null; dominioTiendaVerificado: boolean }>(
      `${this.base}/admin/locales/${idLocal}/dominio-propio`, { habilitado, clave });
  }

  verificarDominioTienda() {
    return this.http.post<{ verificado: boolean; estado: 'sin_dns' | 'otra_web' | 'verificado'; ipsEncontradas: string[]; ipEsperada: string; mensaje: string }>(
      `${this.base}/tienda/dominio/verificar`, {});
  }

  tiendaPorDominio() {
    return this.http.get<{ alias: string; dominio: string }>(`${this.base}/tienda-por-dominio`);
  }

  saldarGestionAdmin(idLocal: number, clave: string) {
    return this.http.post(`${this.base}/admin/locales/${idLocal}/gestion/saldar`, { clave });
  }

  anularSaldoGestionAdmin(idLocal: number, clave: string) {
    return this.http.post(`${this.base}/admin/locales/${idLocal}/gestion/anular-saldo`, { clave });
  }

  gestionTiendaAdmin(mes: string) {
    return this.http.get<GestionTiendaAdminDto>(`${this.base}/admin/gestion-tienda`, { params: new HttpParams().set('mes', mes) });
  }

  guardarTelefonoVentas(telefono: string, email: string, clave: string) {
    return this.http.put<{ telefono: string; email: string }>(`${this.base}/admin/ventas/telefono`, { telefono, email, clave });
  }

  contactoVentas() {
    return this.http.get<{ telefono: string; url: string | null; email: string; formularioActivo: boolean; apertura: string }>(`${this.base}/ventas/contacto`);
  }

  enviarContacto(body: { nombre: string; correo: string; mensaje: string; sitio: string; apertura: string; captcha?: string }) {
    return this.http.post(`${this.base}/ventas/contacto`, body);
  }

  mensajesContacto() {
    return this.http.get<{ activo: boolean; items: MensajeContactoDto[] }>(`${this.base}/admin/contacto`);
  }

  marcarContactoLeido(id: number) {
    return this.http.post<{ id: number; leido: string; vence: string }>(`${this.base}/admin/contacto/${id}/leido`, {});
  }

  guardarFormularioContacto(activo: boolean, clave: string) {
    return this.http.put<{ activo: boolean }>(`${this.base}/admin/contacto`, { activo, clave });
  }

  anularPagoAdmin(idLocal: number, clave: string) {
    return this.http.post<{ idLocal: number; estado: string; vence: string }>(`${this.base}/admin/locales/${idLocal}/anular-pago`, { clave });
  }

  hacerAdmin(id: number, clave: string) {
    return this.http.post(`${this.base}/admin/usuarios/${id}/admin`, { clave });
  }

  cambiarClaveAdmin(id: number, clave: string, claveSecreta: string) {
    return this.http.post(`${this.base}/admin/usuarios/${id}/clave`, { clave, claveSecreta });
  }

  bloquearUsuario(id: number, clave: string) {
    return this.http.post(`${this.base}/admin/usuarios/${id}/bloquear`, { clave });
  }

  cerrarSesionesAdmin(id: number) {
    return this.http.post(`${this.base}/admin/usuarios/${id}/cerrar-sesiones`, {});
  }

  eliminarUsuario(id: number, clave: string) {
    return this.http.delete(`${this.base}/admin/usuarios/${id}`, { body: { clave } });
  }

  captchaRegistro() {
    return this.http.get<{ siteKey: string | null }>(`${this.base}/registro/captcha`);
  }

  registrar(pedido: RegistroPedidoDto) {
    return this.http.post<{ token?: string; rol?: string; nombre?: string; pendiente?: boolean; terminosVigentes?: boolean }>(`${this.base}/registro`, pedido);
  }

  pedirArrepentimiento(pedido: { nombre: string; correo: string; local: string; mensaje: string; sitio: string; idLocal?: number; numeroPedido?: number }) {
    return this.http.post<{ codigo: string }>(`${this.base}/arrepentimiento`, pedido);
  }

  pedirArrepentimientoTienda(alias: string, pedido: { nombre: string; correo: string; mensaje: string; sitio: string; idLocal?: number; numeroPedido?: number }) {
    return this.http.post<{ codigo: string }>(`${this.base}/tienda/${alias}/arrepentimiento`, pedido);
  }

  arrepentimientosAdmin() {
    return this.http.get<ArrepentimientoAdminDto[]>(`${this.base}/admin/arrepentimientos`);
  }

  resolverArrepentimientoAdmin(codigo: string, body: ResolverArrepentimientoDto) {
    return this.http.post<{ codigo: string; estado: string }>(`${this.base}/admin/arrepentimientos/${encodeURIComponent(codigo)}/resolver`, body);
  }

  resolverArrepentimientoTienda(codigo: string, body: ResolverArrepentimientoDto) {
    return this.http.post<{ codigo: string; estado: string }>(`${this.base}/arrepentimientos-tienda/${encodeURIComponent(codigo)}/resolver`, body);
  }

  avisosPrecio() {
    return this.http.get<AvisoPrecioDto[]>(`${this.base}/locales/actual/avisos-precio`);
  }

  confirmarAvisoPrecio(id: number) {
    return this.http.post<{ leido: boolean }>(`${this.base}/locales/actual/avisos-precio/${id}/leido`, {});
  }

  pagosAbono() {
    return this.http.get<PagoAbonoDto[]>(`${this.base}/locales/actual/abono/pagos`);
  }

  constanciaAbono(id: number) {
    return this.http.get<ConstanciaAbonoDto>(`${this.base}/locales/actual/abono/pagos/${id}/constancia`);
  }

  arrepentimientosTienda() {
    return this.http.get<ArrepentimientoTiendaDto[]>(`${this.base}/arrepentimientos-tienda`);
  }

  cortesAdmin() {
    return this.http.get<CorteAdminDto[]>(`${this.base}/admin/cortes`);
  }

  crearCorte(body: { inicio: string; fin: string; descripcion: string; clave: string }) {
    return this.http.post<{ id: number; porcentaje: number; locales: number }>(`${this.base}/admin/cortes`, body);
  }

  darDeBajaAbono() {
    return this.http.post<{ renueva: boolean; vence: string | null }>(`${this.base}/locales/actual/abono/baja`, {});
  }

  confirmarCorreo(token: string) {
    return this.http.post<{ confirmado: boolean }>(`${this.base}/registro/confirmar`, { token });
  }

  recuperarClave(identificador: string) {
    return this.http.post<{ mensaje: string }>(`${this.base}/auth/recuperar`, { identificador });
  }

  nuevaClave(token: string, clave: string) {
    return this.http.post<{ cambiada: boolean }>(`${this.base}/auth/recuperar/clave`, { token, clave });
  }

  planes() {
    return this.http.get<PlanPublico[]>(`${this.base}/planes`);
  }

  planesAdmin() {
    return this.http.get<PlanPublico[]>(`${this.base}/admin/planes`);
  }

  guardarPlan(id: number, plan: { nombre: string; precioMes: number; precioDespues: number; meses: number; activo: boolean; clave: string }) {
    return this.http.put<PlanPublico>(`${this.base}/admin/planes/${id}`, plan);
  }

  crearPromo(plan: { nombre: string; precioMes: number; precioDespues: number; meses: number; clave: string }) {
    return this.http.post<PlanPublico>(`${this.base}/admin/planes`, plan);
  }

  abonoActual() {
    return this.http.get<AbonoDto>(`${this.base}/locales/actual/abono`);
  }

  pagarAbono(idPlan: number) {
    return this.http.post<{ urlPago: string }>(`${this.base}/locales/actual/abono/pagar`, { idPlan });
  }

  pagarGestion() {
    return this.http.post<{ urlPago: string }>(`${this.base}/locales/actual/abono/gestion`, {});
  }

  activarDebito(mailPagador: string) {
    return this.http.post<{ urlPago: string }>(`${this.base}/locales/actual/abono/debito`, { mailPagador });
  }

  cancelarDebito() {
    return this.http.delete(`${this.base}/locales/actual/abono/debito`);
  }

  entrar(id: number) {
    return this.http.post<{ token: string; configuracionGuardada: boolean }>(`${this.base}/locales/${id}/entrar`, {});
  }

  /** Una página del catálogo completo (tope 100 por página), para guardarlo en el navegador. */
  productosPagina(pagina: number) {
    const params = new HttpParams().set('tamano', 100).set('pagina', pagina);
    return this.http.get<{ total: number; umbralStockBajo: number; items: ProductoDto[] }>(`${this.base}/productos`, { params });
  }

  productos(q = '', opts?: FiltroProductos, pagina = 1) {
    let params = this.filtroProductos(q, opts).set('tamano', 100);
    if (pagina > 1) params = params.set('pagina', String(pagina));
    return this.http.get<{ total: number; umbralStockBajo: number; puedeModificarPrecio: boolean; puedeSumarStock?: boolean; items: ProductoDto[] }>(`${this.base}/productos`, { params });
  }

  /** Publica u oculta todos los productos que cumplen los filtros, no solo la página cargada. */
  publicarListaProductos(publicado: boolean, q = '', opts?: FiltroProductos) {
    return this.http.put<{ actualizados: number }>(`${this.base}/productos/publicados/lista`, { publicado }, { params: this.filtroProductos(q, opts) });
  }

  private filtroProductos(q: string, opts?: FiltroProductos): HttpParams {
    let params = new HttpParams();
    if (opts?.publicado !== undefined) params = params.set('publicado', String(opts.publicado));
    if (opts?.idProveedor) params = params.set('idProveedor', String(opts.idProveedor));
    if (q) params = params.set('q', q);
    if (opts?.codigo) params = params.set('codigo', opts.codigo);
    if (opts?.sector === true) params = params.set('sector', 'true').set('tipo', 'sector');
    if (opts?.sector === false) params = params.set('sector', 'false').set('tipo', 'comun');
    if (opts?.idGrupo) params = params.set('idGrupo', String(opts.idGrupo));
    if (opts?.sinGrupo) params = params.set('sinGrupo', 'true');
    if (opts?.stockBajo) params = params.set('stockBajo', 'true');
    if (opts?.idCategoria) params = params.set('idCategoria', String(opts.idCategoria));
    return params;
  }

  usuarios() {
    return this.http.get<{ usuarios: UsuarioDto[]; locales: { idLocal: number; nombre: string }[] }>(`${this.base}/usuarios`);
  }

  crearUsuario(body: { nombre: string; nombreUsuario: string; rol: string; idsLocal: number[]; clave: string }) {
    return this.http.post<UsuarioDto>(`${this.base}/usuarios`, body);
  }

  editarUsuario(id: number, body: { nombre: string; nombreUsuario: string; rol: string; idsLocal: number[] }) {
    return this.http.put<UsuarioDto>(`${this.base}/usuarios/${id}`, body);
  }

  cambiarEstadoUsuario(id: number, activo: boolean) {
    return this.http.post(`${this.base}/usuarios/${id}/${activo ? 'activar' : 'desactivar'}`, {});
  }

  resetearClaveUsuario(id: number, clave: string) {
    return this.http.post(`${this.base}/usuarios/${id}/resetear-clave`, { clave });
  }

  cerrarSesionesUsuario(id: number) {
    return this.http.post(`${this.base}/usuarios/${id}/cerrar-sesiones`, {});
  }

  gruposFiltro() {
    return this.http.get<{ idGrupoProducto: number; nombreGrupo: string }[]>(`${this.base}/productos/grupos`);
  }

  crearProducto(p: Partial<ProductoDto>) {
    return this.http.post<ProductoDto>(`${this.base}/productos`, {
      codigo: p.codigo,
      nombre: p.nombre,
      cantidad: p.cantidad ?? 0,
      costo: p.costo ?? 0,
      precio: p.precio ?? 0,
      productoSector: p.productoSector ?? false,
      precioPorKilo: p.precioPorKilo ?? 0,
      idGrupoProducto: p.idGrupoProducto ?? 0,
      idCategoria: p.idCategoria ?? undefined,
      descripcion: p.descripcion ?? '',
      esIndumentaria: p.esIndumentaria ?? false,
      tipoTalle: p.tipoTalle ?? '',
      talles: (p.talles ?? []).map((t) => ({ id: t.id ?? 0, talle: t.talle, cantidad: t.cantidad, codigo: t.codigo ?? '', orden: t.orden ?? 0 })),
      enDolares: p.enDolares ?? false,
      costoUsd: p.enDolares ? (p.costoUsd ?? 0) : null,
      precioUsd: p.enDolares ? (p.precioUsd ?? 0) : null
    });
  }

  editarProducto(id: number, p: Partial<ProductoDto>) {
    return this.http.put<ProductoDto>(`${this.base}/productos/${id}`, {
      codigo: p.codigo,
      nombre: p.nombre,
      cantidad: p.cantidad ?? 0,
      costo: p.costo ?? 0,
      precio: p.precio ?? 0,
      productoSector: p.productoSector ?? false,
      precioPorKilo: p.precioPorKilo ?? 0,
      idGrupoProducto: p.idGrupoProducto ?? 0,
      idCategoria: p.idCategoria ?? undefined,
      descripcion: p.descripcion ?? '',
      esIndumentaria: p.esIndumentaria ?? false,
      tipoTalle: p.tipoTalle ?? '',
      talles: (p.talles ?? []).map((t) => ({ id: t.id ?? 0, talle: t.talle, cantidad: t.cantidad, codigo: t.codigo ?? '', orden: t.orden ?? 0 })),
      enDolares: p.enDolares ?? false,
      costoUsd: p.enDolares ? (p.costoUsd ?? 0) : null,
      precioUsd: p.enDolares ? (p.precioUsd ?? 0) : null
    });
  }

  borrarProducto(id: number) {
    return this.http.delete<void>(`${this.base}/productos/${id}`);
  }

  sumarStock(id: number, cantidad: number, idTalleProducto?: number) {
    return this.http.post<ProductoDto>(`${this.base}/productos/${id}/stock`, { cantidad, idTalleProducto });
  }

  cobrar(pedido: VentaPedidoDto) {
    return this.http.post<{ idInformeVenta: number; total: number; yaRecibida?: boolean }>(`${this.base}/ventas`, pedido);
  }

  permisosCuentas() {
    return this.http.get<{ puedeFiar: boolean; puedeAnular: boolean }>(`${this.base}/cuentas/permisos`);
  }

  clientes(q: string) {
    return this.http.get<ClienteDto[]>(`${this.base}/clientes`, { params: new HttpParams().set('q', q) });
  }

  fiar(cuenta: {
    items: ItemVenta[];
    descuentoPorcentaje: number;
    cobrarAlCosto: boolean;
    sinOfertas: boolean;
    idCliente?: number;
    clienteNuevo?: { nombre: string; telefono: string };
  }) {
    return this.http.post<CuentaDto>(`${this.base}/cuentas`, cuenta);
  }

  cuentas(opts: { cliente?: string; estado?: string; idCliente?: number; pagina?: number }) {
    let params = new HttpParams().set('pagina', String(opts.pagina ?? 1));
    if (opts.idCliente) params = params.set('idCliente', String(opts.idCliente));
    if (opts.cliente) params = params.set('cliente', opts.cliente);
    if (opts.estado) params = params.set('estado', opts.estado);
    return this.http.get<{ total: number; saldo: number; pagina: number; tamano: number; items: CuentaListaDto[] }>(`${this.base}/cuentas`, { params });
  }

  cuenta(id: number) {
    return this.http.get<CuentaDto>(`${this.base}/cuentas/${id}`);
  }

  pagarCuenta(id: number, importe: number, idMetodoPago: number) {
    return this.http.post<{ idInformeVenta: number; saldo: number; estado: string }>(`${this.base}/cuentas/${id}/pagos`, { importe, idMetodoPago });
  }

  cuentaIncobrable(id: number) {
    return this.http.post(`${this.base}/cuentas/${id}/incobrable`, {});
  }

  ofertas(pagina = 1) {
    return this.http.get<{ total: number; pagina: number; tamano: number; items: OfertaDto[] }>(`${this.base}/ofertas`, {
      params: new HttpParams().set('pagina', String(pagina))
    });
  }

  ofertasVigentes() {
    return this.http.get<OfertaVigenteDto[]>(`${this.base}/ofertas/vigentes`);
  }

  crearOferta(oferta: OfertaPedidoDto) {
    return this.http.post<{ id: number }>(`${this.base}/ofertas`, oferta);
  }

  editarOferta(id: number, oferta: OfertaPedidoDto) {
    return this.http.put(`${this.base}/ofertas/${id}`, oferta);
  }

  borrarOferta(id: number) {
    return this.http.delete(`${this.base}/ofertas/${id}`);
  }

  combos() {
    return this.http.get<ComboDto[]>(`${this.base}/combos`);
  }

  combosVigentes() {
    return this.http.get<ComboVigenteDto[]>(`${this.base}/combos/vigentes`);
  }

  crearCombo(combo: ComboPedidoDto) {
    return this.http.post<{ id: number }>(`${this.base}/combos`, combo);
  }

  editarCombo(id: number, combo: ComboPedidoDto) {
    return this.http.put(`${this.base}/combos/${id}`, combo);
  }

  borrarCombo(id: number) {
    return this.http.delete(`${this.base}/combos/${id}`);
  }

  pedidosEspera() {
    return this.http.get<PedidoEsperaDto[]>(`${this.base}/pedidos-espera`);
  }

  guardarPedidoEspera(items: ItemVenta[], nota: string, descuentoPorcentaje: number, alCosto: boolean) {
    return this.http.post<{ id: number }>(`${this.base}/pedidos-espera`, { items, nota, descuentoPorcentaje, alCosto });
  }

  cargarPedidoEspera(id: number) {
    return this.http.get<PedidoCargadoDto>(`${this.base}/pedidos-espera/${id}`);
  }

  borrarPedidoEspera(id: number) {
    return this.http.delete(`${this.base}/pedidos-espera/${id}`);
  }

  editarPrecioProducto(id: number, precio: number) {
    return this.http.put<ProductoDto>(`${this.base}/productos/${id}/precio`, { precio });
  }

  aumentarProductos(body: PedidoAumento) {
    return this.http.post<{ cantidad: number }>(`${this.base}/productos/aumentar`, body);
  }

  vistaPreviaAumento(body: PedidoAumento) {
    return this.http.post<VistaPreviaAumentoDto>(`${this.base}/productos/aumentar/vista-previa`, body);
  }

  plantillaListaProveedor() {
    return this.http.get(`${this.base}/productos/aumentar/lista/plantilla`, { responseType: 'blob' });
  }

  revisarListaProveedor(id: number, archivo: string) {
    return this.http.post<RevisionListaDto>(`${this.base}/productos/aumentar/proveedor/${id}/lista/revisar`, { archivo });
  }

  aplicarListaProveedor(id: number, archivo: string) {
    return this.http.post<{ actualizados: number }>(`${this.base}/productos/aumentar/proveedor/${id}/lista/aplicar`, { archivo });
  }

  ultimoAumento() {
    return this.http.get<UltimoAumentoDto | null>(`${this.base}/productos/aumentar/ultimo`);
  }

  deshacerAumento() {
    return this.http.post<{ restaurados: number; omitidos: { nombre: string }[] }>(`${this.base}/productos/aumentar/deshacer`, {});
  }

  mediosPago() {
    return this.http.get<MetodoPagoDto[]>(`${this.base}/medios-pago`);
  }

  crearMedioPago(descripcion: string, integracion: string) {
    return this.http.post<MetodoPagoDto>(`${this.base}/medios-pago`, { descripcion, integracion, descuentoPorcentaje: 0 });
  }

  editarMedioPago(id: number, descripcion: string, integracion: string, descuentoPorcentaje: number, recargoPorcentaje = 0) {
    return this.http.put<MetodoPagoDto>(`${this.base}/medios-pago/${id}`, { descripcion, integracion, descuentoPorcentaje, recargoPorcentaje });
  }

  cuentaMercadoPago() {
    return this.http.get<CuentaMercadoPagoDto>(`${this.base}/mercadopago/cuenta`);
  }

  conectarMercadoPago(app: 'mostrador' | 'point' = 'mostrador') {
    return this.http.get<{ url: string }>(`${this.base}/mercadopago/conectar`, { params: { app }, withCredentials: true });
  }

  prepararPuestoMercadoPago(nro: number) {
    return this.http.post<CuentaMercadoPagoDto['puestos'][number]>(`${this.base}/mercadopago/puestos/${nro}`, {});
  }

  lectoresMercadoPago() {
    return this.http.get<LectorMercadoPagoDto[]>(`${this.base}/mercadopago/lectores`);
  }

  guardarLectorMercadoPago(nro: number, idLector: string) {
    return this.http.put<{ activado: boolean }>(`${this.base}/mercadopago/puestos/${nro}`, { idLector });
  }

  cobroMercadoPagoAbierto() {
    return this.http.get<CobroMercadoPagoDto | null>(`${this.base}/ventas/mercadopago/abierto`);
  }

  iniciarCobroMercadoPago(items: ItemVenta[], pagos: PagoVenta[], descuentoPorcentaje: number, cobrarAlCosto: boolean, idPedidoEspera?: number, sinOfertas = false) {
    return this.http.post<CobroMercadoPagoDto>(`${this.base}/ventas/mercadopago`, {
      items, pagos, descuentoPorcentaje, cobrarAlCosto, idPedidoEspera, sinOfertas
    });
  }

  consultarCobroMercadoPago(id: number) {
    return this.http.get<CobroMercadoPagoDto>(`${this.base}/ventas/mercadopago/${id}`);
  }

  cancelarCobroMercadoPago(id: number) {
    return this.http.post<CobroMercadoPagoDto>(`${this.base}/ventas/mercadopago/${id}/cancelar`, {});
  }

  desactivarMedioPago(id: number) {
    return this.http.delete(`${this.base}/medios-pago/${id}`);
  }

  activarMedioPago(id: number) {
    return this.http.post<MetodoPagoDto>(`${this.base}/medios-pago/${id}/activar`, {});
  }

  ventas(opts: { desde?: string; hasta?: string; medio?: string; nroCaja?: number; idCierre?: number; soloRevisar?: boolean; incluirAnuladas?: boolean; pagina?: number; tamano?: number } = {}) {
    let params = new HttpParams().set('tamano', String(opts.tamano ?? 100));
    if (opts.desde) params = params.set('desde', opts.desde);
    if (opts.hasta) params = params.set('hasta', opts.hasta);
    if (opts.medio) params = params.set('medio', opts.medio);
    if (opts.nroCaja) params = params.set('nroCaja', String(opts.nroCaja));
    if (opts.idCierre) params = params.set('idCierre', String(opts.idCierre));
    if (opts.soloRevisar) params = params.set('soloRevisar', 'true');
    if (opts.incluirAnuladas) params = params.set('incluirAnuladas', 'true');
    if (opts.pagina) params = params.set('pagina', String(opts.pagina));
    return this.http.get<{
      total: number;
      suma: number;
      pagina: number;
      tamano: number;
      items: VentaListaDto[];
    }>(`${this.base}/ventas`, { params });
  }

  marcarVentaRevisada(id: number) {
    return this.http.put<void>(`${this.base}/ventas/${id}/revisada`, {});
  }

  venta(id: number) {
    return this.http.get<VentaDetalleDto>(`${this.base}/ventas/${id}`);
  }

  anularVenta(id: number) {
    return this.http.delete(`${this.base}/ventas/${id}`);
  }

  cajas() {
    return this.http.get<{
      nroCaja: number;
      pendientesHoy: { tickets: number; total: number };
      items: CajaListaDto[];
    }>(`${this.base}/cajas`);
  }

  cajasAbiertas(fecha?: string) {
    let params = new HttpParams();
    if (fecha) params = params.set('fecha', fecha);
    return this.http.get<{ nroCaja: number; tickets: number; total: number }[]>(`${this.base}/cajas/abiertas`, { params });
  }

  consultaCajas(opts: { desde?: string; hasta?: string; quien?: string; medio?: string; pagina?: number; tamano?: number } = {}) {
    let params = new HttpParams().set('tamano', String(opts.tamano ?? 100));
    if (opts.desde) params = params.set('desde', opts.desde);
    if (opts.hasta) params = params.set('hasta', opts.hasta);
    if (opts.quien) params = params.set('quien', opts.quien);
    if (opts.medio) params = params.set('medio', opts.medio);
    if (opts.pagina) params = params.set('pagina', String(opts.pagina));
    return this.http.get<{
      total: number;
      pagina: number;
      tamano: number;
      items: CajaListaDto[];
      unificables: GrupoUnificableDto[];
    }>(`${this.base}/cajas/consulta`, { params });
  }

  unificarCajas(idsCierre: number[]) {
    return this.http.post<{
      idCierre: number;
      eliminados: number[];
      filas: { metodoPago: string; cantidadVentas: number; total: number }[];
    }>(`${this.base}/cajas/unificar`, { idsCierre });
  }

  fiscalConfiguracion() {
    return this.http.get<ConfiguracionFiscalDto>(`${this.base}/fiscal/configuracion`);
  }

  guardarFiscalConfiguracion(c: { cuit: string; puntoVenta: number; activa: boolean; facturaGlobalPorDefecto: boolean }) {
    return this.http.put<void>(`${this.base}/fiscal/configuracion`, c);
  }

  fiscalComprobantes(pagina = 1) {
    const params = new HttpParams().set('pagina', String(pagina)).set('tamano', '20');
    return this.http.get<{ total: number; items: ComprobanteFiscalDto[] }>(`${this.base}/fiscal/comprobantes`, { params });
  }

  reintentarComprobante(id: number) {
    return this.http.post<ComprobanteFiscalDto>(`${this.base}/fiscal/comprobantes/${id}/reintentar`, {});
  }

  estadoFiscalCaja(idCierre: number) {
    return this.http.get<EstadoFiscalCajaDto>(`${this.base}/cajas/${idCierre}/fiscal`);
  }

  facturarCaja(idCierre: number, modo: 'venta' | 'global') {
    return this.http.post<{ comprobantes: ComprobanteFiscalDto[]; omitidas: { idInformeVenta: number; motivo: string }[] }>(
      `${this.base}/cajas/${idCierre}/facturar`, { modo });
  }
  filtrosCajas() {
    return this.http.get<{ personas: string[]; medios: string[] }>(`${this.base}/cajas/filtros`);
  }

  cierre(idCierre: number) {
    return this.http.get<CajaDetalleDto>(`${this.base}/cajas/cierres/${idCierre}`);
  }

  /** @deprecated preferir cierre(idCierre) */
  caja(nro: number) {
    return this.cierre(nro);
  }

  puestos() {
    return this.http.get<{
      cantidad: number;
      ocupaciones: { nroCaja: number; nombreUsuario: string; idUsuario: number }[];
    }>(`${this.base}/cajas/puestos`);
  }

  elegirPuesto(nro: number) {
    return this.http.post<{ token: string; nroCaja: number; aviso?: string | null }>(
      `${this.base}/cajas/puestos/${nro}/elegir`,
      {}
    );
  }

  cantidadCajas() {
    return this.http.get<{ cantidad: number }>(`${this.base}/configuracion/cajas`);
  }

  setCantidadCajas(cantidad: number) {
    return this.http.put<{ cantidad: number }>(`${this.base}/configuracion/cajas`, { cantidad });
  }

  configuracionLocal() {
    return this.http.get<ConfiguracionLocalDto>(`${this.base}/configuracion/local`);
  }

  configuracionTicket() {
    return this.http.get<ConfiguracionTicketDto>(`${this.base}/configuracion/ticket`);
  }

  guardarConfiguracionLocal(configuracion: ConfiguracionLocalDto & { recalcularPrecios: boolean }) {
    return this.http.put<{ recalculados: number; configuracionGuardada: boolean }>(`${this.base}/configuracion/local`, configuracion);
  }

  configuracionDolares() {
    return this.http.get<{ usaPreciosDolares: boolean; cotizacionDolar: number }>(`${this.base}/configuracion/dolares`);
  }

  guardarConfiguracionDolares(usaPreciosDolares: boolean, cotizacionDolar: number) {
    return this.http.put<{ usaPreciosDolares: boolean; cotizacionDolar: number; actualizados: number }>(
      `${this.base}/configuracion/dolares`,
      { usaPreciosDolares, cotizacionDolar }
    );
  }

  configuracionTienda() {
    return this.http.get<ConfiguracionTiendaDto & { vista: VistaTienda | null; motivoCierre: 'abono' | 'gestion' | null; avisoCierre: string | null; publicados: number; conImagen: number; mercadoPago: boolean; gestion: number; terminosTiendaVigentes: boolean; logo: string | null; banner: string | null; ajusteBanner: AjusteBanner }>(`${this.base}/configuracion/tienda`);
  }

  subirLogoTienda(imagen: string) {
    return this.http.put<{ logo: string }>(`${this.base}/configuracion/tienda/logo`, { imagen });
  }

  quitarLogoTienda() {
    return this.http.delete<void>(`${this.base}/configuracion/tienda/logo`);
  }

  urlLogoTienda(alias: string, logo: string): string {
    return `${this.base}/tienda/${encodeURIComponent(alias)}/logo?v=${encodeURIComponent(logo)}`;
  }

  subirBannerTienda(imagen: string, ajuste: AjusteBanner) {
    return this.http.put<{ banner: string; ajusteBanner: AjusteBanner }>(`${this.base}/configuracion/tienda/banner`, { imagen, ajuste });
  }

  guardarAjusteBanner(ajuste: AjusteBanner) {
    return this.http.put<{ ajusteBanner: AjusteBanner }>(`${this.base}/configuracion/tienda/banner/ajuste`, { ajuste });
  }

  quitarBannerTienda() {
    return this.http.delete<void>(`${this.base}/configuracion/tienda/banner`);
  }

  urlBannerTienda(alias: string, banner: string): string {
    return `${this.base}/tienda/${encodeURIComponent(alias)}/banner?v=${encodeURIComponent(banner)}`;
  }

  guardarConfiguracionTienda(tienda: ConfiguracionTiendaDto) {
    return this.http.put<{ alias: string; estado: EstadoTienda; vista: VistaTienda | null }>(`${this.base}/configuracion/tienda`, tienda);
  }

  buscarUbicacion(q: string) {
    return this.http.get<LugarEncontradoDto[]>(`${this.base}/configuracion/tienda/ubicacion`, { params: new HttpParams().set('q', q) });
  }

  tiendasCerca(latitud: number, longitud: number, radio: number) {
    const params = new HttpParams().set('lat', latitud).set('lon', longitud).set('radio', radio);
    return this.http.get<{ hayMas: boolean; items: TiendaCercaDto[] }>(`${this.base}/tiendas`, { params });
  }

  buscarLugarTiendas(provincia: string, localidad: string, calle: string, numero: string) {
    const params = new HttpParams().set('provincia', provincia).set('localidad', localidad).set('calle', calle).set('numero', numero);
    return this.http.get<LugarEncontradoDto[]>(`${this.base}/tiendas/ubicacion`, { params });
  }

  publicarProductos(ids: number[], publicado: boolean) {
    return this.http.put<{ actualizados: number }>(`${this.base}/productos/publicados`, { ids, publicado });
  }

  destacarProductos(ids: number[], destacado: boolean) {
    return this.http.put<{ actualizados: number }>(`${this.base}/productos/destacados`, { ids, destacado });
  }

  asignarCategoriaProductos(ids: number[], idCategoria: number) {
    return this.http.put<{ actualizados: number }>(`${this.base}/productos/categoria`, { ids, idCategoria });
  }

  imagenesProducto(id: number) {
    return this.http.get<{ publicado: boolean; maximo: number; imagenes: ImagenProductoDto[] }>(`${this.base}/productos/${id}/imagenes`);
  }

  clavesProducto(id: number) {
    return this.http.get<{ claves: string[] }>(`${this.base}/productos/${id}/claves`);
  }

  guardarClavesProducto(id: number, claves: string[]) {
    return this.http.put<{ claves: string[] }>(`${this.base}/productos/${id}/claves`, { claves });
  }

  propuestaImagen(id: number) {
    return this.http.get<PropuestaImagenDto>(`${this.base}/productos/${id}/imagenes/propuesta`);
  }

  aceptarPropuestaImagen(id: number, orden: number) {
    return this.http.post<{ orden: number }>(`${this.base}/productos/${id}/imagenes/propuesta/aceptar`, { orden });
  }

  subirImagenProducto(id: number, orden: number, imagen: string, rechazada?: string) {
    return this.http.put<{ orden: number }>(`${this.base}/productos/${id}/imagenes/${orden}`, { imagen, rechazada: rechazada ?? null });
  }

  borrarImagenProducto(id: number, orden: number) {
    return this.http.delete<void>(`${this.base}/productos/${id}/imagenes/${orden}`);
  }

  urlImagenTienda(alias: string, idImagen: number): string {
    return `${this.base}/tienda/${encodeURIComponent(alias)}/imagenes/${idImagen}`;
  }

  tienda(alias: string) {
    return this.http.get<TiendaPublicaDto>(`${this.base}/tienda/${encodeURIComponent(alias)}`);
  }

  productosTienda(alias: string, opts: { q?: string; categorias?: number[]; promociones?: boolean; pagina?: number; tamano?: number; orden?: OrdenTienda; sentido?: 'asc' | 'desc' }) {
    let params = new HttpParams().set('pagina', String(opts.pagina ?? 1));
    if (opts.tamano) params = params.set('tamano', String(opts.tamano));
    if (opts.orden) params = params.set('orden', opts.orden).set('sentido', opts.sentido ?? 'asc');
    if (opts.q) params = params.set('q', opts.q);
    if (opts.categorias?.length) params = params.set('categorias', opts.categorias.join(','));
    if (opts.promociones) params = params.set('promociones', 'true');
    return this.http.get<{ total: number; pagina: number; tamano: number; items: ProductoTiendaDto[] }>(
      `${this.base}/tienda/${encodeURIComponent(alias)}/productos`,
      { params }
    );
  }

  productoTienda(alias: string, id: number) {
    return this.http.get<ProductoTiendaDto>(`${this.base}/tienda/${encodeURIComponent(alias)}/productos/${id}`);
  }

  cotizarCarritoTienda(alias: string, items: ItemCarritoTienda[], punto?: { latitud: number; longitud: number } | null) {
    return this.http.post<CotizacionTiendaDto>(`${this.base}/tienda/${encodeURIComponent(alias)}/carrito`, {
      items,
      latitud: punto?.latitud ?? null,
      longitud: punto?.longitud ?? null
    });
  }

  crearPedidoTienda(alias: string, pedido: {
    nombre: string; telefono: string; email: string; items: ItemCarritoTienda[]; medioPago: MedioPagoTienda; sitio: string;
    modalidad: string; direccionEnvio: string; latitud: number | null; longitud: number | null;
    pedidoMinimoVisto: number;
  }) {
    return this.http.post<{ numero: number; estado: string; codigo: string; urlPago: string | null } | null>(`${this.base}/tienda/${encodeURIComponent(alias)}/pedidos`, pedido);
  }

  buscarUbicacionTienda(alias: string, q: string) {
    return this.http.get<LugarEncontradoDto[]>(`${this.base}/tienda/${encodeURIComponent(alias)}/ubicacion`, { params: new HttpParams().set('q', q) });
  }

  pedidoTienda(alias: string, codigo: string) {
    return this.http.get<PedidoTiendaDto>(`${this.base}/tienda/${encodeURIComponent(alias)}/pedidos/${encodeURIComponent(codigo)}`);
  }

  cancelarPedidoTienda(alias: string, codigo: string) {
    return this.http.post<{ estado: string }>(`${this.base}/tienda/${encodeURIComponent(alias)}/pedidos/${encodeURIComponent(codigo)}/cancelar`, {});
  }

  pedidosPanel(estado: string, pagina: number) {
    const params = new HttpParams().set('estado', estado).set('pagina', String(pagina));
    return this.http.get<{ total: number; pagina: number; tamano: number; minutosPreparacion: number; items: PedidoPanelListaDto[] }>(`${this.base}/pedidos-tienda`, { params });
  }

  pedidoPanel(id: number) {
    return this.http.get<PedidoPanelDto>(`${this.base}/pedidos-tienda/${id}`);
  }

  avanzarPedidoPanel(id: number, estado: EstadoPedidoTienda) {
    return this.http.post<PedidoPanelDto>(`${this.base}/pedidos-tienda/${id}/estado`, { estado });
  }

  entregarPedidoPanel(id: number, idMetodoPago: number) {
    return this.http.post<PedidoPanelDto>(`${this.base}/pedidos-tienda/${id}/entregar`, { idMetodoPago });
  }

  cancelarPedidoPanel(id: number) {
    return this.http.post<PedidoPanelDto>(`${this.base}/pedidos-tienda/${id}/cancelar`, {});
  }

  reembolsarPedidoPanel(id: number) {
    return this.http.post<PedidoPanelDto>(`${this.base}/pedidos-tienda/${id}/reembolsar`, {});
  }

  confirmarTransferenciaPanel(id: number) {
    return this.http.post<PedidoPanelDto>(`${this.base}/pedidos-tienda/${id}/confirmar-transferencia`, {});
  }

  devolverTransferenciaPanel(id: number) {
    return this.http.post<PedidoPanelDto>(`${this.base}/pedidos-tienda/${id}/devolver-transferencia`, {});
  }

  contadorAvisos() {
    return this.http.get<ContadorAvisosDto>(`${this.base}/avisos/contador`);
  }

  avisos() {
    return this.http.get<AvisoDto[]>(`${this.base}/avisos`);
  }

  marcarAvisoLeido(id: number) {
    return this.http.post<void>(`${this.base}/avisos/${id}/leido`, {});
  }

  marcarAvisosLeidos() {
    return this.http.post<void>(`${this.base}/avisos/leidos`, {});
  }

  preferenciasAviso() {
    return this.http.get<PreferenciasAvisoDto>(`${this.base}/avisos/preferencias`);
  }

  guardarPreferenciasAviso(p: { sonido: boolean; pushNuevos: boolean; pushCancelados: boolean }) {
    return this.http.put<void>(`${this.base}/avisos/preferencias`, p);
  }

  suscribirPush(s: SuscripcionPushDto) {
    return this.http.post<void>(`${this.base}/avisos/push`, s);
  }

  desuscribirPush(s: SuscripcionPushDto) {
    return this.http.post<void>(`${this.base}/avisos/push/baja`, s);
  }

  aperturaActual() {
    return this.http.get<{
      abierta: boolean;
      nroCaja: number;
      apertura: AperturaCajaDto | null;
      ultimoCierre: FondoCajaLineaDto[];
    }>(`${this.base}/cajas/apertura/actual`);
  }

  abrirCaja(lineas: { idMetodoPago: number; importe: number }[]) {
    return this.http.post<AperturaCajaDto>(`${this.base}/cajas/apertura`, { lineas });
  }

  cerrarCaja(
    fecha?: string,
    desglose: 'medio' | 'usuario' = 'medio',
    todas = false,
    fondos?: { nroCaja: number; lineas: { idMetodoPago: number; importe: number }[] }[]
  ) {
    return this.http.post<{
      idCierre: number;
      nroCaja: number;
      filas: { metodoPago: string; cantidadVentas: number; total: number }[];
    }>(`${this.base}/cajas/cerrar`, {
      ...(fecha ? { fecha } : {}),
      desglose,
      todas,
      ...(fondos ? { fondos } : {})
    });
  }

  grupos() {
    return this.http.get<GrupoListaDto[]>(`${this.base}/grupos`);
  }

  grupo(id: number) {
    return this.http.get<GrupoDetalleDto>(`${this.base}/grupos/${id}`);
  }

  crearGrupo(body: { nombreGrupo: string; costo: number; precioGrupo: number; ganancia?: number; gananciaIndividual?: boolean; idCategoria?: number }) {
    return this.http.post<GrupoListaDto>(`${this.base}/grupos`, body);
  }

  editarGrupo(id: number, body: { nombreGrupo: string; costo: number; precioGrupo: number; ganancia?: number; gananciaIndividual?: boolean; idCategoria?: number }) {
    return this.http.put<GrupoListaDto>(`${this.base}/grupos/${id}`, body);
  }

  categorias() {
    return this.http.get<CategoriaDto[]>(`${this.base}/categorias`);
  }

  plantillasCategoria() {
    return this.http.get<PlantillaCategoriaDto[]>(`${this.base}/categorias/plantillas`);
  }

  aplicarPlantillaCategoria(clave: string) {
    return this.http.post<{ creadas: number; clave: string; titulo: string }>(`${this.base}/categorias/plantilla`, { clave });
  }

  crearCategoria(nombre: string, idPadre?: number | null) {
    return this.http.post<CategoriaDto>(`${this.base}/categorias`, { nombre, idPadre: idPadre || null });
  }

  editarCategoria(id: number, nombre: string) {
    return this.http.put<{ id: number; nombre: string }>(`${this.base}/categorias/${id}`, { nombre });
  }

  eliminarCategoria(id: number) {
    return this.http.delete(`${this.base}/categorias/${id}`);
  }

  eliminarGrupo(id: number) {
    return this.http.delete(`${this.base}/grupos/${id}`);
  }

  miembrosGrupo(id: number, idsProducto: number[]) {
    return this.http.put<{ idGrupoProducto: number; cantidad: number }>(`${this.base}/grupos/${id}/miembros`, {
      idsProducto
    });
  }

  generarCarteles(idsProducto: number[], tamano: TamanoCartel) {
    return this.http.post<CartelesDto>(`${this.base}/carteles`, { idsProducto, tamano });
  }

  plantillasCartel() {
    return this.http.get<PlantillasCartelDto>(`${this.base}/carteles/plantillas`);
  }

  subirPlantillaCartel(tamano: TamanoCartel, imagen: string) {
    return this.http.put<{ tamano: TamanoCartel; plantilla: string }>(`${this.base}/carteles/plantillas/${tamano}`, { imagen });
  }

  quitarPlantillaCartel(tamano: TamanoCartel) {
    return this.http.delete(`${this.base}/carteles/plantillas/${tamano}`);
  }

  estadisticas(params?: { idLocal?: number; todos?: boolean; desde?: string; hasta?: string; mes?: string }) {
    let p = new HttpParams();
    if (params?.idLocal) p = p.set('idLocal', params.idLocal);
    if (params?.todos) p = p.set('todos', 'true');
    if (params?.desde) p = p.set('desde', params.desde);
    if (params?.hasta) p = p.set('hasta', params.hasta);
    if (params?.mes) p = p.set('mes', params.mes);
    return this.http.get<EstadisticasRespuestaDto>(`${this.base}/estadisticas`, { params: p });
  }

  proveedores() {
    return this.http.get<ProveedorListaDto[]>(`${this.base}/proveedores`);
  }

  proveedor(id: number) {
    return this.http.get<ProveedorFichaDto>(`${this.base}/proveedores/${id}`);
  }

  crearProveedor(body: ProveedorFormDto) {
    return this.http.post<ProveedorListaDto>(`${this.base}/proveedores`, body);
  }

  editarProveedor(id: number, body: ProveedorFormDto) {
    return this.http.put<ProveedorListaDto>(`${this.base}/proveedores/${id}`, body);
  }

  eliminarProveedor(id: number) {
    return this.http.delete<{ desactivado: boolean }>(`${this.base}/proveedores/${id}`);
  }

  activarProveedor(id: number) {
    return this.http.post<ProveedorListaDto>(`${this.base}/proveedores/${id}/activar`, {});
  }

  plantillaProveedor() {
    return this.http.get(`${this.base}/proveedores/plantilla`, { responseType: 'blob' });
  }

  revisarCatalogo(id: number, archivo: string) {
    return this.http.post<RevisionCatalogoDto>(`${this.base}/proveedores/${id}/catalogo/revisar`, { archivo });
  }

  confirmarCatalogo(id: number, filas: FilaCatalogoDto[]) {
    return this.http.post<{ creados: number; actualizados: number; invalidas: FilaInvalidaDto[] }>(
      `${this.base}/proveedores/${id}/catalogo/confirmar`,
      { filas }
    );
  }

  crearOrdenCompra(id: number, lineas: { idProducto: number; cantidad: number; nombrePack: string; unidadesPack: number }[]) {
    return this.http.post<OrdenGeneradaDto>(`${this.base}/proveedores/${id}/ordenes`, { lineas });
  }

  productosProveedor(id: number, q: string, pagina = 1) {
    let params = new HttpParams().set('pagina', pagina).set('tamano', 20);
    if (q) params = params.set('q', q);
    return this.http.get<{ total: number; pagina: number; tamano: number; items: ProductoProveedorDto[] }>(
      `${this.base}/proveedores/${id}/productos`,
      { params }
    );
  }

  fijarPackProveedor(id: number, idProducto: number, nombrePack: string, unidadesPack: number) {
    return this.http.put(`${this.base}/proveedores/${id}/productos/${idProducto}`, { nombrePack, unidadesPack });
  }

  desvincularProducto(id: number, idProducto: number) {
    return this.http.delete(`${this.base}/proveedores/${id}/productos/${idProducto}`);
  }

  excelOrdenCompra(id: number) {
    return this.http.get(`${this.base}/ordenes-compra/${id}/excel`, { responseType: 'blob' });
  }

  ordenesProveedor(id: number, pagina = 1) {
    const params = new HttpParams().set('pagina', pagina).set('tamano', 20);
    return this.http.get<{ total: number; pagina: number; tamano: number; items: OrdenResumenDto[] }>(
      `${this.base}/proveedores/${id}/ordenes`,
      { params }
    );
  }

  ordenCompra(id: number) {
    return this.http.get<{ orden: OrdenCompraDto; nombreProveedor: string }>(`${this.base}/ordenes-compra/${id}`);
  }

  recibirOrden(id: number, lineas: { idLinea: number; cantidad: number }[]) {
    return this.http.post<{ orden: OrdenCompraDto; productosActualizados: number; lineasSinProducto: number; lineasIndumentaria: number }>(
      `${this.base}/ordenes-compra/${id}/recibir`,
      { lineas }
    );
  }
}

export interface OrdenResumenDto {
  id: number;
  fecha: string;
  nombreUsuario: string;
  cantidadLineas: number;
  recibida: boolean;
  fechaRecepcion: string | null;
  nombreUsuarioRecepcion: string;
}

export interface ProveedorFormDto {
  nombre: string;
  tipoProductos: string;
  telefono: string;
}

export interface ProveedorListaDto extends ProveedorFormDto {
  id: number;
  activo: boolean;
  cantidadProductos?: number;
  ultimaOrden?: string | null;
}

export interface LineaOrdenCompraDto {
  id?: number;
  idProducto: number;
  nombre: string;
  cantidad: number;
  cantidadRecibida?: number | null;
  nombrePack: string;
  unidadesPack: number;
  descripcion?: string;
}

export interface ProductoProveedorDto {
  idProducto: number;
  nombre: string;
  stock: number;
  nombrePack: string;
  unidadesPack: number;
}

export interface OrdenCompraDto {
  id: number;
  idProveedor: number;
  fecha: string;
  nombreUsuario: string;
  recibida: boolean;
  fechaRecepcion: string | null;
  nombreUsuarioRecepcion: string;
  lineas: LineaOrdenCompraDto[];
}

export interface ProveedorFichaDto extends ProveedorFormDto {
  id: number;
  activo: boolean;
  urlContacto: string | null;
  cantidadProductos: number;
  ultimaOrden: OrdenCompraDto | null;
}

export interface OrdenGeneradaDto {
  orden: OrdenCompraDto;
  nombreLocal: string;
  textoWhatsApp: string;
  urlWhatsApp: string | null;
}

export interface FilaCatalogoDto {
  fila: number;
  codigo: string;
  nombre: string;
  costo: number | null;
  cantidad: number | null;
}

export interface FilaRevisadaDto {
  fila: number;
  codigo: string;
  nombre: string;
  costo: number;
  cantidad: number;
  accion: 'crear' | 'actualizar';
  precio: number;
  aviso: string;
}

export interface FilaInvalidaDto {
  fila: number;
  codigo: string;
  motivo: string;
}

export interface RevisionCatalogoDto {
  filas: FilaCatalogoDto[];
  validas: FilaRevisadaDto[];
  invalidas: FilaInvalidaDto[];
}

export interface CategoriaDto {
  id: number;
  nombre: string;
  idPadre: number | null;
  cantidadProductos: number;
  cantidadGrupos: number;
  cantidadHijos: number;
}

export interface PlantillaCategoriaDto {
  clave: string;
  titulo: string;
  descripcion: string;
  raices: { nombre: string; hijos: string[] }[];
}

export interface GrupoListaDto {
  idGrupoProducto: number;
  nombreGrupo: string;
  costo: number;
  precioGrupo: number;
  idCategoria: number | null;
  cantidad: number;
}

export interface GrupoDetalleDto {
  idGrupoProducto: number;
  nombreGrupo: string;
  costo: number;
  precioGrupo: number;
  idCategoria: number | null;
  miembros: { id: number; codigo: string; nombre: string; costo: number; precio: number }[];
}

export interface VentaListaDto {
  idInformeVenta: number;
  fecha: string;
  total: number;
  metodoPago: string;
  descuento: number;
  precioCosto: string;
  nroCaja?: number | null;
  esTiendaOnline?: boolean;
  idCierre?: number | null;
  stockEnConflicto?: boolean;
  notaRevision?: string | null;
  anulada?: boolean;
  fechaAnulacion?: string | null;
  usuarioAnulacion?: string;
}

export interface VentaDetalleDto {
  idInformeVenta: number;
  fecha: string;
  total: number;
  subtotal: number;
  metodoPago: string;
  descuento: number;
  precioCosto: string;
  nroCaja?: number | null;
  esTiendaOnline?: boolean;
  idCierre?: number | null;
  stockEnConflicto?: boolean;
  notaRevision?: string | null;
  pagos: { idMetodoPago: number; descripcionMetodoPago: string; importe: number }[];
  items: {
    idInformeVentaDetalle: number;
    idProducto?: number | null;
    codigo: string;
    nombre: string;
    cantidad: number;
    precio: number;
    costo?: number | null;
    subTotal: number;
    descripcionOferta?: string;
  }[];
  ticket?: TicketDto | null;
}

export interface AhorroTicketDto {
  descripcion: string;
  importe: number;
}

export interface LineaTicketDto {
  nombre: string;
  cantidad: number;
  precio: number;
  subTotal: number;
  ahorro: AhorroTicketDto | null;
  nota: string;
  recargoPorcentaje?: number;
}

export interface TicketDto {
  fecha: string;
  nroCaja: number | null;
  lineas: LineaTicketDto[];
  ahorros: AhorroTicketDto[];
  total: number;
  medios: { descripcion: string; importe: number }[];
  items: number;
}

export interface CajaListaDto {
  idCierre: number;
  nroCaja: number;
  fecha: string;
  nombreCierre: string;
  total: number;
  cantidadVentas: number;
}

export interface GrupoUnificableDto {
  nroCaja: number;
  nombreCierre: string;
  dia: string;
  idsCierre: number[];
}

export interface FondoCajaLineaDto {
  idMetodoPago: number;
  descripcionMetodoPago: string;
  importe: number;
}

export interface AperturaCajaDto {
  id?: number;
  fecha: string;
  nombreUsuario: string;
  lineas: FondoCajaLineaDto[];
}

export interface CajaDetalleDto {
  idCierre?: number;
  nroCaja: number;
  fecha: string;
  nombreCierre: string;
  tipoDesglose?: string;
  filas: { metodoPago: string; cantidadVentas: number; total: number }[];
  apertura?: AperturaCajaDto | null;
  fondoCierre?: FondoCajaLineaDto[];
}

export type TamanoCartel = 'grande' | 'chico';

export interface CartelDto {
  codigo: string;
  nombre: string;
  precio: number;
}

export interface CartelesDto {
  tamano: TamanoCartel;
  nombreLocal: string;
  plantilla: string | null;
  hojas: CartelDto[][];
}

export interface PlantillasCartelDto {
  grande: string | null;
  chico: string | null;
}

export interface ItemTopProductoDto {
  idProducto?: number | null;
  codigo: string;
  nombre: string;
  cantidad: number;
  total: number;
  esSector: boolean;
}

export interface ItemVentaDelDiaDto {
  codigo: string;
  nombre: string;
  cantidadVentas: number;
  stockRestante?: number | null;
  stockBajo: boolean;
  esSector: boolean;
  esGenerico: boolean;
}

export interface ItemMixPagoDto {
  descripcion: string;
  total: number;
  porcentaje: number;
  cantidadOperaciones: number;
}

export interface ItemVentaGrupoDto {
  nombreGrupo: string;
  cantidad: number;
  total: number;
  porcentaje: number;
}

export interface ItemComparacionLocalDto {
  idLocal: number;
  nombreLocal: string;
  totalVendido: number;
  cantidadTickets: number;
  ticketPromedio: number;
}

export interface ItemStockBajoDto {
  idProducto: number;
  idLocal: number;
  nombreLocal: string;
  codigo: string;
  nombre: string;
  cantidad: number;
  umbral: number;
}

export interface ItemVentaPerdidaDto {
  codigo: string;
  nombre: string;
  cantidad: number;
  cobrado: number;
  perdida: number;
  esSector: boolean;
}

export interface ResumenEstadisticasDto {
  totalVendido: number;
  cantidadTickets: number;
  ticketPromedio: number;
  totalMostrador: number;
  ticketsMostrador: number;
  totalTiendaOnline: number;
  ticketsTiendaOnline: number;
  margenEstimado: number;
  porcentajeMargen: number;
  gananciaDelDia: number;
  masVendidoUnidades?: ItemTopProductoDto | null;
  masVendidoDinero?: ItemTopProductoDto | null;
  topPorUnidades: ItemTopProductoDto[];
  topPorDinero: ItemTopProductoDto[];
  mixMediosPago: ItemMixPagoDto[];
  ventasPorGrupo: ItemVentaGrupoDto[];
  comparativaSucursales: ItemComparacionLocalDto[];
  stockBajo: ItemStockBajoDto[];
  ventasDelDia: ItemVentaDelDiaDto[];
  vendidosAPerdida: ItemVentaPerdidaDto[];
}

export interface EstadisticasRespuestaDto {
  resumen: ResumenEstadisticasDto;
  periodo: {
    desde?: string;
    hasta?: string;
    hoy?: string;
  };
  locales: { idLocal: number; nombre: string }[];
  deuda?: DeudaDto;
}

export interface DeudaDto {
  total: number;
  porCliente: { idCliente: number; nombre: string; saldo: number; cuentas: number }[];
}

export interface ClienteDto {
  id: number;
  nombre: string;
  telefono: string;
}

export interface CuentaListaDto {
  id: number;
  idCliente: number;
  cliente: string;
  telefono: string;
  fecha: string;
  importe: number;
  saldo: number;
  estado: 'abierta' | 'pagada' | 'incobrable';
  nombreUsuario: string;
}

export interface CuentaDto extends CuentaListaDto {
  nroCaja: number;
  fechaIncobrable: string | null;
  usuarioIncobrable: string;
  lineas: { id: number; idProducto: number | null; codigo: string; nombre: string; cantidad: number; precio: number; subTotal: number; descripcionOferta: string }[];
  pagos: { id: number; fecha: string; importe: number; idInformeVenta: number | null }[];
  ticket?: TicketDto | null;
}

export interface ConfiguracionFiscalDto {
  cuit: string;
  puntoVenta: number;
  activa: boolean;
  facturaGlobalPorDefecto: boolean;
  arcaDisponible: boolean;
  ambiente: string;
  tope: number;
}

export interface ComprobanteFiscalDto {
  id: number;
  tipo: string;
  alcance: string;
  estado: string;
  puntoVenta: number;
  numero: number;
  importe: number;
  cae: string;
  vencimientoCae: string | null;
  fecha: string;
  idCierre: number | null;
  nroCaja: number;
  observacion: string;
  cantidadVentas: number;
}

export interface EstadoFiscalCajaDto {
  ventas: number;
  facturadas: number;
  sinFacturar: number;
  totalSinFacturar: number;
  comprobantes: ComprobanteFiscalDto[];
}
