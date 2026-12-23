# Plan 97 · Tienda: recomendados y «Sumalo a tu pedido»

Tarjeta: `backlog/97-tienda-recomendados-sumalo.md`. Depende de 37 Carrito y pedido, 72 Banner y destacados. Solo plan: no hay código en este cambio.

## Resumen

Reutiliza los **Destacados** (72, hasta 10 publicados) sin agregar columna en Productos ni migración. Además del carrusel del catálogo, salen en dos lugares:

- **Carrito** (`/tienda/{alias}/carrito`): caja «¡Sumalo a tu pedido!» arriba del total, con hasta 3 que no estén en el carrito y tengan stock. Un toque suma 1.
- **Ficha del producto**: fila «También te puede interesar» abajo del producto, con hasta 4, sin el que se está viendo.

## Decisiones

| Tema | Decisión |
|---|---|
| Qué productos salen | Los mismos **Destacados** de la 72 (`Producto.Destacado`, tope 10 publicados). Sin campo ni columna nueva. |
| Migración | **Ninguna.** |
| Carrito: quién filtra | El **servidor**, en la cotización (`POST /tienda/{alias}/carrito`): ya recibe los ítems del carrito y sabe el stock. Devuelve `sugeridos` (hasta 3) sin los que están en el carrito (cualquier talle) y sin stock. |
| Ficha: quién filtra | `GET /tienda/{alias}` ya trae `destacados` (hasta 10, con precio de tienda). La ficha saca el producto actual y muestra hasta 4. Sin endpoint nuevo. |
| Precio | `AProductoTienda`: precio de tienda con la oferta «también en la tienda» si corre. Tachado y etiqueta de oferta como en el catálogo. |
| Agregar desde el carrito | Suma 1 con `CarritoTiendaService.poner` y vuelve a cotizar. El sugerido desaparece porque ya está en el carrito. |
| Indumentaria | No se agrega directo: el botón dice «Elegir talle» y abre la ficha. |
| Panel lateral del carrito | No lleva la caja en v1: va en la página del carrito. La 99 la pone en el paso 3. |
| Sin destacados disponibles | No hay caja ni fila. |

## Dominio

Servicio nuevo `ServicioRecomendadosTienda` (un trabajo: elegir qué sugerir a partir de los destacados):

- `MaximoEnCarrito = 3`, `MaximoEnFicha = 4`.
- `ParaCarrito(IEnumerable<ProductoTienda> destacados, IEnumerable<int> idsEnCarrito)` — saca los que están en el carrito y los sin stock; tope 3.
- `ParaFicha(IEnumerable<ProductoTienda> destacados, int idProductoActual)` — saca el actual; tope 4.

## API

- `POST /tienda/{alias}/carrito` (cotizar): carga los destacados del local con `ServicioCatalogoTienda.Destacados` (reutilizando la misma proyección `AProductoTienda` que `GET /tienda/{alias}`) y suma `sugeridos = ServicioRecomendadosTienda.ParaCarrito(destacados, idsEnCarrito)` a la respuesta.
- `GET /tienda/{alias}` no cambia: ya devuelve `destacados`.

## Angular

- **API client** (`api.service.ts`): suma `sugeridos?: ProductoTiendaDto[]` en `CotizacionTiendaDto`.
- **Carrito** (`carrito-tienda.component.ts`): en el resumen, arriba de los totales, la caja «¡Sumalo a tu pedido!» si `cotizacion.sugeridos?.length`. Cada sugerido: foto chica (link a la ficha), nombre, precio (tachado si hay oferta), botón **+ Agregar** o **Elegir talle**. Deshabilitado mientras `enviando`.
- **Ficha** (`ficha-producto-tienda.component.ts`): sección «También te puede interesar» debajo del artículo, con hasta 4 destacados sin el producto actual (foto con link a la ficha, nombre, precio, Agregar o Elegir talle). Cambia `ngOnInit` para escuchar `ruta.paramMap` así al tocar otro producto la ficha recarga bien.
- **Configuración** (`config-tienda.component.ts`) y **Productos** (`productos.component.ts`): actualizar el texto de ayuda de Destacado para indicar que también salen en el carrito y en la ficha.
- **CSS**: `.tienda-sumalo` (caja con borde del acento, fondo suave con `color-mix`) y fila de la ficha. Solo variables de color: paleta y modo oscuro.

## Tests

`ServicioRecomendadosTiendaTests`:

- `ParaCarrito_saca_los_que_ya_estan_en_el_carrito`
- `ParaCarrito_saca_los_sin_stock`
- `ParaCarrito_devuelve_hasta_tres`
- `ParaCarrito_sin_destacados_devuelve_vacio`
- `ParaFicha_saca_el_producto_actual_y_devuelve_hasta_cuatro`

## Pasos

1. Dominio: `ServicioRecomendadosTienda` + tests xUnit.
2. API: `sugeridos` en `POST /tienda/{alias}/carrito`.
3. Angular: DTO, caja en carrito, fila en ficha (con `paramMap`), texto de ayuda en Productos/Configuración, CSS.
4. Cierre: criterios, History, una línea en `Manual-de-usuario.md`.

## Fuera de este plan

- Columna o lista separada de recomendados.
- Recomendados por producto (este va con aquel).
- Precio especial solo en el carrito.
- La caja en el panel lateral del carrito.
