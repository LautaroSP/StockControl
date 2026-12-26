# Plan 101 · Modo demo

Tarjeta: `backlog/101-modo-demo.md`. Depende de 01 Roles, 10 Informes, 17 Estadísticas, 28 Landing, 29 Tienda, 41 Panel de pedidos. Solo plan: no hay código en este cambio.

## Resumen

En `/login`, el botón **«Probar la demo»** llama `POST /demo/entrar`. El servidor arma un `Local` nuevo (copia propia, no un local compartido), un dueño sintético, productos, tienda, pedidos y ventas con fechas relativas a `DiaArgentina.Hoy`. Devuelve un JWT de dueño con `localId`, `nroCaja = 1` y claim `demo`. El front lo guarda **solo en `sessionStorage`**: no toca `sc_token` de `localStorage`. La copia vence a las 4 horas; «Salir» la vence en el momento. Un `BackgroundService` borra solo filas `EsDemo`. El servidor rechaza Mercado Pago, mails, push, ARCA, dominio propio, píxel y subidas. La tienda de la demo pide a coordinar y no genera gestión. No sale en `/tiendas`, el sitemap ni los totales del admin.

Hoy no hay modo demo: `SesionService` usa `localStorage`; `JwtServicio.Emitir` firma a 12 h fijas; la baja de un local solo llama `ServicioAdmin.Desactivar` y no borra datos; `ServicioAdmin.CopiarCatalogo` no copia categorías, ofertas, talles, imágenes, pedidos ni ventas.

## Decisiones

| Tema | Decisión |
|---|---|
| Origen de los datos | Receta en código (`ServicioDatosDemo`), no un local plantilla en la base. El «original que no cambia» es el método. |
| Usuario de la copia | Un `Usuario` dueño por ingreso (`demo-` + sufijo). Mail vacío: el índice único de `Usuarios.Email` ignora `''` (`AppDbContext`). Clave = hash de un GUID que nadie usa. «No crea usuarios» = el visitante no puede `POST /usuarios`. |
| JWT | `JwtServicio.Emitir` gana `expires` opcional (demo: 4 h) y claim `demo`. Lleva `localId` y `nroCaja = 1` para saltar `/locales` y elegir caja. El token de 12 h de las cuentas reales no cambia. |
| Sesión Angular | Si hay claim `demo`, token, rol, local y caja van a `sessionStorage`. Al cerrar la pestaña se pierde la demo. Si había una cuenta real en `localStorage`, sigue. Entrar a la demo **no** llama `sesion.salir()`. |
| Vencimiento | Columnas `EsDemo` y `VenceDemo`. No reutilizar `Local.Vence` (es el abono). La copia queda `al_dia` con `Vence` a un año, para cobrar y no mostrar la franja de trial. |
| Cupos | 5 ingresos por hora por IP (política `demo`) y **1 copia viva por IP**. Tope global de 80 copias vivas, para no llenar la base. Config `Demo:MaximoPorIp` (default 1) y `Demo:MaximoCopias` (default 80). Si esa IP ya tiene una copia viva, o se llega al tope: 429 y «Intentá más tarde.» «Empezar de nuevo» vence la copia anterior y después entra: la IP vuelve a tener lugar. |
| IP | `Local.IpDemo` (hasta 45). Sale de `HttpContext.Connection.RemoteIpAddress` (ya hay `ForwardedHeaders`). |
| Alias | `demo-{idLocal}`. Único por el índice de `AliasTienda`. No está en los alias reservados. |
| Tienda | `EstadoTienda` activa, `AparecerEnTiendas = false`, exenta de gestión, sin CBU, sin cuenta de Mercado Pago: solo pago a coordinar. `ConfiguracionFiscal` con CUIT válido de ejemplo y `Activa = false`: sin CUIT, `ServicioTienda.Vista` cierra el catálogo. `ConfiguracionGuardada = true` para no caer en `/configuracion`. |
| Caja | Sembrar `AperturaCaja` del puesto 1. `POST /ventas` responde «Registrá la apertura de caja…» si no hay apertura. |
| Imágenes | Origen `demo`. Archivos compartidos en `{Imagenes:Ruta}/demo/`. Borrar una copia no borra esos archivos. Logo y banner no usan `RutaPropia(idLocal, …)` si el origen es demo. |
| noindex | `X-Robots-Tag: noindex, nofollow` en `GET /tienda/{alias}` si el local es demo, y meta robots en la tienda, la ficha, el carrito y el pedido. |
| Limpieza | `ServicioLimpiezaDemo` borra hijas por `IdLocal` con `alcance.AbrirTodo()`, después `UsuarioLocales` y el usuario `demo-*`. Nunca si `EsDemo` es falso. No hay cascade desde `Locales`: se vacía a mano. |
| Salir | `POST /demo/salir`: vence la copia, apaga el local y corta la sesión. El JWT cae por `MiddlewareSesion`. El limpiador borra después. |
| Empezar de nuevo | Salir y `POST /demo/entrar` otra vez. |
| Crear mi cuenta | Vence la copia, vacía `sessionStorage` y va a `/registro`. No borra `localStorage`. |
| Franja | Fija en el shell, distinta de `aviso-abono`. Texto de la tarjeta, **Crear mi cuenta** y **Empezar de nuevo**. Colores por variables. |
| Menú | Ocultar Abono, Usuarios y Contratar. El API igual rechaza. Caja, productos, tienda, pedidos, informes y estadísticas quedan. |
| Bloqueos | El servidor rechaza con 403. Ocultar el botón no alcanza. |
| 401 en demo | El interceptor vacía `sessionStorage` y va a `/login`. No llama `sesion.salir()`. |

