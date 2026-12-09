# Plan 91 · SEO: tiendas en Google y landing

Tarjeta: `backlog/91-seo-tiendas-y-landing.md`. Depende de 63, 29, 70 y 56. Solo plan: no hay código en este cambio.

## Resumen

Tres piezas:

1. **Sitemap con tiendas y fichas.** La API ya arma `sitemap.xml` con rutas fijas. Suma `/tienda/{alias}` de cada tienda en catálogo y `/tienda/{alias}/producto/{id}` de sus publicados, con tope.
2. **HTML para buscadores.** nginx ya manda WhatsApp y redes a `/api/compartir/tienda/{alias}`. Suma Googlebot y Bingbot, y la ficha de producto. El HTML pasa de “solo Open Graph” a tener contenido real (nombre, dirección, productos con link).
3. **Landing y SPA.** Copy con punto de venta / gestor de stock / abrir tienda online, `og:image`, y meta description que cambia en tienda y ficha.

## Decisiones

| Tema | Decisión |
|---|---|
| Qué tienda entra al sitemap | `ServicioTienda.Vista(...) == catalogo`, con gestión vencida y CUIT. Igual que la ficha. No exige `AparecerEnTiendas` ni ubicación. |
| Qué producto entra | `Publicables` + `Publicado`, de una tienda que entra. Mismo criterio que `ServicioCatalogoTienda.Publicados`. |
| Tope | 500 fichas por tienda y 5.000 URLs en total (rutas fijas + tiendas + fichas). Un solo archivo (Google acepta 50.000). Orden: tiendas por `IdLocal`, fichas por `Id`. Si se pasa, se corta: primero entran todas las tiendas. |
| `lastmod` | No va. |
| Cache del sitemap | `Cache-Control: public, max-age=3600`. Rate limit `api` como hoy. |
| Lectura entre locales | Función nueva `tiendas_sitemap(corte_gestion)` `SECURITY DEFINER` (como `tiendas_publicas`, sin el filtro de mapa ni de ubicación). Con esos ids, `alcance.PermitirLectura(ids)` + `Aplicar` y EF lee `Productos` y `ConfiguracionesFiscales`. No se duplica la regla de publicables en SQL. |
| Bots en nginx | Suma `Googlebot`, `Google-InspectionTool` (prueba de Search Console) y `bingbot`. Los de vista previa siguen. |
| `meta refresh` | **Sale** del HTML de compartir. Con Googlebot apunta a la misma URL y parece una redirección en bucle. Va `<link rel="canonical">` y el link visible. Los bots de vista previa no siguen el refresh, así que no cambia nada para WhatsApp. |
| Contenido del HTML | Tienda: `h1` nombre, dirección y horario si hay, hasta 50 publicados con link a su ficha y precio. Ficha: `h1` producto, precio (el de `AProductoTienda`, con oferta de tienda), descripción si hay, link a la tienda. Es el mismo contenido que ve una persona: no es cloaking. |
| Título de ficha | `Producto · Local` en el HTML del bot y en el SPA. |
| Descripción | Tienda: «Pedí online en {nombre}. {dirección}.» Ficha: descripción del producto o «{producto} a $ {precio} en {local}. Pedí online.» Se corta a 160 caracteres. |
| Carrito | `robots.txt` suma `Disallow: /tienda/*/carrito`. Términos y arrepentimiento de la tienda quedan permitidos, pero no van al sitemap. |
| `og:image` del landing | Imagen fija 1200 × 630 en `public/` (marca StockControl sobre el verde). Hay que armarla en el paso 4. |

## Migración

`SitemapTiendas`: función `tiendas_sitemap(corte_gestion timestamptz)` `SECURITY DEFINER`, `GRANT EXECUTE ... TO PUBLIC`. Devuelve las mismas columnas que usa `EndpointsTiendasCerca.ALocal` para calcular la vista (`IdLocal`, `Alias`, `Nombre`, `Direccion`, `Horario`, `Activo`, `EstadoTienda`, `EstadoAbono`, `Vence`, `EstadoSuscripcion`, `GestionVencida`, `Logo`). `WHERE "Activo" AND "AliasTienda" IS NOT NULL AND "EstadoTienda" <> 'inactiva'`. `Down` hace `DROP FUNCTION`. No cambia el snapshot (sin tablas ni columnas).

