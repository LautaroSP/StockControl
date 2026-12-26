using Microsoft.EntityFrameworkCore;
using StockControl.Dominio;

namespace StockControl.Api.Datos;

public class AppDbContext : DbContext
{
    private readonly SesionActual _sesion;

    public AppDbContext(DbContextOptions<AppDbContext> options, SesionActual sesion)
        : base(options)
    {
        _sesion = sesion;
    }

    public DbSet<Local> Locales => Set<Local>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioLocal> UsuarioLocales => Set<UsuarioLocal>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<TalleProducto> TallesProducto => Set<TalleProducto>();
    public DbSet<GrupoProductos> GrupoProductos => Set<GrupoProductos>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<MetodoPago> MetodosPago => Set<MetodoPago>();
    public DbSet<PagoVenta> PagosVenta => Set<PagoVenta>();
    public DbSet<InformeVenta> InformeVenta => Set<InformeVenta>();
    public DbSet<InformeVentaDetalle> InformeVentaDetalle => Set<InformeVentaDetalle>();
    public DbSet<Caja> Cajas => Set<Caja>();
    public DbSet<OcupacionCaja> OcupacionesCaja => Set<OcupacionCaja>();
    public DbSet<Configuracion> Configuracion => Set<Configuracion>();
    public DbSet<PlantillaCartel> PlantillasCartel => Set<PlantillaCartel>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<OrdenCompra> OrdenesCompra => Set<OrdenCompra>();
    public DbSet<OrdenCompraLinea> OrdenesCompraLineas => Set<OrdenCompraLinea>();
    public DbSet<Abono> Abonos => Set<Abono>();
    public DbSet<PlanAbono> PlanesAbono => Set<PlanAbono>();
    public DbSet<CambioPrecio> CambiosPrecio => Set<CambioPrecio>();
    public DbSet<PrecioPactado> PreciosPactados => Set<PrecioPactado>();
    public DbSet<LecturaCambioPrecio> LecturasCambioPrecio => Set<LecturaCambioPrecio>();
    public DbSet<CorteServicio> CortesServicio => Set<CorteServicio>();
    public DbSet<DescuentoAbono> DescuentosAbono => Set<DescuentoAbono>();
    public DbSet<Ajuste> Ajustes => Set<Ajuste>();
    public DbSet<MensajeContacto> MensajesContacto => Set<MensajeContacto>();
    public DbSet<Arrepentimiento> Arrepentimientos => Set<Arrepentimiento>();
    public DbSet<CuentaMercadoPago> CuentasMercadoPago => Set<CuentaMercadoPago>();
    public DbSet<UsoConexionMercadoPago> UsosConexionMercadoPago => Set<UsoConexionMercadoPago>();
    public DbSet<PuestoMercadoPago> PuestosMercadoPago => Set<PuestoMercadoPago>();
    public DbSet<CobroMercadoPago> CobrosMercadoPago => Set<CobroMercadoPago>();
    public DbSet<PedidoEspera> PedidosEspera => Set<PedidoEspera>();
    public DbSet<LineaPedidoEspera> LineasPedidoEspera => Set<LineaPedidoEspera>();
    public DbSet<Oferta> Ofertas => Set<Oferta>();
    public DbSet<ProductoProveedor> ProductosProveedor => Set<ProductoProveedor>();
    public DbSet<OfertaCombo> OfertasCombo => Set<OfertaCombo>();
    public DbSet<LineaOfertaCombo> LineasOfertaCombo => Set<LineaOfertaCombo>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<CuentaPendiente> CuentasPendientes => Set<CuentaPendiente>();
    public DbSet<LineaCuenta> LineasCuenta => Set<LineaCuenta>();
    public DbSet<PagoCuenta> PagosCuenta => Set<PagoCuenta>();
    public DbSet<ImagenProducto> ImagenesProducto => Set<ImagenProducto>();
    public DbSet<ImagenRechazada> ImagenesRechazadas => Set<ImagenRechazada>();
    public DbSet<PedidoTienda> PedidosTienda => Set<PedidoTienda>();
    public DbSet<GestionTienda> GestionesTienda => Set<GestionTienda>();
    public DbSet<LineaPedidoTienda> LineasPedidoTienda => Set<LineaPedidoTienda>();
    public DbSet<Aviso> Avisos => Set<Aviso>();
    public DbSet<PreferenciaAviso> PreferenciasAviso => Set<PreferenciaAviso>();
    public DbSet<SuscripcionPush> SuscripcionesPush => Set<SuscripcionPush>();
    public DbSet<AumentoHistorial> AumentosHistorial => Set<AumentoHistorial>();
    public DbSet<AumentoHistorialItem> AumentosHistorialItems => Set<AumentoHistorialItem>();
    public DbSet<ConfiguracionFiscal> ConfiguracionesFiscales => Set<ConfiguracionFiscal>();
    public DbSet<ComprobanteFiscal> ComprobantesFiscales => Set<ComprobanteFiscal>();
    public DbSet<ComprobanteFiscalVenta> ComprobantesFiscalesVentas => Set<ComprobanteFiscalVenta>();
    public DbSet<AperturaCaja> AperturasCaja => Set<AperturaCaja>();
    public DbSet<FondoCajaLinea> FondosCajaLineas => Set<FondoCajaLinea>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Local>(e =>
        {
            e.ToTable("Locales");
            e.HasKey(x => x.IdLocal);
            e.Property(x => x.IdLocal).UseIdentityByDefaultColumn();
            e.Property(x => x.Nombre).HasMaxLength(200);
            e.Property(x => x.Activo).HasDefaultValue(true);
            e.Property(x => x.ConfiguracionGuardada).HasDefaultValue(false);
            e.Property(x => x.EstadoAbono).HasMaxLength(40);
            e.Property(x => x.IdSuscripcionMp).HasMaxLength(64);
            e.HasIndex(x => x.IdSuscripcionMp).IsUnique().HasFilter("\"IdSuscripcionMp\" IS NOT NULL");
            e.Property(x => x.EstadoSuscripcion).HasMaxLength(20).HasDefaultValue("");
            e.Property(x => x.AliasTienda).HasMaxLength(ServicioTienda.LargoMaximoAlias);
            e.Property(x => x.AparecerEnTiendas).HasDefaultValue(true);
            e.Property(x => x.ColorMarca).HasMaxLength(ServicioPaletaTienda.Largo);
            e.Property(x => x.ColorFondo).HasMaxLength(ServicioPaletaTienda.Largo);
            e.Property(x => x.ColorFicha).HasMaxLength(ServicioPaletaTienda.Largo);
            e.Property(x => x.SoloPaletaTienda).HasDefaultValue(true);
            e.Property(x => x.UsaPreciosDolares).HasDefaultValue(false);
            e.Property(x => x.CotizacionDolar).HasPrecision(14, 2).HasDefaultValue(0m);
            e.Property(x => x.LogoTienda).HasMaxLength(ServicioImagenesTienda.LargoMaximoArchivo);
            e.Property(x => x.BannerTienda).HasMaxLength(ServicioImagenesTienda.LargoMaximoArchivo);
            e.Property(x => x.AjusteBanner).HasMaxLength(20).HasDefaultValue(ServicioBannerTienda.Centrado);
            e.HasIndex(x => x.AliasTienda).IsUnique().HasFilter("\"AliasTienda\" IS NOT NULL");
            e.Property(x => x.EstadoTienda).HasMaxLength(20).HasDefaultValue(ServicioTienda.Inactiva);
            e.Property(x => x.Direccion).HasMaxLength(ServicioTienda.LargoMaximoDato).HasDefaultValue("");
            e.Property(x => x.Horario).HasMaxLength(ServicioTienda.LargoMaximoDato).HasDefaultValue("");
            e.Property(x => x.WhatsApp).HasMaxLength(20).HasDefaultValue("");
            e.Property(x => x.Correo).HasMaxLength(ServicioTienda.LargoMaximoCorreo).HasDefaultValue("");
            e.Property(x => x.Instagram).HasMaxLength(ServicioTienda.LargoMaximoInstagram).HasDefaultValue("");
            e.Property(x => x.Latitud).HasPrecision(9, 6);
            e.Property(x => x.Longitud).HasPrecision(9, 6);
            e.Property(x => x.PrecioEnvioKm).HasPrecision(14, 2);
            e.Property(x => x.EnvioMinimo).HasPrecision(14, 2);
            e.Property(x => x.RadioEnvioKm).HasPrecision(6, 2);
            e.Property(x => x.EnvioGratisDesde).HasPrecision(14, 2);
            e.Property(x => x.EnvioGratisSiempre).HasDefaultValue(false);
            e.Property(x => x.Renueva).HasDefaultValue(true);
            e.Property(x => x.ImporteGestion).HasPrecision(14, 2).HasDefaultValue(ServicioGestionTienda.ImportePorDefecto);
            e.Property(x => x.PedidoMinimo).HasDefaultValue(0);
            e.Property(x => x.MinutosPreparacion).HasDefaultValue(0);
            e.Property(x => x.PoliticasDevolucion).HasMaxLength(ServicioPoliticasDevolucion.LargoMaximo).HasDefaultValue("");
            e.Property(x => x.MensajeBarraTienda).HasMaxLength(ServicioBarraAvisoTienda.LargoMaximo).HasDefaultValue("");
            e.Property(x => x.ColorBarraTienda).HasMaxLength(ServicioPaletaTienda.Largo);
            e.Property(x => x.DominioTienda).HasMaxLength(ServicioDominioTienda.LargoMaximoDominio);
            e.HasIndex(x => x.DominioTienda).IsUnique().HasFilter("\"DominioTienda\" IS NOT NULL");
            e.Property(x => x.DominioTiendaVerificado).HasDefaultValue(false);
            e.Property(x => x.DominioPropioHabilitado).HasDefaultValue(false);
            e.Property(x => x.MetaPixelId).HasMaxLength(ServicioDominioTienda.LargoMaximoId).HasDefaultValue("");
            e.Property(x => x.GoogleAnalyticsId).HasMaxLength(ServicioDominioTienda.LargoMaximoId).HasDefaultValue("");
            e.Property(x => x.EsDemo).HasDefaultValue(false);
            e.Property(x => x.IpDemo).HasMaxLength(45).HasDefaultValue("");
            e.HasIndex(x => new { x.EsDemo, x.VenceDemo }).HasFilter("\"EsDemo\"");
            e.Property(x => x.FiltroCategoriasTienda).HasMaxLength(20).HasDefaultValue(ServicioTienda.FiltroChips);
            e.Property(x => x.VersionTerminosTienda).HasMaxLength(20).HasDefaultValue("");
            e.Property(x => x.CbuTienda).HasMaxLength(ServicioTransferenciaTienda.LargoCbu).HasDefaultValue("");
            e.Property(x => x.AliasCbuTienda).HasMaxLength(ServicioTransferenciaTienda.LargoMaximoAlias).HasDefaultValue("");
            e.Property(x => x.TitularTienda).HasMaxLength(ServicioTransferenciaTienda.LargoMaximoTitular).HasDefaultValue("");
        });