## Dominio

**Nuevo**

- `ServicioDemo`: vigencia de 4 horas, marcar, `EstaViva`, cupo, alias, nombre de usuario, operación externa bloqueada si `EsDemo`.
- `ServicioDatosDemo.Armar(ahora)`: dueño, local, config, categorías, grupos, unos 30 productos (sector, talles, por kilo, stock bajo), dos ofertas vigentes, medios, fiscal, tienda, un pedido por estado, ventas de 30 días, cajas cerradas y apertura del día. Fechas desde `DiaArgentina`.
- `ServicioLimpiezaDemo`: vencer; `SePuedeBorrar` solo si es demo y está vencida o inactiva.

**Editar**

- `Local`: `EsDemo`, `VenceDemo`, `IpDemo`.
- `JwtServicio.Emitir`: expires opcional y claim `demo`.
- `ServicioImagenesTienda`: origen `demo`.
- `ServicioOpenGraphTienda`: `noindex` si demo.
- Listado y total del mes del admin: excluir `EsDemo` antes de contar.

No tocar `ServicioRegistro.Armar` ni el alta de locales reales.

## API

- `POST /demo/entrar`, política `demo`, sin auth. Transacción y `AbrirTodo()`, como el registro. Respuesta con token, rol, local, caja, `demo: true` y vencimiento.
- `POST /demo/salir`, con auth. Si el local no es demo, 400.
- `LimpiadorDemo` cada 5 minutos, junto a `VencedorPedidosTienda`.
- `MiddlewareSesion`: demo vencida o inactiva → 401.
- Rate limit `demo`: 5 por hora por IP, 429.

Rechazo 403 si el local es demo:

| Operación | Dónde se corta |
|---|---|
| MP mostrador y Point | conectar, vuelta, lectores, puesto, `POST /ventas/mercadopago` |
| MP de la tienda | `PagosPedidoTienda.IniciarPago`; el medio queda en coordinar |
| Abono, débito, contratar, baja | rutas de `/locales/.../abono` y contratar |
| Usuarios y claves | `POST/PUT /usuarios`, reset, recuperar si el usuario es `demo-*` |
| Mails | no llamar el envío; arrepentimiento de tienda demo |
| Web Push | `POST /avisos/push`; no encolar push. La campanita de la sesión puede seguir |
| ARCA | configurar y facturar |
| Dominio propio y píxel | verificar DNS y guardar ids |
| Subidas | imágenes de producto, logo, banner, plantilla de cartel, Excel de proveedor y de aumento |

`POST /ventas` en efectivo o manual, el panel de pedidos, cotizar y crear pedido a coordinar, informes y estadísticas siguen.

Admin `GET /admin/locales`: filtrar `EsDemo` en el listado, los estados y el total del mes. Cortes y recorridos de `Locales` también.

`tiendas_publicas` y `tiendas_sitemap`: `AND NOT EsDemo`. `GET /tienda/{alias}` de una demo viva sigue abriendo; vencida o inactiva, no.

## Persistencia

Migración `ModoDemo`, posterior a `20261223010000_AjustesPublicosGestion`:

- `Locales.EsDemo` boolean not null default false
- `Locales.VenceDemo` timestamptz null
- `Locales.IpDemo` varchar(45) not null default ''
- índice parcial `(EsDemo, VenceDemo)` where `EsDemo`
- `CREATE OR REPLACE` de `tiendas_publicas` y `tiendas_sitemap`

La copia es un `IdLocal` más: mismo filtro EF, mismas políticas RLS. El sembrado y el borrado usan `AbrirTodo()`.

## Angular

- `sesion.service.ts`: si el token tiene claim `demo`, leer y escribir `sessionStorage`. `salirDemo()` no toca `localStorage`. Al arrancar, el token demo de `sessionStorage` manda.
- `login.component.ts`: botón «Probar la demo». Guarda la sesión demo y va a `/caja`.
- `shell.component.ts`: franja, menú recortado, Salir llama `POST /demo/salir`.
- `auth.interceptor.ts`: 401 de demo no borra la sesión real.
- `api.service.ts`: `entrarDemo()` y `salirDemo()`.
- Tienda pública: meta robots si el GET trae `demo: true`.
- `styles.css`: `.aviso-demo` con variables.