## Dominio

**`ServicioSitemap`** (se edita):

- `RutasPrivadas` suma `/tienda/*/carrito`.
- `Sitemap(host, IEnumerable<string> rutasTienda)`: rutas fijas + las de tienda, con `Base(host)`.
- `RutasTienda(IEnumerable<TiendaSitemap> tiendas, DateTimeOffset ahora)`: filtra por `Vista == catalogo`, arma `/tienda/{alias}` y `/tienda/{alias}/producto/{id}` y aplica los topes. `TiendaSitemap` es un record con `Local`, `GestionVencida`, `TieneCuit` e `IdsProducto`.
- Constantes `MaximoFichasPorTienda = 500` y `MaximoUrls = 5000`.

**`ServicioOpenGraphTienda`** (se edita):

- `Html(titulo, descripcion, urlCanonica, imagen, cuerpo)` escapa todo, arma `title`, `meta description`, `og:*`, `canonical` y el cuerpo. Sin `meta refresh`.
- `Tienda(local, url, logo, productos)` y `Producto(producto, nombreLocal, url, urlTienda, imagen)`. Arman título, descripción y cuerpo, y llaman a `Html`.
- `Descripcion(texto)` corta a 160 sin partir una palabra.

## API

- `GET /sitemap.xml` (`Program.cs`): pasa a `async`. `tiendas_sitemap` con `SqlQuery`, `PermitirLectura`, `Aplicar`, después `ConfiguracionesFiscales` y los ids publicables de esos locales en una consulta (`IdLocal`, `Id`). Llama a `RutasTienda` y a `conSitemap`. Conviene moverlo a `Tienda/EndpointsSitemap.cs` para no inflar `Program.cs`.
- `GET /compartir/tienda/{alias}` (`EndpointsOpenGraphTienda`): suma CUIT a la vista, igual que la ficha. Hasta 50 publicados (`Publicados` sin búsqueda, orden por nombre) con `AProductoTienda`. Llama a `ServicioOpenGraphTienda.Tienda`.
- `GET /compartir/tienda/{alias}/producto/{id}` nuevo: misma validación que `GET /tienda/{alias}/productos/{id}`. Imagen: primera de `ImagenesProducto` → `/api/tienda/{alias}/imagenes/{id}`; si no hay, el logo. 404 igual que la ficha.
- Las dos con `RequireRateLimiting("tienda")` y `Cache-Control: public, max-age=300`.

## nginx (`src/StockControl.Web/nginx.conf`)

- `map $http_user_agent $es_rastreador`: suma `Googlebot|Google-InspectionTool|bingbot`.
- `location` nueva para `^/tienda/([a-z0-9-]+)/producto/([0-9]+)/?$` con el mismo `if ($es_rastreador)` → `/api/compartir/tienda/$1/producto/$2`.
- `sub_filter` de `__ORIGEN__` en el HTML del SPA (`sub_filter_once off`). Detrás de Caddy, `$scheme` puede llegar `http`: usar `$http_x_forwarded_proto` si viene, si no `$scheme`.

## Angular

**`index.html`**: `meta description` con punto de venta / gestor de stock / tienda online. `og:image` con URL absoluta (Open Graph no acepta relativa). El dominio no va en el repo (63): `index.html` lleva `__ORIGEN__/og-stockcontrol.png` y nginx lo reemplaza con `sub_filter '__ORIGEN__' '$scheme://$host'` en `location = /index.html` y en el `location /` del SPA. `twitter:card` = `summary_large_image`.

**Landing** (`landing.component.ts`):

- Bajada de la marca: «Punto de venta, stock y tienda online».
- `document.title`: «StockControl — punto de venta, stock y tienda online».
- Título de features: «Sistema de caja, gestor de stock y tienda online».
- Sin relleno de palabras: cada término va donde describe algo real.

