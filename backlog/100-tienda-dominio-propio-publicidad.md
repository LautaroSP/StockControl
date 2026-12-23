# Tienda: dominio propio y píxel para publicitar

- **Roles:** dueño y socio (configura) · comprador (navega en el dominio) · plataforma (habilita el extra)
- **Tipo:** panel de la tienda + dominio e infraestructura
- **Depende de:** 50 Tienda: panel, 70 Tienda: ofertas y ficha, 91 SEO, 38 Mercado Pago
- **Extra pago:** el dominio propio se vende como adicional sobre el abono. El píxel solo también sirve sobre la URL de TiendaCaja.

## Qué

Un solo beneficio vendible, «publicidad lista», en dos piezas:

1. **Píxel por tienda:** el local carga su Meta Pixel y/o su GA4 en Tienda › Configuración. La tienda pública dispara Ver contenido, Agregar al carrito, Iniciar compra y Compra, sin datos personales del comprador. Funciona igual en `tiendacaja.io/tienda/{alias}` y en el dominio propio.
2. **Dominio propio:** `www.sutienda.com.ar` muestra la misma tienda —catálogo, ficha, carrito y pedido— sin el prefijo `/tienda/{alias}`, hablando con la misma API. El dominio lo registra el cliente a su nombre; TiendaCaja solo administra el DNS delegado.

Hoy el cliente ya puede anunciar su URL de TiendaCaja en Meta/Google Ads, pero sin píxel no mide conversiones y el dominio compartido no se puede verificar por cliente.

## Reglas

- El registrante es el cliente. TiendaCaja nunca es titular: se lleva el dominio si se va, y la tienda sigue en `tiendacaja.io/tienda/{alias}`.
- Administración delegada: acceso delegado del registrador/DNS o nameservers a una zona DNS de la plataforma, en modo DNS puro (sin proxy CDN delante): `A @` y `www` a la IP del servidor.
- El dominio se activa solo si resuelve a la IP de la plataforma y no lo reclama otro local. Sin activar, hay estado visible en el panel y la URL de TiendaCaja sigue como siempre.
- Un solo `web` y una sola API para todos los dominios: Caddy emite certificado on-demand solo para dominios registrados y verificados (endpoint de validación `ask`), y el front resuelve la tienda por `Host` llamando a `/api` relativo, como hoy.
- En dominio propio solo se expone la tienda pública. El panel de TiendaCaja sigue únicamente en `tiendacaja.io`.
- URL canónica: el dominio propio si está activo. El `sitemap.xml` de ese dominio lista solo esa tienda.
- La vuelta de Mercado Pago vuelve al dominio propio si está activo. El webhook no cambia (servidor a servidor).
- Píxel: IDs con formato validado en el servidor, solo dueño y socio, ningún dato personal en los eventos (ni nombre, teléfono ni mail). CSP de nginx habilita solo los dominios de Meta/Google necesarios.
- Si el cliente deja de pagar el extra o el dominio deja de apuntar, `tiendacaja.io/tienda/{alias}` sigue andando.

## Criterios de aceptación

- [x] Tienda › Configuración guarda Meta Pixel y/o GA4 validados (dueño y socio); sin cargar, no se inyecta ningún script.
- [x] La tienda pública dispara los eventos de ver, agregar, iniciar compra y compra con importe y moneda, sin datos personales; también en `tiendacaja.io/tienda/{alias}`.
- [x] Se puede cargar un dominio propio, ver su estado y verificar que el DNS apunta al servidor; un dominio ya reclamado por otro local se rechaza.
- [ ] `sutienda.com.ar` (y `www` redirigido al apex) muestra catálogo, ficha, carrito y pedido de esa tienda, con HTTPS, sin prefijo `/tienda/{alias}` a la vista.
- [x] El carrito crea el pedido igual que hoy contra la misma API, y Mercado Pago vuelve al dominio propio.
- [x] Caddy solo emite certificado para dominios registrados y verificados; un dominio ajeno no obtiene certificado ni tienda.
- [ ] Sitemap y canónicas de `tiendacaja.io` no anuncian la tienda duplicada si el dominio propio está activo.
- [x] Test xUnit: normalización y validación de dominio, unicidad, formato de IDs de píxel/GA4. Requiere migración `DominioPropioTienda`.

## Fuera de v1

- Registrar o renovar el dominio por el cliente (lo compra él; la plataforma administra solo el DNS delegado).
- Mail propio `@sudominio` (MX, SPF, DKIM).
- Subdominio gratis `alias.tiendacaja.io`.
- Conversions API de Meta servidor a servidor, catálogo de Meta y feed de Google Merchant.
- Avisos de vencimiento del dominio en el registrador.
