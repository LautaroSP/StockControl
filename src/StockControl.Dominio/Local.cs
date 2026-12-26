namespace StockControl.Dominio;

public class Local
{
    public int IdLocal { get; set; }
    public string Nombre { get; set; } = "";
    public bool Activo { get; set; } = true;
    /// <summary>El dueño guardó Configuración del local al menos una vez. Los locales ya existentes nacen en verdadero.</summary>
    public bool ConfiguracionGuardada { get; set; }
    public string EstadoAbono { get; set; } = "al_dia";
    public DateTimeOffset? Vence { get; set; }
    public string? IdSuscripcionMp { get; set; }
    public string EstadoSuscripcion { get; set; } = "";
    public string? AliasTienda { get; set; }
    /// <summary>Sale en /tiendas. Sin tildar, la URL propia sigue andando.</summary>
    public bool AparecerEnTiendas { get; set; } = true;
    /// <summary>Botones, chips, enlaces y precio de la tienda. Null: verde de TiendaCaja.</summary>
    public string? ColorMarca { get; set; }
    /// <summary>Fondo de la página de la tienda. Null: crema de TiendaCaja.</summary>
    public string? ColorFondo { get; set; }
    /// <summary>Fondo de la ficha de producto. Null: crema clara. El texto de la ficha contrasta con este color.</summary>
    public string? ColorFicha { get; set; }
    /// <summary>Si es true y el local eligió paleta propia, la tienda pública desactiva el modo oscuro.</summary>
    public bool SoloPaletaTienda { get; set; } = true;
    /// <summary>Si es true, el local puede cargar productos en USD y actualizar sus precios con la cotización del día.</summary>
    public bool UsaPreciosDolares { get; set; }
    public decimal CotizacionDolar { get; set; }
    /// <summary>Archivo del logo, ya achicado. Null: la ficha de datos no muestra logo.</summary>
    public string? LogoTienda { get; set; }
    /// <summary>Archivo del banner de punta a punta. Null: la tienda no muestra banner.</summary>
    public string? BannerTienda { get; set; }
    /// <summary>estirado, centrado, izquierda o derecha. Ver ServicioBannerTienda.</summary>
    public string AjusteBanner { get; set; } = ServicioBannerTienda.Centrado;
    public string EstadoTienda { get; set; } = ServicioTienda.Inactiva;
    public string Direccion { get; set; } = "";
    public string Horario { get; set; } = "";
    public string WhatsApp { get; set; } = "";
    /// <summary>Mail de contacto de la tienda. Vacío: no se muestra.</summary>
    public string Correo { get; set; } = "";
    /// <summary>Usuario o link de Instagram. Vacío: no se muestra.</summary>
    public string Instagram { get; set; } = "";
    public bool HaceEnvios { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    /// <summary>Pesos por kilómetro. Null si el envío es gratis siempre o no está configurado.</summary>
    public decimal? PrecioEnvioKm { get; set; }
    public decimal? EnvioMinimo { get; set; }
    /// <summary>Kilómetros. Null: sin tope.</summary>
    public decimal? RadioEnvioKm { get; set; }
    /// <summary>Subtotal de productos desde el cual el envío sale gratis.</summary>
    public decimal? EnvioGratisDesde { get; set; }
    public bool EnvioGratisSiempre { get; set; }
    /// <summary>Si es falso, el débito no suma otro mes. Un pago nuevo lo vuelve a prender.</summary>
    public bool Renueva { get; set; } = true;
    /// <summary>Lo marca el admin: los pedidos de la tienda no pagan gestión.</summary>
    public bool ExentoGestion { get; set; }
    /// <summary>Pesos de gestión por pedido. Lo fija el admin; por defecto ServicioGestionTienda.ImportePorDefecto.</summary>
    public decimal ImporteGestion { get; set; } = ServicioGestionTienda.ImportePorDefecto;
    /// <summary>Lo elige el dueño: la gestión se suma al total del comprador o sale de lo que cobra el local.</summary>
    public bool GestionACargoComprador { get; set; }
    /// <summary>Pesos enteros del pedido online. 0: no hay mínimo. Se compara con el subtotal de productos.</summary>
    public int PedidoMinimo { get; set; }
    /// <summary>Minutos estimados de preparación. 0: no se muestra al comprador ni se precarga en el panel.</summary>
    public int MinutosPreparacion { get; set; }
    /// <summary>chips = pocas categorías; menu = lateral con subcategorías (estilo Mercado Libre).</summary>
    public string FiltroCategoriasTienda { get; set; } = ServicioTienda.FiltroChips;
    /// <summary>Versión de los términos de la tienda online aceptados por el dueño.</summary>
    public string VersionTerminosTienda { get; set; } = "";
    public DateTimeOffset? AceptoTerminosTiendaEn { get; set; }
    /// <summary>CBU o CVU para la transferencia del comprador. Con el alias alcanza uno de los dos.</summary>
    public string CbuTienda { get; set; } = "";
    public string AliasCbuTienda { get; set; } = "";
    public string TitularTienda { get; set; } = "";
    /// <summary>Horas que tiene el local para confirmar la transferencia. Null: sin vencimiento.</summary>
    public int? PlazoTransferenciaHoras { get; set; } = ServicioTransferenciaTienda.PlazoInicialHoras;
    /// <summary>Políticas de devolución o cambio del local. Vacío: el pie no muestra el link.</summary>
    public string PoliticasDevolucion { get; set; } = "";
    /// <summary>Mensaje de la franja de arriba de la tienda. Vacío: no hay barra.</summary>
    public string MensajeBarraTienda { get; set; } = "";
    /// <summary>Fondo de la barra de aviso. Null: el color de los botones.</summary>
    public string? ColorBarraTienda { get; set; }
    /// <summary>Dominio propio de la tienda sin www ni protocolo (ej. sutienda.com.ar). Null: sin dominio propio.</summary>
    public string? DominioTienda { get; set; }
    /// <summary>True cuando el DNS del dominio ya apunta a la IP del servidor.</summary>
    public bool DominioTiendaVerificado { get; set; }
    /// <summary>Lo habilita el superusuario en Admin › Locales (extra pago).</summary>
    public bool DominioPropioHabilitado { get; set; }
    /// <summary>ID numérico del píxel de Meta. Vacío: no se carga.</summary>
    public string MetaPixelId { get; set; } = "";
    /// <summary>ID de medición de Google Analytics 4 (G-XXXXXXXXXX). Vacío: no se carga.</summary>
    public string GoogleAnalyticsId { get; set; } = "";
    /// <summary>Copia de un local de ejemplo. No entra en /tiendas, el sitemap ni el total del admin.</summary>
    public bool EsDemo { get; set; }
    /// <summary>Cuándo deja de servir la copia demo. Null si no es demo.</summary>
    public DateTimeOffset? VenceDemo { get; set; }
    /// <summary>IP que pidió la copia. Vacío si no es demo.</summary>
    public string IpDemo { get; set; } = "";
}
