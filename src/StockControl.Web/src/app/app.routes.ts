import { Routes } from '@angular/router';
import { adminGuard, cajaGuard, configuracionInicialGuard, duenoGuard, localGuard, pedidosGuard, proveedoresGuard, sesionGuard, terminosGuard, tiendaGuard } from './guards/sesion.guard';

export const routes: Routes = [
  { path: '', pathMatch: 'full', loadComponent: () => import('./paginas/landing.component').then((m) => m.LandingComponent) },
  { path: 'login', loadComponent: () => import('./paginas/login.component').then((m) => m.LoginComponent) },
  { path: 'registro', loadComponent: () => import('./paginas/registro.component').then((m) => m.RegistroComponent) },
  { path: 'recuperar', loadComponent: () => import('./paginas/recuperar.component').then((m) => m.RecuperarComponent) },
  { path: 'confirmar', loadComponent: () => import('./paginas/confirmar.component').then((m) => m.ConfirmarComponent) },
  { path: 'contacto', loadComponent: () => import('./paginas/contacto.component').then(m => m.ContactoComponent) },
  { path: 'preguntas', loadComponent: () => import('./paginas/preguntas.component').then(m => m.PaginaPreguntasComponent) },
  { path: 'manual', loadComponent: () => import('./paginas/manual.component').then(m => m.ManualComponent) },
  { path: 'sobre-nosotros', loadComponent: () => import('./paginas/sobre-nosotros.component').then(m => m.SobreNosotrosComponent) },
  { path: 'terminos', loadComponent: () => import('./paginas/terminos.component').then(m => m.TerminosComponent) },
  { path: 'terminos-tienda-online', loadComponent: () => import('./paginas/terminos-tienda-online.component').then(m => m.TerminosTiendaOnlineComponent) },
  { path: 'privacidad', loadComponent: () => import('./paginas/privacidad.component').then(m => m.PrivacidadComponent) },
  { path: 'arrepentimiento', loadComponent: () => import('./paginas/arrepentimiento.component').then(m => m.ArrepentimientoComponent) },
  { path: 'tiendas', loadComponent: () => import('./paginas/tiendas.component').then(m => m.TiendasComponent) },
  { path: 'aceptar', loadComponent: () => import('./paginas/aceptar-terminos.component').then(m => m.AceptarTerminosComponent), canActivate: [sesionGuard] },
  { path: 'admin', loadComponent: () => import('./paginas/admin.component').then(m => m.AdminComponent), canActivate: [adminGuard] },
  { path: 'vista-cliente', loadComponent: () => import('./paginas/vista-cliente.component').then((m) => m.VistaClienteComponent) },
  { path: 'tienda/:alias', loadComponent: () => import('./paginas/tienda.component').then((m) => m.TiendaComponent) },
  { path: 'tienda/:alias/producto/:id', loadComponent: () => import('./paginas/ficha-producto-tienda.component').then((m) => m.FichaProductoTiendaComponent) },
  { path: 'tienda/:alias/carrito', loadComponent: () => import('./paginas/carrito-tienda.component').then((m) => m.CarritoTiendaComponent) },
  { path: 'tienda/:alias/pedido/:codigo', loadComponent: () => import('./paginas/pedido-tienda.component').then((m) => m.PedidoTiendaComponent) },
  { path: 'tienda/:alias/terminos', loadComponent: () => import('./paginas/terminos-tienda.component').then((m) => m.TerminosTiendaComponent) },
  { path: 'tienda/:alias/devoluciones', loadComponent: () => import('./paginas/devoluciones-tienda.component').then((m) => m.DevolucionesTiendaComponent) },
  { path: 'tienda/:alias/arrepentimiento', loadComponent: () => import('./paginas/arrepentimiento-tienda.component').then((m) => m.ArrepentimientoTiendaComponent) },
  { path: 'locales', loadComponent: () => import('./paginas/locales.component').then((m) => m.LocalesComponent), canActivate: [sesionGuard, terminosGuard] },
  { path: 'elegir-caja', loadComponent: () => import('./paginas/elegir-caja.component').then((m) => m.ElegirCajaComponent), canActivate: [localGuard, terminosGuard] },
  {
    path: '',
    loadComponent: () => import('./shell/shell.component').then((m) => m.ShellComponent),
    canActivate: [cajaGuard, terminosGuard],
    canActivateChild: [configuracionInicialGuard],
    children: [
      { path: 'caja', loadComponent: () => import('./paginas/caja.component').then((m) => m.CajaComponent) },
      { path: 'productos', loadComponent: () => import('./paginas/productos.component').then((m) => m.ProductosComponent) },
      { path: 'estadisticas', loadComponent: () => import('./paginas/estadisticas.component').then((m) => m.EstadisticasComponent), canActivate: [duenoGuard] },
      { path: 'carteles', loadComponent: () => import('./paginas/carteles.component').then((m) => m.CartelesComponent), canActivate: [duenoGuard] },
      { path: 'cuentas', loadComponent: () => import('./paginas/cuentas.component').then((m) => m.CuentasComponent) },
      { path: 'ofertas', loadComponent: () => import('./paginas/ofertas.component').then((m) => m.OfertasComponent), canActivate: [duenoGuard] },
      { path: 'combos', loadComponent: () => import('./paginas/combos.component').then((m) => m.CombosComponent), canActivate: [duenoGuard] },
      { path: 'proveedores', loadComponent: () => import('./paginas/proveedores.component').then((m) => m.ProveedoresComponent), canActivate: [proveedoresGuard] },
      { path: 'proveedores/:id', loadComponent: () => import('./paginas/proveedor.component').then((m) => m.ProveedorComponent), canActivate: [proveedoresGuard] },
      { path: 'proveedores/:id/catalogo', loadComponent: () => import('./paginas/catalogo-proveedor.component').then((m) => m.CatalogoProveedorComponent), canActivate: [proveedoresGuard] },
      { path: 'grupos', loadComponent: () => import('./paginas/grupos.component').then((m) => m.GruposComponent) },
      { path: 'categorias', loadComponent: () => import('./paginas/categorias.component').then((m) => m.CategoriasComponent), canActivate: [duenoGuard] },
      { path: 'informes', loadComponent: () => import('./paginas/informes.component').then((m) => m.InformesComponent) },
      { path: 'cajas', loadComponent: () => import('./paginas/cajas.component').then((m) => m.CajasComponent) },
      { path: 'medios-pago', loadComponent: () => import('./paginas/medios-pago.component').then((m) => m.MediosPagoComponent) },
      { path: 'usuarios', loadComponent: () => import('./paginas/usuarios.component').then((m) => m.UsuariosComponent) },
      { path: 'configuracion', loadComponent: () => import('./paginas/configuracion.component').then((m) => m.ConfiguracionComponent) },
      {
        path: 'mi-tienda',
        children: [
          { path: '', pathMatch: 'full', loadComponent: () => import('./paginas/tienda-resumen.component').then((m) => m.TiendaResumenComponent), canActivate: [tiendaGuard] },
          { path: 'pedidos', loadComponent: () => import('./paginas/panel-pedidos.component').then((m) => m.PanelPedidosComponent) },
          { path: 'notificaciones', loadComponent: () => import('./paginas/notificaciones-tienda.component').then((m) => m.NotificacionesTiendaComponent), canActivate: [pedidosGuard] },
          { path: 'configuracion', loadComponent: () => import('./paginas/config-tienda.component').then((m) => m.ConfigTiendaComponent), canActivate: [tiendaGuard] },
          { path: 'imagenes', loadComponent: () => import('./paginas/imagenes-tienda.component').then((m) => m.ImagenesTiendaComponent), canActivate: [tiendaGuard] },
          { path: 'claves', loadComponent: () => import('./paginas/claves-tienda.component').then((m) => m.ClavesTiendaComponent), canActivate: [tiendaGuard] },
          { path: 'qr', loadComponent: () => import('./paginas/qr-tienda.component').then((m) => m.QrTiendaComponent), canActivate: [tiendaGuard] }
        ]
      },
      {
        path: 'activar',
        loadComponent: () => import('./paginas/activar.component').then((m) => m.ActivarComponent),
        canActivate: [proveedoresGuard]
      },
      {
        path: 'abono/constancia/:id',
        loadComponent: () => import('./paginas/constancia-abono.component').then((m) => m.ConstanciaAbonoComponent),
        canActivate: [proveedoresGuard]
      },
      { path: '', redirectTo: 'caja', pathMatch: 'full' }
    ]
  },
  { path: '**', loadComponent: () => import('./paginas/no-encontrada.component').then((m) => m.NoEncontradaComponent) }
];
