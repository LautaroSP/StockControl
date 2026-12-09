# SEO: tiendas en Google y landing

- **Roles:** visitante, comprador (tiendas públicas)
- **Tipo:** sitio público + API
- **Depende de:** 63 Landing y SEO, 29 Tienda, 70 Ficha de producto, 56 Tiendas cerca

## Qué

Hoy el marketing de StockControl tiene meta, sitemap de páginas fijas y robots. Las tiendas de los locales casi no entran al índice de Google: no están en el sitemap, el HTML de Open Graph solo lo ven WhatsApp y redes (no Googlebot), y la ficha de producto no arma meta propia.

Dos frentes en la misma tarjeta:

1. **StockControl** (landing / FAQs): que las búsquedas de “punto de venta”, “gestor de stock”, “abrir tienda online” encuentren texto y meta alineados.
2. **Tiendas de los locales** (`/tienda/{alias}` y fichas): que Google las descubra y lea nombre, lugar y producto, sin pretender que la home de StockControl rankee por “aire acondicionado”.

## Reglas

### Sitemap

- El `sitemap.xml` sigue con las rutas públicas de siempre.
- Suma cada tienda con vista catálogo: `/tienda/{alias}`. Mismas condiciones que una persona que abre el link (activa, alias, no pausada, abono y gestión al día, CUIT si aplica). No hace falta que esté en `/tiendas`.
- Suma fichas `/tienda/{alias}/producto/{id}` de productos publicados de esas tiendas. Tope razonable por corrida (p. ej. 5.000 URLs en total o sitemap partido); sin costo ni stock en el XML.
- Pedidos, panel y login siguen fuera. `robots.txt` no cambia la idea de la 63.

### HTML para rastreadores (tienda y ficha)

- Extender el mapa de nginx: además de WhatsApp/Facebook/etc., **Googlebot** y **Bingbot** van al HTML de la API (no al `index.html` vacío del SPA).
- `/tienda/{alias}`: título con nombre del local; descripción con dirección o ciudad si hay, y “pedí online”; `og:url`; logo si hay. El cuerpo tiene un enlace a la tienda (como hoy). Personas normales siguen al SPA.
- `/tienda/{alias}/producto/{id}`: mismo esquema; título `nombre del producto · nombre del local`; descripción corta (campo del producto o frase con precio); imagen del producto si hay. 404 si la tienda o el producto no se muestran.
- Reusar o extender `ServicioOpenGraphTienda` / endpoints `/compartir/...`. Rate limit de tienda. Cache corto como hoy.

### Landing y FAQs (StockControl)

- Meta description y, donde quepa sin forzar, copy de la landing y de las FAQs: **punto de venta**, **gestor de stock**, **abrir tienda online**, **sistema de caja** (español de Argentina).
- `og:image` en `index.html` (imagen fija del producto, en el sitio).
- Título de la ficha en el SPA: `producto · local` (alineado al HTML del rastreador). Actualizar `meta name="description"` al entrar a tienda y a ficha; al salir, restaurar.

## Criterios de aceptación

- [x] El sitemap lista las tiendas en catálogo y las fichas publicadas (con tope); no lista pedidos ni el panel.
- [x] Googlebot y Bingbot en `/tienda/{alias}` reciben HTML con título, descripción y `og:*` del local; una persona sigue viendo el SPA.
- [x] Igual para `/tienda/{alias}/producto/{id}` con producto, local e imagen si hay.
- [x] Landing/FAQs y meta description usan de forma natural punto de venta, gestor de stock, abrir tienda online y sistema de caja.
- [x] `index.html` tiene `og:image`.
- [x] En el SPA, tienda y ficha actualizan título y description; la ficha usa `producto · local`.
- [x] Tests xUnit del sitemap (tiendas/fichas que entran y que no) y del HTML de compartir (tienda y producto; 404).

## Fuera de v1

- Páginas nuevas solo de keyword (`/punto-de-venta`, etc.).
- JSON-LD (`SoftwareApplication`, `LocalBusiness`, `Product`).
- `canonical` en todas las rutas.
- Google Search Console, Ads ni promesas de posición.
- SSR completo del Angular.
- La 57 (buscar producto en `/tiendas`): otro trabajo; esta tarjeta no la implementa.