        model.Entity<Usuario>(e =>
        {
            e.ToTable("Usuarios");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Nombre).HasMaxLength(120);
            e.HasIndex(x => x.NombreUsuario).IsUnique();
            e.Property(x => x.NombreUsuario).HasMaxLength(80);
            e.Property(x => x.Email).HasMaxLength(200).HasDefaultValue("");
            e.HasIndex(x => x.Email).IsUnique().HasFilter("\"Email\" <> ''");
            e.Property(x => x.EmailConfirmado).HasDefaultValue(true);
            e.Property(x => x.TokenConfirmacion).HasMaxLength(64);
            e.HasIndex(x => x.TokenConfirmacion).IsUnique().HasFilter("\"TokenConfirmacion\" IS NOT NULL");
            e.Property(x => x.TokenRecuperacion).HasMaxLength(64);
            e.HasIndex(x => x.TokenRecuperacion).IsUnique().HasFilter("\"TokenRecuperacion\" IS NOT NULL");
            e.Property(x => x.Rol).HasMaxLength(20);
            e.Property(x => x.Activo).HasDefaultValue(true);
            e.Property(x => x.IntentosFallidos).HasDefaultValue(0);
            e.Property(x => x.VersionSesion).HasDefaultValue(1);
            e.Property(x => x.VersionTerminos).HasMaxLength(20).HasDefaultValue("");
        });

        model.Entity<UsuarioLocal>(e =>
        {
            e.ToTable("UsuarioLocales");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.HasIndex(x => new { x.IdUsuario, x.IdLocal }).IsUnique();
        });

        model.Entity<Producto>(e =>
        {
            e.ToTable("Productos");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.IdLocal, x.Codigo }).IsUnique();
            e.Property(x => x.Codigo).HasMaxLength(80);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Cantidad).HasPrecision(14, 3);
            e.Property(x => x.Costo).HasPrecision(14, 2);
            e.Property(x => x.Precio).HasPrecision(14, 2);
            e.Property(x => x.EnDolares).HasDefaultValue(false);
            e.Property(x => x.CostoUsd).HasPrecision(14, 2);
            e.Property(x => x.PrecioUsd).HasPrecision(14, 2);
            e.Property(x => x.PrecioPorKilo).HasPrecision(14, 2);
            e.Property(x => x.ValorGanancia).HasPrecision(14, 2);
            e.Property(x => x.UsuarioModificacion).HasMaxLength(80);
            e.Property(x => x.Descripcion).HasMaxLength(500);
            e.Property(x => x.ClavesTienda).HasMaxLength(ServicioClavesProducto.LargoColumna).HasDefaultValue("");
            e.Property(x => x.Destacado).HasDefaultValue(false);
            e.Property(x => x.EsIndumentaria).HasDefaultValue(false);
            e.Property(x => x.TipoTalle).HasMaxLength(20).HasDefaultValue("");
            e.HasIndex(x => new { x.IdLocal, x.Publicado });
            e.HasOne<Categoria>().WithMany().HasForeignKey(x => x.IdCategoria).OnDelete(DeleteBehavior.SetNull);
            e.Ignore(x => x.EsGenerico);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<TalleProducto>(e =>
        {
            e.ToTable("TallesProducto");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Talle).HasMaxLength(ServicioTalles.LargoMaximoTalle);
            e.Property(x => x.Codigo).HasMaxLength(ServicioTalles.LargoMaximoCodigo).HasDefaultValue("");
            e.Property(x => x.Cantidad).HasPrecision(14, 3);
            e.HasIndex(x => new { x.IdLocal, x.Codigo }).IsUnique().HasFilter("\"Codigo\" <> ''");
            e.HasIndex(x => new { x.IdProducto, x.Talle }).IsUnique();
            e.HasOne<Producto>().WithMany(x => x.Talles).HasForeignKey(x => x.IdProducto).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<GrupoProductos>(e =>
        {
            e.ToTable("GrupoProductos");
            e.HasKey(x => x.IdGrupoProducto);
            e.Property(x => x.IdGrupoProducto).UseIdentityByDefaultColumn();
            e.Property(x => x.PrecioGrupo).HasPrecision(14, 2);
            e.Property(x => x.Costo).HasPrecision(14, 2);
            e.Property(x => x.Ganancia).HasPrecision(14, 4);
            e.HasOne<Categoria>().WithMany().HasForeignKey(x => x.IdCategoria).OnDelete(DeleteBehavior.SetNull);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<Categoria>(e =>
        {
            e.ToTable("Categorias");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Nombre).HasMaxLength(ServicioCategorias.LargoMaximoNombre);
            e.HasIndex(x => x.IdLocal);
            e.HasIndex(x => x.IdPadre);
            e.HasOne<Categoria>().WithMany().HasForeignKey(x => x.IdPadre).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<MetodoPago>(e =>
        {
            e.ToTable("MetodosPago");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Descripcion).HasMaxLength(80);
            e.Property(x => x.Integracion).HasMaxLength(20);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<PagoVenta>(e =>
        {
            e.ToTable("PagosVenta");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.DescripcionMetodoPago).HasMaxLength(80);
            e.Property(x => x.Importe).HasPrecision(14, 2);
            e.HasIndex(x => new { x.IdLocal, x.IdInformeVenta });
            e.HasOne<InformeVenta>().WithMany(x => x.Pagos)
                .HasForeignKey(x => x.IdInformeVenta)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<InformeVenta>(e =>
        {
            e.ToTable("InformeVenta");
            e.HasKey(x => x.IdInformeVenta);
            e.Property(x => x.IdInformeVenta).UseIdentityByDefaultColumn();
            e.Property(x => x.Total).HasPrecision(14, 2);
            e.Property(x => x.Subtotal).HasPrecision(14, 2);
            e.Property(x => x.Descuento).HasPrecision(14, 2);
            e.Property(x => x.DescuentoMedio).HasPrecision(14, 2);
            e.HasIndex(x => new { x.IdLocal, x.Fecha });
            e.Property(x => x.NotaRevision).HasMaxLength(200);
            e.Property(x => x.Anulada).HasDefaultValue(false);
            e.Property(x => x.UsuarioAnulacion).HasMaxLength(100);
            e.Property(x => x.EsTiendaOnline).HasDefaultValue(false);
            e.HasIndex(x => new { x.IdLocal, x.EsTiendaOnline, x.Fecha });
            e.HasIndex(x => new { x.IdLocal, x.IdVentaCliente }).IsUnique().HasFilter("\"IdVentaCliente\" IS NOT NULL");
            e.HasMany(x => x.Detalles).WithOne().HasForeignKey(d => d.IdInformeVenta);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<Caja>(e =>
        {
            e.ToTable("Cajas");
            e.HasKey(x => x.IdCaja);
            e.Property(x => x.IdCaja).UseIdentityByDefaultColumn();
            e.Property(x => x.Total).HasPrecision(14, 2);
            e.Property(x => x.MetodoPago).HasMaxLength(80);
            e.Property(x => x.NombreCierre).HasMaxLength(80);
            e.Property(x => x.TipoDesglose).HasMaxLength(20);
            e.HasIndex(x => new { x.IdLocal, x.NroCaja });
            e.HasIndex(x => new { x.IdLocal, x.IdCierre });
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<OcupacionCaja>(e =>
        {
            e.ToTable("OcupacionesCaja");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.NombreUsuario).HasMaxLength(80);
            e.HasIndex(x => new { x.IdLocal, x.NroCaja, x.IdUsuario }).IsUnique();
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<InformeVentaDetalle>(e =>
        {
            e.ToTable("InformeVentaDetalle");
            e.HasKey(x => x.IdInformeVentaDetalle);
            e.Property(x => x.IdInformeVentaDetalle).UseIdentityByDefaultColumn();
            e.Property(x => x.Precio).HasPrecision(14, 2);
            e.Property(x => x.Costo).HasPrecision(14, 2);
            e.Property(x => x.SubTotal).HasPrecision(14, 2);
            e.Property(x => x.Cantidad).HasPrecision(14, 3);
            e.Property(x => x.DescripcionOferta).HasMaxLength(20).HasDefaultValue("");
            e.Property(x => x.Talle).HasMaxLength(ServicioTalles.LargoMaximoTalle).HasDefaultValue("");
            ConfigurarAhorros(e);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<Configuracion>(e =>
        {
            e.ToTable("Configuracion");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.IdLocal, x.Clave }).IsUnique();
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<PlantillaCartel>(e =>
        {
            e.ToTable("PlantillasCartel");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Tamano).HasMaxLength(10);
            e.Property(x => x.TipoContenido).HasMaxLength(40);
            e.HasIndex(x => new { x.IdLocal, x.Tamano }).IsUnique();
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<Proveedor>(e =>
        {
            e.ToTable("Proveedores");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Nombre).HasMaxLength(200);
            e.Property(x => x.TipoProductos).HasMaxLength(200);
            e.Property(x => x.Telefono).HasMaxLength(30);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<OrdenCompra>(e =>
        {
            e.ToTable("OrdenesCompra");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.NombreUsuario).HasMaxLength(80);
            e.Property(x => x.NombreUsuarioRecepcion).HasMaxLength(80);
            e.Property(x => x.FechaRecepcion).IsConcurrencyToken();
            e.Ignore(x => x.Recibida);
            e.HasIndex(x => new { x.IdLocal, x.IdProveedor, x.Fecha });
            e.HasMany(x => x.Lineas).WithOne().HasForeignKey(l => l.IdOrdenCompra);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<OrdenCompraLinea>(e =>
        {
            e.ToTable("OrdenesCompraLineas");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Codigo).HasMaxLength(80);
            e.Property(x => x.Nombre).HasMaxLength(200);
            e.Property(x => x.Cantidad).HasPrecision(14, 3);
            e.Property(x => x.CantidadRecibida).HasPrecision(14, 3);
            e.Property(x => x.NombrePack).HasMaxLength(30).HasDefaultValue("");
            e.Property(x => x.UnidadesPack).HasDefaultValue(1);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<ProductoProveedor>(e =>
        {
            e.ToTable("ProductosProveedor");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.NombrePack).HasMaxLength(30);
            e.HasIndex(x => new { x.IdLocal, x.IdProveedor, x.IdProducto }).IsUnique();
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<Abono>(e =>
        {
            e.ToTable("Abonos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Importe).HasPrecision(14, 2);
            e.Property(x => x.Descuento).HasPrecision(14, 2).HasDefaultValue(0m);
            e.Property(x => x.Meses).HasDefaultValue(1);
            e.Property(x => x.Estado).HasMaxLength(20);
            e.Property(x => x.EstadoAnterior).HasMaxLength(40).HasDefaultValue("");
            e.Property(x => x.Origen).HasMaxLength(20);
            e.Property(x => x.Canal).HasMaxLength(20).HasDefaultValue("");
            e.Property(x => x.IdPreferenciaMp).HasMaxLength(100);
            e.Property(x => x.UrlPago).HasMaxLength(500);
            e.Property(x => x.IdPagoMp).HasMaxLength(64);
            e.HasIndex(x => x.IdPagoMp).IsUnique().HasFilter("\"IdPagoMp\" IS NOT NULL");
            e.HasIndex(x => new { x.IdLocal, x.Estado, x.FechaCreacion });
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<PlanAbono>(e =>
        {
            e.ToTable("PlanesAbono");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Nombre).HasMaxLength(40);
            e.Property(x => x.Tipo).HasMaxLength(20);
            e.Property(x => x.PrecioMes).HasPrecision(14, 2);
            e.Property(x => x.PrecioDespues).HasPrecision(14, 2);
            e.HasIndex(x => x.Tipo).IsUnique().HasFilter("\"Tipo\" <> 'promo'");
        });

        model.Entity<Ajuste>(e =>
        {
            e.ToTable("Ajustes");
            e.HasKey(x => x.Clave);
            e.Property(x => x.Clave).HasMaxLength(40);
            e.Property(x => x.Valor).HasMaxLength(200);
        });

        model.Entity<MensajeContacto>(e =>
        {
            e.ToTable("MensajesContacto");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Nombre).HasMaxLength(120);
            e.Property(x => x.Correo).HasMaxLength(200);
            e.Property(x => x.Mensaje).HasMaxLength(2000);
            e.HasIndex(x => x.Leido);
        });

        model.Entity<Arrepentimiento>(e =>
        {
            e.ToTable("Arrepentimientos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Codigo).HasMaxLength(8);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.Property(x => x.Nombre).HasMaxLength(120);
            e.Property(x => x.Correo).HasMaxLength(200);
            e.Property(x => x.Local).HasMaxLength(200).HasDefaultValue("");
            e.Property(x => x.Mensaje).HasMaxLength(2000).HasDefaultValue("");
            e.Property(x => x.Estado).HasMaxLength(20).HasDefaultValue(Arrepentimiento.Pendiente);
            e.Property(x => x.Motivo).HasMaxLength(500).HasDefaultValue("");
            e.Property(x => x.Nota).HasMaxLength(500).HasDefaultValue("");
            e.Property(x => x.ResueltoPor).HasMaxLength(120).HasDefaultValue("");
            e.HasIndex(x => new { x.IdLocal, x.Estado });
            e.HasIndex(x => x.IdPedidoTienda);
        });

        model.Entity<CambioPrecio>(e =>
        {
            e.ToTable("CambiosPrecio");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.PrecioMesAntes).HasPrecision(14, 2);
            e.Property(x => x.PrecioMes).HasPrecision(14, 2);
            e.Property(x => x.PrecioDespuesAntes).HasPrecision(14, 2);
            e.Property(x => x.PrecioDespues).HasPrecision(14, 2);
            e.HasIndex(x => new { x.IdPlan, x.Fecha });
        });

        model.Entity<PrecioPactado>(e =>
        {
            e.ToTable("PreciosPactados");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Importe).HasPrecision(14, 2);
            e.HasIndex(x => new { x.IdLocal, x.IdPlan });
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<LecturaCambioPrecio>(e =>
        {
            e.ToTable("LecturasCambioPrecio");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.HasIndex(x => new { x.IdCambio, x.IdUsuario, x.IdLocal }).IsUnique();
        });

        model.Entity<CorteServicio>(e =>
        {
            e.ToTable("CortesServicio");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Descripcion).HasMaxLength(200).HasDefaultValue("");
        });

        model.Entity<DescuentoAbono>(e =>
        {
            e.ToTable("DescuentosAbono");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Estado).HasMaxLength(20).HasDefaultValue(DescuentoAbono.Pendiente);
            e.HasIndex(x => new { x.IdLocal, x.IdCorte }).IsUnique();
            e.HasIndex(x => new { x.IdLocal, x.Estado });
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<CuentaMercadoPago>(e =>
        {
            e.ToTable("CuentasMercadoPago");
            e.HasKey(x => new { x.IdLocal, x.App });
            e.Property(x => x.App).HasMaxLength(20);
            e.Property(x => x.TokenAcceso).HasColumnType("text");
            e.Property(x => x.TokenRenovacion).HasColumnType("text");
            e.Property(x => x.IdUsuarioMp).HasMaxLength(32);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<UsoConexionMercadoPago>(e =>
        {
            e.ToTable("UsosConexionMercadoPago");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.HasIndex(x => x.Vence);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<PuestoMercadoPago>(e =>
        {
            e.ToTable("PuestosMercadoPago");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.IdExterno).HasMaxLength(60);
            e.Property(x => x.IdSucursal).HasMaxLength(32);
            e.Property(x => x.UrlQr).HasMaxLength(500);
            e.Property(x => x.IdLector).HasMaxLength(80);
            e.HasIndex(x => new { x.IdLocal, x.NroCaja }).IsUnique();
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<CobroMercadoPago>(e =>
        {
            e.ToTable("CobrosMercadoPago");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Modo).HasMaxLength(20);
            e.Property(x => x.Estado).HasMaxLength(20);
            e.Property(x => x.Importe).HasPrecision(14, 2);
            e.Property(x => x.IdOrdenMp).HasMaxLength(64);
            e.Property(x => x.QrData).HasColumnType("text");
            e.Property(x => x.PedidoJson).HasColumnType("text");
            e.HasIndex(x => x.IdOrdenMp).IsUnique().HasFilter("\"IdOrdenMp\" <> ''");
            e.HasIndex(x => new { x.IdLocal, x.NroCaja })
                .IsUnique()
                .HasFilter("\"Estado\" = 'esperando' AND \"Modo\" = 'qr_impreso'")
                .HasDatabaseName("IX_CobrosMercadoPago_QrAbierto");
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<PedidoEspera>(e =>
        {
            e.ToTable("PedidosEspera");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Nota).HasMaxLength(80);
            e.HasIndex(x => new { x.IdLocal, x.NroCaja, x.Fecha });
            e.HasMany(x => x.Lineas).WithOne().HasForeignKey(l => l.IdPedidoEspera).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<LineaPedidoEspera>(e =>
        {
            e.ToTable("LineasPedidoEspera");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Codigo).HasMaxLength(80);
            e.Property(x => x.Nombre).HasMaxLength(200);
            e.Property(x => x.Cantidad).HasPrecision(14, 3);
            e.Property(x => x.PrecioUnitario).HasPrecision(14, 2);
            e.Property(x => x.Talle).HasMaxLength(ServicioTalles.LargoMaximoTalle).HasDefaultValue("");
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<Oferta>(e =>
        {
            e.ToTable("Ofertas");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Tipo).HasMaxLength(20);
            e.Property(x => x.PrecioUnidad).HasPrecision(14, 2);
            e.Ignore(x => x.SinFin);
            e.Property(x => x.AnulaConAlCosto).HasDefaultValue(true).HasSentinel(true);
            e.Property(x => x.EnTienda).HasDefaultValue(false);
            e.HasIndex(x => new { x.IdLocal, x.IdProducto, x.FechaDesde });
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<OfertaCombo>(e =>
        {
            e.ToTable("OfertasCombo");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Nombre).HasMaxLength(60);
            e.Property(x => x.PrecioTotal).HasPrecision(14, 2);
            e.HasIndex(x => new { x.IdLocal, x.FechaDesde });
            e.HasMany(x => x.Lineas).WithOne().HasForeignKey(l => l.IdOfertaCombo).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<LineaOfertaCombo>(e =>
        {
            e.ToTable("LineasOfertaCombo");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<AumentoHistorial>(e =>
        {
            e.ToTable("AumentosHistorial");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Usuario).HasMaxLength(120);
            e.Property(x => x.TipoPrecio).HasMaxLength(20);
            e.Property(x => x.TipoCosto).HasMaxLength(20);
            e.Property(x => x.ValorPrecio).HasPrecision(14, 2);
            e.Property(x => x.ValorCosto).HasPrecision(14, 2);
            e.Property(x => x.UsuarioDeshizo).HasMaxLength(120);
            e.HasIndex(x => new { x.IdLocal, x.Fecha });
            e.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.IdAumentoHistorial).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<AumentoHistorialItem>(e =>
        {
            e.ToTable("AumentosHistorialItems");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Nombre).HasMaxLength(200);
            e.Property(x => x.PrecioAntes).HasPrecision(18, 2);
            e.Property(x => x.PrecioDespues).HasPrecision(18, 2);
            e.Property(x => x.CostoAntes).HasPrecision(18, 2);
            e.Property(x => x.CostoDespues).HasPrecision(18, 2);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<ConfiguracionFiscal>(e =>
        {
            e.ToTable("ConfiguracionesFiscales");
            e.HasKey(x => x.IdLocal);
            e.Property(x => x.IdLocal).ValueGeneratedNever();
            e.Property(x => x.Cuit).HasMaxLength(11);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<ComprobanteFiscal>(e =>
        {
            e.ToTable("ComprobantesFiscales");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Tipo).HasMaxLength(20);
            e.Property(x => x.Estado).HasMaxLength(20);
            e.Property(x => x.Alcance).HasMaxLength(20);
            e.Property(x => x.Importe).HasPrecision(14, 2);
            e.Property(x => x.Cae).HasMaxLength(20).HasDefaultValue("");
            e.Property(x => x.VencimientoCae).HasColumnType("date");
            e.Property(x => x.Observacion).HasMaxLength(500).HasDefaultValue("");
            e.HasIndex(x => new { x.IdLocal, x.IdCierre });
            e.HasIndex(x => new { x.IdLocal, x.Tipo, x.PuntoVenta, x.Numero })
                .IsUnique()
                .HasFilter("\"Numero\" > 0 AND \"Estado\" <> 'Rechazado'");
            e.HasMany(x => x.Ventas).WithOne().HasForeignKey(v => v.IdComprobanteFiscal).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<ComprobanteFiscalVenta>(e =>
        {
            e.ToTable("ComprobantesFiscalesVentas");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Importe).HasPrecision(14, 2);
            e.HasIndex(x => x.IdInformeVenta).IsUnique();
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });
        model.Entity<Cliente>(e =>
        {
            e.ToTable("Clientes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Nombre).HasMaxLength(80);
            e.Property(x => x.Telefono).HasMaxLength(30);
            e.HasIndex(x => new { x.IdLocal, x.Nombre });
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<CuentaPendiente>(e =>
        {
            e.ToTable("CuentasPendientes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.NombreUsuario).HasMaxLength(80);
            e.Property(x => x.Importe).HasPrecision(14, 2);
            e.Property(x => x.Saldo).HasPrecision(14, 2).IsConcurrencyToken();
            e.Property(x => x.GananciaEstimada).HasPrecision(14, 2);
            e.Property(x => x.Estado).HasMaxLength(20);
            e.Property(x => x.UsuarioIncobrable).HasMaxLength(80);
            e.HasIndex(x => new { x.IdLocal, x.Estado, x.IdCliente });
            e.HasIndex(x => new { x.IdLocal, x.Fecha });
            e.HasOne<Cliente>().WithMany().HasForeignKey(x => x.IdCliente).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lineas).WithOne().HasForeignKey(l => l.IdCuentaPendiente).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Pagos).WithOne().HasForeignKey(p => p.IdCuentaPendiente).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<LineaCuenta>(e =>
        {
            e.ToTable("LineasCuenta");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Codigo).HasMaxLength(80);
            e.Property(x => x.Nombre).HasMaxLength(200);
            e.Property(x => x.Cantidad).HasPrecision(14, 3);
            e.Property(x => x.Precio).HasPrecision(14, 2);
            e.Property(x => x.Costo).HasPrecision(14, 2);
            e.Property(x => x.SubTotal).HasPrecision(14, 2);
            e.Property(x => x.DescripcionOferta).HasMaxLength(20);
            e.Property(x => x.Talle).HasMaxLength(ServicioTalles.LargoMaximoTalle).HasDefaultValue("");
            ConfigurarAhorros(e);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<PagoCuenta>(e =>
        {
            e.ToTable("PagosCuenta");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Importe).HasPrecision(14, 2);
            e.HasIndex(x => x.IdInformeVenta);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<ImagenProducto>(e =>
        {
            e.ToTable("ImagenesProducto");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Archivo).HasMaxLength(ServicioImagenesTienda.LargoMaximoArchivo);
            e.Property(x => x.TipoContenido).HasMaxLength(20);
            e.Property(x => x.Origen).HasMaxLength(20);
            e.Property(x => x.Fuente).HasMaxLength(60);
            e.Property(x => x.Enlace).HasMaxLength(200);
            e.Property(x => x.Licencia).HasMaxLength(20);
            e.HasIndex(x => new { x.IdLocal, x.IdProducto, x.Orden }).IsUnique();
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<ImagenRechazada>(e =>
        {
            e.ToTable("ImagenesRechazadas");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Url).HasMaxLength(500);
            e.HasIndex(x => new { x.IdLocal, x.IdProducto });
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<PedidoTienda>(e =>
        {
            e.ToTable("PedidosTienda");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.HashCodigo).HasMaxLength(64);
            e.Property(x => x.Estado).HasMaxLength(20).IsConcurrencyToken();
            e.Property(x => x.Nombre).HasMaxLength(ServicioPedidosTienda.LargoMaximoNombre);
            e.Property(x => x.Telefono).HasMaxLength(20);
            e.Property(x => x.Email).HasMaxLength(ServicioPedidosTienda.LargoMaximoEmail);
            e.Property(x => x.Subtotal).HasPrecision(14, 2);
            e.Property(x => x.Total).HasPrecision(14, 2);
            e.Property(x => x.Modalidad).HasMaxLength(20).HasDefaultValue(ServicioEnvioTienda.Retiro);
            e.Property(x => x.DireccionEnvio).HasMaxLength(ServicioTienda.LargoMaximoDato).HasDefaultValue("");
            e.Property(x => x.LatitudEnvio).HasPrecision(9, 6);
            e.Property(x => x.LongitudEnvio).HasPrecision(9, 6);
            e.Property(x => x.DistanciaKm).HasPrecision(10, 2);
            e.Property(x => x.Envio).HasPrecision(14, 2);
            e.Property(x => x.OrigenDistancia).HasMaxLength(20).HasDefaultValue("");
            e.Property(x => x.MedioPago).HasMaxLength(20).HasDefaultValue(ServicioPagoPedidoTienda.Coordinar);
            e.Property(x => x.EstadoPago).HasMaxLength(20).HasDefaultValue(ServicioPagoPedidoTienda.SinPago).IsConcurrencyToken();
            e.Property(x => x.Gestion).HasPrecision(14, 2);
            e.Property(x => x.UrlPagoMp).HasMaxLength(500).HasDefaultValue("");
            e.Property(x => x.IdPagoMp).HasMaxLength(64);
            e.HasIndex(x => x.IdPagoMp).IsUnique().HasFilter("\"IdPagoMp\" IS NOT NULL");
            e.HasIndex(x => new { x.EstadoPago, x.VencePago });
            e.HasIndex(x => new { x.IdLocal, x.Numero }).IsUnique();
            e.HasIndex(x => x.HashCodigo).IsUnique();
            e.HasIndex(x => new { x.IdLocal, x.Estado });
            e.HasMany(x => x.Lineas).WithOne().HasForeignKey(l => l.IdPedidoTienda).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<GestionTienda>(e =>
        {
            e.ToTable("GestionesTienda");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Importe).HasPrecision(14, 2);
            e.Property(x => x.Medio).HasMaxLength(20);
            e.Property(x => x.Estado).HasMaxLength(20);
            e.HasIndex(x => x.IdPedido).IsUnique();
            e.HasIndex(x => new { x.IdLocal, x.Estado });
            e.HasOne<PedidoTienda>().WithMany().HasForeignKey(x => x.IdPedido).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Abono>().WithMany().HasForeignKey(x => x.IdAbono).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<LineaPedidoTienda>(e =>
        {
            e.ToTable("LineasPedidoTienda");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Codigo).HasMaxLength(80);
            e.Property(x => x.Nombre).HasMaxLength(200);
            e.Property(x => x.Cantidad).HasPrecision(14, 3);
            e.Property(x => x.PrecioUnitario).HasPrecision(14, 2);
            e.Property(x => x.SubTotal).HasPrecision(14, 2);
            e.Property(x => x.PrecioLista).HasPrecision(14, 2);
            e.Property(x => x.Oferta).HasMaxLength(60);
            e.Property(x => x.Ahorro).HasPrecision(14, 2).HasDefaultValue(0m);
            e.Property(x => x.Talle).HasMaxLength(ServicioTalles.LargoMaximoTalle).HasDefaultValue("");
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<Aviso>(e =>
        {
            e.ToTable("Avisos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Tipo).HasMaxLength(20);
            e.Property(x => x.Texto).HasMaxLength(200);
            e.HasIndex(x => new { x.IdLocal, x.IdUsuario, x.Id });
            e.HasOne<PedidoTienda>().WithMany().HasForeignKey(x => x.IdPedidoTienda).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<PreferenciaAviso>(e =>
        {
            e.ToTable("PreferenciasAviso");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.HasIndex(x => new { x.IdLocal, x.IdUsuario }).IsUnique();
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<SuscripcionPush>(e =>
        {
            e.ToTable("SuscripcionesPush");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Endpoint).HasMaxLength(ServicioPush.LargoMaximoEndpoint);
            e.Property(x => x.P256dh).HasMaxLength(200);
            e.Property(x => x.Auth).HasMaxLength(100);
            e.HasIndex(x => new { x.IdLocal, x.IdUsuario, x.Endpoint }).IsUnique();
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<AperturaCaja>(e =>
        {
            e.ToTable("AperturasCaja");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.NombreUsuario).HasMaxLength(100);
            e.HasIndex(x => new { x.IdLocal, x.NroCaja, x.IdCierre });
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });

        model.Entity<FondoCajaLinea>(e =>
        {
            e.ToTable("FondosCajaLineas");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn();
            e.Property(x => x.Tipo).HasMaxLength(20);
            e.Property(x => x.DescripcionMetodoPago).HasMaxLength(80);
            e.Property(x => x.Importe).HasPrecision(14, 2);
            e.HasIndex(x => new { x.IdLocal, x.IdAperturaCaja });
            e.HasIndex(x => new { x.IdLocal, x.IdCierre });
            e.HasQueryFilter(x => _sesion.IdLocal != null && x.IdLocal == _sesion.IdLocal);
        });
    }

    private static void ConfigurarAhorros<T>(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<T> e)
        where T : class, ILineaVendida
    {
        e.Property<decimal?>(nameof(ILineaVendida.PrecioBase)).HasPrecision(14, 2);
        e.Property<decimal>(nameof(ILineaVendida.AhorroOferta)).HasPrecision(14, 2).HasDefaultValue(0m);
        e.Property<decimal>(nameof(ILineaVendida.AhorroDescuento)).HasPrecision(14, 2).HasDefaultValue(0m);
        e.Property<decimal>(nameof(ILineaVendida.AhorroCombo)).HasPrecision(14, 2).HasDefaultValue(0m);
        e.Property<string>(nameof(ILineaVendida.NombreCombo)).HasMaxLength(60).HasDefaultValue("");
    }
}
