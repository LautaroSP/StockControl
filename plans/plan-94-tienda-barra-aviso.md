# Plan 94 · Tienda: barra de aviso arriba

Tarjeta: `backlog/94-tienda-barra-aviso.md`. Depende de 29 Tienda, 50 Tienda: panel, 54 Tienda: paleta. Solo plan: no hay código en este cambio.

## Resumen

Una franja angosta arriba de todo en la tienda pública, antes del banner (72), con un mensaje corto del local y un color de fondo elegido por el dueño. El texto va en blanco o negro según el contraste, con la misma regla de la 54. Se configura en Tienda › Configuración con vista previa.

## Decisiones

| Tema | Decisión |
|---|---|
| Dónde se guarda | Dos columnas en `Locales`: `MensajeBarraTienda` (texto, `""` por defecto) y `ColorBarraTienda` (hex, null por defecto). Sin entidad aparte. |
| Mensaje | Texto plano, tope 120. Trim. Saltos de línea pasan a un espacio (es una línea). Vacío o solo espacios = sin barra. |
| Color | Hex `#rrggbb` validado con `ServicioPaletaTienda.Normalizar`. Vacío = `var(--acento)` (el botón del local o el de TiendaCaja). |
| Color del texto | El servidor manda `textoClaro` con `ServicioPaletaTienda.TextoClaro(color)`; el front pone `#ffffff` o la tinta oscura. Sin color propio, texto blanco sobre el acento (como los botones). |
| Modo oscuro | El color elegido se respeta en los dos temas, como el banner: el texto se calcula contra ese fondo, así que siempre se lee. Sin color propio usa el acento del tema. |
| Dónde se ve | Catálogo (`tienda.component`), ficha (`ficha-producto-tienda`) y carrito (`carrito-tienda`). No en la página del pedido, ni en términos, devoluciones o arrepentimiento. |
| Tienda pausada o cerrada | No se muestra: el API manda `barra = null` si la vista no es catálogo (el mensaje suele hablar de promos o envíos). |
| Ancho | De punta a punta, igual que el banner: mismos márgenes negativos, también con el panel del carrito abierto. |
| Celular | El texto baja a dos líneas si no entra; no se corta ni se mueve. |
| Interacción | No es link, no se cierra, no rota. Sin HTML del usuario: Angular interpola texto. |
| Quién configura | Dueño y socio, en el mismo `PUT /configuracion/tienda`. El empleado no. |

## Migración

`BarraAvisoTienda`:

- `Locales.MensajeBarraTienda` `varchar(120)` not null default `''`.
- `Locales.ColorBarraTienda` `varchar(7)` null.
- `AppDbContext` con `HasMaxLength` (constantes del dominio) y snapshot EF.

## Dominio

`ServicioBarraAvisoTienda` (estático, como `ServicioPoliticasDevolucion`):

- `LargoMaximo = 120`.
- `Asignar(Local local, string? mensaje, string? color)` — limpia el mensaje (saltos a espacio, trim), rechaza más de 120 con `ErrorNegocio`, normaliza el color con `ServicioPaletaTienda.Normalizar`. Valida todo antes de tocar el local: si algo falla, no cambia nada.
- `Tiene(Local)` — hay mensaje.
- `TextoClaro(Local)` — `ServicioPaletaTienda.TextoClaro(local.ColorBarraTienda)`; sin color, `true` (blanco sobre el acento).

`Local.cs`: `MensajeBarraTienda` (`""`) y `ColorBarraTienda` (`string?`).

## API

- Contrato `TiendaPedido` (`Contratos/Pedidos.cs`): `MensajeBarra` con `[MaxLength(ServicioBarraAvisoTienda.LargoMaximo)]` y `ColorBarra` con `[MaxLength(ServicioPaletaTienda.Largo)]`.
- `GET /configuracion/tienda`: suma `mensajeBarra` y `colorBarra`.
- `PUT /configuracion/tienda`: `ServicioBarraAvisoTienda.Asignar(local, pedido.MensajeBarra, pedido.ColorBarra)` junto a los otros `Asignar`.
- `GET /tienda/{alias}`: suma `barra`:
  - `catalogo && Tiene(local)` → `{ mensaje, color, textoClaro }`.
  - si no → `null`.
