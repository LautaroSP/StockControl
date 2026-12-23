# Plan 100 · Tienda: dominio propio y píxel para publicitar

Tarjeta: `backlog/100-tienda-dominio-propio-publicidad.md`. Depende de 50 Tienda: panel, 70 Tienda: ofertas y ficha, 91 SEO, 38 Mercado Pago. Solo plan: no hay código en este cambio.

## Resumen

Una sola tarjeta para que cada tienda pueda hacer publicidad en Meta Ads y Google Ads con medición real, y opcionalmente mostrar la tienda en su propio dominio (`www.sutienda.com.ar`) como extra pago:

1. **Píxel por tienda (Meta Pixel y GA4):** funciona desde el día uno tanto en `tiendacaja.io/tienda/{alias}` como en dominio propio.
2. **Dominio propio (extra pago):** precio definido por el superusuario (arranca en **$ 5.000 / mes**), habilitado por local desde Admin. Misma web Angular, misma API, misma base; Caddy emite HTTPS on-demand solo para dominios verificados.

## Decisiones

| Tema | Decisión |
|---|---|
| Precio del extra | En la tabla `Ajustes` (`Ajuste.PrecioDominioPropio`), valor inicial `5000` ($ 5.000 / mes). Se edita en **Admin › Precios** (misma pantalla de superusuario, con clave maestra). Tienda › Configuración lo lee para mostrar el precio vigente. |
| Habilitación por local | `Local.DominioPropioHabilitado` (`bool`, default `false`). Lo prende/apaga el superusuario en **Admin › Locales**, igual que `ExentoGestion`. Sin habilitar, el dueño ve el bloque de dominio propio con el precio del extra y un botón de contacto a ventas (y el `(?)` explicando cómo funciona). |
| Ayuda `(?)` | Mismo patrón `.ayuda-wrap` / `.ayuda` / `.ayuda-texto` del carrito. Un `(?)` en **Dominio propio** (qué es, que el dominio queda a nombre del cliente, que TiendaCaja administra el DNS delegado, cuánto sale y que si ya tiene otra web cambiar el DNS la reemplaza) y un `(?)` en **Publicidad (píxel)** (dónde sacar el ID de Meta Pixel y GA4 y qué eventos se miden). |
| ¿Cómo verifica que no pise otra web? | El servidor **nunca** toca el DNS ni reemplaza nada solo. Al tocar **Verificar** hace consulta DNS (`Dns.GetHostAddressesAsync`) sobre el dominio: <br>1) **Apunta a otra IP (ya tiene una web encima):** no activa y avisa *«Este dominio hoy apunta a otra dirección (`X.X.X.X`). Si ya tenés una web andando ahí, al cambiar el DNS a TiendaCaja esa web se reemplaza por tu tienda.»* <br>2) **No resuelve a ninguna IP (dominio vacío / recién comprado):** no activa y muestra los registros `A` (`@` y `www` → `App:IpPublica`). <br>3) **Apunta a `App:IpPublica`:** recién ahí marca `DominioTiendaVerificado = true`. <br>Además, `DominioTienda` tiene índice único en la base (otro local no puede reclamarlo) y requiere `DominioPropioHabilitado = true` del admin. |
| Qué se guarda en `Local` | `DominioTienda` (`varchar(120)`, nullable, único, minúsculas, sin `http://`, sin `www.`, sin barra), `DominioTiendaVerificado` (`bool`), `DominioPropioHabilitado` (`bool`), `MetaPixelId` (`varchar(30)`, solo dígitos 10–20), `GoogleAnalyticsId` (`varchar(30)`, formato `G-XXXXXXXXXX`). |
| Caddy on-demand TLS | `Caddyfile` suma bloque `:443` con `tls { on_demand }` y `on_demand_tls { ask http://api:8080/interno/dominio-valido }`. Ese endpoint solo responde `200` si el `domain` (o sin `www.`) está en `Locales` con `DominioPropioHabilitado = true`, `DominioTiendaVerificado = true` y tienda activa; si no, `404`. Así un dominio ajeno nunca obtiene certificado. |
| Resolución Host → tienda | En Angular, al arrancar (`APP_INITIALIZER` o servicio `DominioTiendaService`), si `location.hostname` no es el host principal (`tiendacaja.io` / `localhost`), llama a `GET /api/tienda-por-dominio` (lee `Host`). Si devuelve `{ alias }`, la app entra en **modo dominio propio**: `/` muestra la tienda, `/producto/:id` la ficha, `/carrito` el carrito, `/pedido/:codigo` el pedido, `/terminos`, `/devoluciones`, `/arrepentimiento`. Las rutas del panel (`/login`, `/caja`, `/admin`, etc.) redirigen a `/` (el panel solo vive en `tiendacaja.io`). |
| SEO y canónica | En dominio propio, `/sitemap.xml` lista **solo** esa tienda con URLs de su dominio. En `tiendacaja.io/sitemap.xml`, una tienda con dominio propio verificado no se duplica. `<link rel="canonical">` apunta al dominio propio cuando está activo. |
| Mercado Pago | `PagosPedidoTienda.IniciarPago`: si el local tiene dominio propio verificado y habilitado, la URL de vuelta (`back_urls`) usa `https://{DominioTienda}/pedido/{codigo}` en vez de `App:UrlWeb/tienda/{alias}/pedido/{codigo}`. El webhook sigue igual contra `App:UrlApi`. |
| Píxel Meta y GA4 | Se cargan dinámicamente en la tienda pública **solo** si el local tiene ID guardado. Eventos: `ViewContent` / `view_item` (ficha), `AddToCart` / `add_to_cart` (agregar), `InitiateCheckout` / `begin_checkout` (abrir carrito), `Purchase` / `purchase` (pedido creado, con importe y `ARS`). **Cero datos personales** (sin nombre, teléfono ni mail). |
| CSP en nginx | Habilitar solo `https://connect.facebook.net`, `https://www.facebook.com`, `https://www.googletagmanager.com`, `https://www.google-analytics.com` en `script-src`, `img-src` y `connect-src`. |