**FAQs** (`preguntas.component.ts`): dos preguntas nuevas con respuesta real.

- «¿Sirve como punto de venta?» Caja en el navegador, lector de código, varios puestos, ticket, Mercado Pago (QR y Point), cierre de caja.
- «¿Cómo abro mi tienda online?» Elegís un alias en Tienda › Configuración, publicás productos desde Productos y compartís el link o el QR. Incluida en el abono; gestión por pedido.

**Tienda y ficha** (`tienda.component.ts`, `ficha-producto-tienda.component.ts`):

- `Meta` de Angular: al cargar, `description` con el mismo texto que el HTML del bot. Al salir, la que había.
- Ficha: `document.title = producto · local` (hoy solo el producto). Hoy la tienda y el producto llegan en dos pedidos: el título se arma cuando están los dos.

## Pasos

1. **Dominio + tests.** `ServicioSitemap.RutasTienda`, topes y robots; `ServicioOpenGraphTienda` con descripción, canonical, cuerpo y sin refresh.
2. **Migración** `SitemapTiendas`.
3. **API.** Sitemap con tiendas (`EndpointsSitemap`), compartir tienda con productos, compartir producto.
4. **nginx + Angular.** Bots y ruta de ficha. `index.html`, `og:image`, landing, FAQs, meta en tienda y ficha.
5. **Prueba.**
   - `curl /sitemap.xml`: entran una tienda en catálogo y sus publicados; no entran una pausada, una con abono vencido, una sin CUIT ni un producto sector.
   - `curl -A "Googlebot" /tienda/{alias}` y `/tienda/{alias}/producto/{id}`: HTML con título, descripción, canonical y productos. Sin el `-A`, el SPA.
   - Link de tienda en WhatsApp: sigue la vista previa con logo.
   - Prueba de resultados enriquecidos / Inspección de URL en Search Console cuando esté en producción.
6. **Cierre.** Criterios, History, una línea en el manual (las tiendas abiertas aparecen en buscadores; la pausada no).

## Tests

`ServicioSitemapTests` (se suman):

- `Sitemap_incluye_tienda_en_catalogo_y_sus_fichas`
- `Sitemap_no_incluye_tienda_pausada_ni_cerrada`
- `Sitemap_no_incluye_tienda_sin_cuit_ni_con_gestion_vencida`
- `Sitemap_corta_fichas_por_tienda_en_el_tope`
- `Sitemap_corta_en_el_maximo_de_urls_con_las_tiendas_primero`
- `Robots_bloquea_el_carrito_de_la_tienda`

`ServicioOpenGraphTiendaTests` (archivo nuevo; mover ahí los dos de `ServicioTiendaOfertasTests`):

- `Tienda_arma_titulo_descripcion_y_canonical`
- `Tienda_lista_productos_con_link_a_la_ficha`
- `Producto_titulo_es_producto_y_local`
- `Producto_sin_descripcion_usa_precio_y_local`
- `Descripcion_corta_a_160_sin_partir_palabra`
- `Html_no_tiene_meta_refresh`
- Los dos que ya existen (escape y logo).

El filtro de publicables ya tiene tests en el catálogo; no se repiten.

## Riesgos

- **Sitemap lento con muchas tiendas.** Dos consultas y un tope de 5.000. Con cache de 1 h alcanza para v1. Si crece, sitemap índice partido por tienda.
- **HTML del bot distinto del SPA.** Tiene que mostrar lo mismo (nombre, precio, productos). Si el SPA cambia el precio (oferta), el HTML usa el mismo `AProductoTienda`.
- **Google ya corre JavaScript.** El HTML del bot le ahorra el render y asegura título y descripción; no es obligatorio para indexar, pero sin él la tienda tarda más y puede salir con el título genérico.

## Fuera de este plan

- Páginas por keyword (`/punto-de-venta`, etc.).
- JSON-LD.
- `canonical` en las rutas del SPA (solo en el HTML del bot).
- Sitemap índice partido.
- Search Console y Ads (es configuración, no código).
- SSR de Angular.