- La ficha y el carrito ya piden `GET /tienda/{alias}`: no hace falta otro endpoint.

## Angular

**Componente nuevo** `barra-aviso-tienda.component.ts` (`sc-barra-aviso-tienda`), un solo trabajo:

- Input `barra: BarraAvisoTiendaDto | null`. Sin barra no renderiza nada.
- `<p class="tienda-barra-aviso" role="note">` con `[style.background]` = color o `var(--acento)` y `[style.color]` = blanco o tinta oscura.

**Páginas**: va como primer hijo de `.tienda`, antes de la cabecera y del banner, en `tienda.component`, `ficha-producto-tienda.component` y `carrito-tienda.component`.

**CSS** (`styles.css`, junto a `.tienda-banner`):

- `.tienda-barra-aviso`: `margin: 0 -6vw`, padding chico, centrado, `font-size: 13px`, `font-weight: 600`, `line-height: 1.35`, `overflow-wrap: anywhere`.
- Mismos `margin-right` negativos que `.tienda-banner` con `.tienda-con-carrito` (escritorio y `max-width: 800px`).
- Si hay barra y banner, el banner no deja hueco arriba.

**Configuración** (`config-tienda.component.ts`): sección «Barra de aviso», arriba de la paleta:

- Input de texto `maxlength="120"` con contador `N / 120`. Hint: «Ej.: Envío gratis desde $ 30.000 · Abrimos el domingo. Vacío = sin barra».
- Color: input hex + `type="color"`, como los de la paleta. Botón «Usar el color de los botones» (vacía el color).
- Vista previa: la barra con el texto (o un ejemplo gris si está vacío) y el color de texto calculado con `textoClaro()` de `paleta.ts`.
- Se guarda con el resto del formulario (mismo PUT).

**API client** (`api.service.ts`): `BarraAvisoTiendaDto` y `barra` en `TiendaPublicaDto`; `mensajeBarra` y `colorBarra` en el DTO de configuración.

## Tests

`ServicioBarraAvisoTiendaTests`:

- `Asignar_vacio_deja_sin_barra`
- `Asignar_recorta_espacios`
- `Asignar_pasa_saltos_de_linea_a_espacio`
- `Asignar_rechaza_mensaje_de_mas_de_120`
- `Asignar_rechaza_color_invalido_y_no_cambia_nada`
- `Asignar_vacia_el_color_si_viene_vacio`
- `TextoClaro_es_blanco_sobre_fondo_oscuro`
- `TextoClaro_es_oscuro_sobre_fondo_claro`
- `TextoClaro_sin_color_es_blanco`

La barra en pantalla es UI: sin test de dominio.

## Pasos

1. Dominio: `Local` + `ServicioBarraAvisoTienda` + tests.
2. Migración `BarraAvisoTienda` + snapshot.
3. API: contrato, GET/PUT de configuración, `barra` en la tienda pública.
4. Angular: componente, tres páginas, CSS, sección de configuración, DTOs.
5. Prueba en el navegador: sin mensaje (no hay barra), con mensaje y sin color (acento), color claro (texto oscuro), color oscuro (texto blanco), modo oscuro, 360 px con texto largo, carrito abierto en escritorio, tienda pausada (sin barra).
6. Cierre: criterios tildados en la tarjeta, History (estado, Siguiente → 95, Log), una línea en `Manual-de-usuario.md` (Tienda › Configuración).

## Fuera de este plan

- Varios mensajes que rotan.
- Link en la barra, fechas de inicio y fin, botón para cerrarla.
- Mostrarla en la página del pedido o en las páginas legales.
- Íconos o emojis elegidos por el dueño (si los escribe en el texto, salen como texto).