## Migración

`DominioPropioTienda`:

- `Locales.DominioTienda` (`varchar(120)`, nullable) + índice único parcial (`WHERE "DominioTienda" IS NOT NULL`).
- `Locales.DominioTiendaVerificado` (`boolean`, not null, default `false`).
- `Locales.DominioPropioHabilitado` (`boolean`, not null, default `false`).
- `Locales.MetaPixelId` (`varchar(30)`, not null, default `''`).
- `Locales.GoogleAnalyticsId` (`varchar(30)`, not null, default `''`).
- Semilla de ajuste en arranque: si no existe `Ajuste.PrecioDominioPropio`, crea `"5000"`.

## Dominio

`ServicioDominioTienda` (estático, un trabajo):

- `NormalizarDominio(string? valor)` → minúsculas, quita `https://`, `http://`, `www.`, ruta y espacios; valida formato de dominio válido (con punto, sin IP, sin `tiendacaja.io`, sin `localhost`, largo ≤ 120). Vacío devuelve `null`.
- `ValidarMetaPixel(string? valor)` → vacío o solo dígitos de 10 a 20 caracteres; si no, `ErrorNegocio`.
- `ValidarGoogleAnalytics(string? valor)` → vacío o `^G-[A-Z0-9]{6,20}$` (en mayúsculas); si no, `ErrorNegocio`.
- `ValidarPrecioExtra(int pesos)` → `>= 0` y `<= 1_000_000`; si no, `ErrorNegocio`.

## API

- **Admin (superusuario):**
  - `GET /admin/precios` suma `precioDominioPropio`.
  - `PUT /admin/precios/dominio-propio` (con clave maestra) guarda `Ajuste.PrecioDominioPropio`.
  - `PUT /admin/locales/{id}/dominio-propio` (con clave maestra) habilita/deshabilita `DominioPropioHabilitado`.
- **Panel Tienda (dueño y socio):**
  - `GET`/`PUT /tienda/configuracion` suma `metaPixelId`, `googleAnalyticsId`, `dominioTienda`, `dominioTiendaVerificado`, `dominioPropioHabilitado`, `precioDominioPropio`, `ipPublica`.
  - `POST /tienda/dominio/verificar` consulta DNS, distingue los 3 casos (otra IP / sin IP / nuestra IP), actualiza `DominioTiendaVerificado` y devuelve `{ verificado, estado, ipsEncontradas, mensaje }`.
- **Público / Interno:**
  - `GET /interno/dominio-valido?domain=...` (para Caddy `ask`, solo red interna).
  - `GET /tienda-por-dominio` (resuelve por `Host` → `{ alias }`, 404 si no existe).
  - `GET /tienda/{alias}` suma `metaPixelId` y `googleAnalyticsId` (solo si están cargados).

## Angular

- **Admin (`admin.component.ts`):** campo **Extra dominio propio ($ / mes)** en Precios (arranca en 5000) y acción por local para habilitar/deshabilitar el extra.
- **Config Tienda (`config-tienda.component.ts`):**
  - Sección **Publicidad (Meta Pixel y Google Analytics)** con `(?)`, inputs de Meta Pixel y GA4.
  - Sección **Dominio propio** con `(?)`, precio del extra leído del servidor, estado (no habilitado / pendiente de DNS / apuntando a otra web / verificado), input de dominio y botón **Verificar DNS**.
- **Servicio `medicion-tienda.service.ts`:** inyecta los scripts de Meta/GA4 una sola vez si hay ID y expone `verProducto`, `agregarCarrito`, `iniciarCheckout`, `compra`.
- **Servicio `dominio-tienda.service.ts` + rutas:** detecta si el host es un dominio propio y monta las rutas sin `/tienda/:alias`.

## Tests

`ServicioDominioTiendaTests`:

- `NormalizarDominio_quita_protocolo_www_y_pasa_a_minusculas`
- `NormalizarDominio_rechaza_ip_localhost_y_tiendacaja`
- `NormalizarDominio_vacio_devuelve_null`
- `ValidarMetaPixel_acepta_digitos_y_rechaza_letras`
- `ValidarGoogleAnalytics_acepta_formato_G_y_rechaza_invalido`
- `ValidarPrecioExtra_rechaza_negativo`

## Pasos

1. Dominio: campos en `Local`, constante `Ajuste.PrecioDominioPropio`, `ServicioDominioTienda` + tests xUnit.
2. Migración `DominioPropioTienda` + snapshot.
3. API: endpoints de admin (precio extra y habilitar por local), configuración de tienda, `POST /tienda/dominio/verificar`, `GET /interno/dominio-valido`, `GET /tienda-por-dominio`, ajuste de sitemap y vuelta de Mercado Pago.
4. Infra: `Caddyfile` con `on_demand_tls` y `nginx.conf` con CSP para Meta/Google.
5. Angular: Admin (precio y tilde por local), Config Tienda (píxel + dominio con `(?)`), `MedicionTiendaService`, `DominioTiendaService` y rutas en dominio propio.
6. Prueba: `dotnet test`, `ng build`, y prueba real con un dominio de prueba apuntado a la VPS.
7. Cierre: criterios en `backlog/100-...`, `History.md` y `Manual-de-usuario.md`.

## Fuera de este plan

- Registrar o renovar el dominio por el cliente.
- Mail `@sudominio`.
- Conversions API servidor a servidor de Meta y feed de Google Merchant.