Sin ruta nueva. `cajaGuard` ya pide token, local y caja. Sembrar términos aceptados en el dueño demo.

## Datos de ejemplo

La receta incluye lo de la tarjeta: ~30 productos con categoría, stock y costo; sector; talles; por kilo; stock bajo; descuento; llevás N pagás M; tienda abierta con alias propio, publicados, imágenes y destacados; pedidos Nuevo, Preparando, Listo, Entregado y Cancelado; ventas de 30 días con varios medios; cajas cerradas.

No incluye cuentas de Mercado Pago, CBU, dominio, píxel, empleados, ARCA activa ni abono de MP.

Las imágenes de ejemplo son WebP compartidos. Al arrancar se copian a `{Imagenes:Ruta}/demo/` si faltan.

## Tests xUnit

`ServicioDemoTests`

- `Marcar_deja_el_local_como_demo_con_vencimiento_de_cuatro_horas`
- `EstaViva_es_falso_despues_del_vencimiento`
- `HayCupo_rechaza_al_llegar_al_tope_global`
- `HayCupo_rechaza_si_la_ip_ya_tiene_una_copia_viva`
- `OperacionExternaBloqueada_en_un_local_demo`
- `OperacionExternaBloqueada_es_falso_en_un_local_real`

`ServicioDatosDemoTests`

- `Armado_tiene_cerca_de_treinta_productos_con_categoria_y_costo`
- `Armado_incluye_sector_talles_kilo_y_stock_bajo`
- `Armado_incluye_descuento_y_lleva_paga_vigentes_hoy`
- `Armado_tiene_un_pedido_en_cada_estado`
- `Armado_tiene_ventas_en_los_ultimos_treinta_dias_con_varios_medios`
- `Fechas_son_relativas_al_dia_del_ingreso`
- `La_tienda_queda_activa_exenta_de_gestion_y_fuera_de_tiendas`

`ServicioLimpiezaDemoTests`

- `SePuedeBorrar_solo_si_es_demo_y_esta_vencida`
- `SePuedeBorrar_es_falso_en_un_local_real_aunque_este_inactivo`
- `Vencer_corta_la_sesion_y_apaga_el_local`

Correr también `JwtServicioTests`, `ServicioRegistroTests` y `ServicioSitemapTests`.

## Pasos

1. Migración `ModoDemo`, modelo `Local`, funciones SQL de `/tiendas` y sitemap.
2. `ServicioDemo` y tests de vencimiento, cupo y bloqueo.
3. `ServicioDatosDemo` y tests de receta y fechas.
4. `ServicioLimpiezaDemo` y tests de no borrar un local real.
5. JWT, middleware, endpoints, rate limit, limpiador y rechazos.
6. Admin, tienda pública, `noindex`, imágenes compartidas.
7. Angular: sesión dual, login, franja, interceptor.
8. `dotnet test` y `ng build`.
9. Prueba en el navegador: dos pestañas de demo, una cuenta real en otra, venta, pedido, salir, vencimiento.
10. Cierre: criterios, History, una línea en el manual.

## Archivos

Nuevos: `ServicioDemo.cs`, `ServicioDatosDemo.cs`, `ServicioLimpiezaDemo.cs`, `EndpointsDemo.cs`, `LimpiadorDemo.cs`, migración, tests, WebP de ejemplo.

Editar: `Local.cs`, `JwtServicio.cs`, `MiddlewareSesion.cs`, `AppDbContext.cs`, `Program.cs`, endpoints de tienda, avisos, fiscal e imágenes, `sesion.service.ts`, `api.service.ts`, `auth.interceptor.ts`, `login.component.ts`, `shell.component.ts`, tienda pública, `styles.css`.

No tocar WinForms ni el prototipo.

## Riesgos

- Borrar un local que no es demo. El query y el test de local real inactivo son obligatorios.
- Sembrar o borrar sin `AbrirTodo()`: RLS no deja ver las hijas.
- Caja sin apertura o tienda sin CUIT: la demo no cobra o el catálogo cierra.
- Pisar la sesión real: storage dual y 401 que no llama `salir()`.
- Token de 12 h contra demo de 4 h: expires del JWT y `VenceDemo` en el middleware.
- `CopiarCatalogo` no alcanza para la receta.

## Fuera de este plan

- Pasar lo cargado en la demo a una cuenta real.
- Entrar como empleado o admin.
- Recorrido guiado.
- Elegir el rubro.
- Botón demo en la landing.
- WinForms.
