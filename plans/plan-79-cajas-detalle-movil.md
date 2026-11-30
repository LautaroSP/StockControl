# Plan 79 · Cajas: detalle en el celular

Tarjeta: `backlog/79-cajas-detalle-movil.md`. Depende de 25 Consulta de cajas cerradas. Solo plan: no hay código en este cambio.

El listado de cierres (puesto, fecha, quién, tickets, total) es la tarjeta 78. Acá no se toca. Sí entra la lista de ventas de adentro del detalle (hora, total, método, Ver detalles) y el cuadro que abre Ver detalles.

## Resumen

En `cajas.component.ts`, al abrir un cierre aparece el panel de detalle. Abajo, «Ventas de esta caja» es una `table.data`: hora, total, método (y el badge Tienda online) y el botón Ver detalles. Ver detalles pone `venta` y abre `modal-back` con un `.modal` en línea `max-width: 520px` y, adentro, `sc-detalle-venta` más el botón Cerrar.

`.modal` de `styles.css` es `width: 100%` y `max-width: 420px`, sin alto máximo ni scroll. El `520px` en línea pisa ese tope. `.modal-back.show` centra con grilla. `table.data .btn` y `.num` van con `white-space: nowrap`. En un ancho chico la tabla de productos empuja el cuadro y, si la venta es alta, el centro de la grilla deja Cerrar fuera de la pantalla. La lista de ventas del detalle se sale por el mismo `nowrap`.

Esta tarjeta hace dos cosas, solo con CSS y clases, hasta 980 px (el mismo corte que ya usa el shell en `styles.css`):

1. El cuadro de la venta entra en la pantalla. Si el contenido es más alto, se scrollea adentro. La tabla de productos no se sale. Cerrar se ve entero.
2. La lista de ventas de esa caja (hora, total, método, Ver detalles) cabe en el ancho del panel.

En el escritorio el cuadro sigue en 520 px y la lista sigue en tabla.

## Decisiones

| Tema | Decisión |
|---|---|
| Corte | `@media (max-width: 980px)`. Por encima, el cuadro queda en 520 px y las dos tablas como hoy. |
| Clase del cuadro | Sacar el `max-width: 520px` en línea. Clase `modal-venta-caja` en ese `.modal`. En escritorio `max-width: 520px` (pisa el 420 de `.modal` por especificidad, sin `!important`). |
| Alto | Hasta 980 px, `max-height: calc(100dvh - 40px)` (el padding de 20 px del fondo, arriba y abajo) y `overflow-y: auto`. El cuadro entra; lo que sobra scrollea adentro. No se cambia `.modal-back` global: con el alto tope, centrar no recorta. |
| Cerrar | La fila del botón lleva clase `cierre-modal`. Hasta 980 px, `position: sticky; bottom: 0` y fondo `var(--panel)`, para que se vea entero mientras scrollea la venta. |
| Tabla de la venta | No se edita `detalle-venta.component.ts` (lo usa Informes, tarjeta 77). Hasta 980 px, solo bajo `.modal-venta-caja`: la tabla a `width: 100%` y `table-layout: fixed`; celdas con `overflow-wrap: anywhere` y `white-space: normal` (pisa `.num`). El costo del dueño sigue; no se oculta columna. |
| Lista de ventas | Clase `tabla-ventas-caja` solo en esa tabla del detalle. Hasta 980 px cada fila es un bloque (`tr` y `td` a `display: block; width: 100%`). Orden: hora, total, método, Ver detalles. El `thead` se oculta a la vista y queda en el DOM. El botón de esa tabla pierde el `nowrap`. Sin scroll horizontal (no usar `.tabla-scroll`). |
| Escritorio | Sin la media query, `tabla-ventas-caja` sigue siendo `table.data` de cuatro columnas. El cuadro no pasa de 520 px. |
| Colores | Solo variables que ya existen (`--panel`, `--line`, `--ink`, `--ink-soft`, `--table-head`, `--table-row`, `--table-hover`). Sin hex nuevo. El modo oscuro sale de esas variables. |
| Alcance del CSS | Reglas con `.modal-venta-caja` y `.tabla-ventas-caja`. No reescribir el `@media` del shell ni el `.modal` de 420 px del resto de pantallas. |
| Tests | Sin xUnit. No hay regla de dominio: es el ancho y el alto del cuadro. |

## Archivos

**Angular (`src/StockControl.Web/src/app/paginas/cajas.component.ts`)**
- En el `.modal` de la venta: clase `modal-venta-caja` y quitar el `style="max-width:520px"`.
- En la fila de Cerrar: clase `cierre-modal` (se mantiene `row`).
- En la tabla «Ventas de esta caja»: clase `tabla-ventas-caja` junto a `data`.
- Sin cambio de métodos, de la API ni del desglose por medio o usuario.

**CSS (`src/StockControl.Web/src/styles.css`)**
- `.modal-venta-caja { max-width: 520px; }` fuera de la media query.
- Un `@media (max-width: 980px)` propio, después de los estilos de `.modal`: alto, scroll, Cerrar sticky, tabla de `sc-detalle-venta` y filas en bloque de `tabla-ventas-caja`.

No se tocan `detalle-venta.component.ts`, `informes.component.ts`, el listado de cierres del mismo componente (la tabla de puesto / fecha / quién / tickets / total), WinForms ni la API.

## Pasos

1. **Clases.** En el template de cajas: `modal-venta-caja`, `cierre-modal` y `tabla-ventas-caja`. Sacar el ancho en línea del cuadro.
2. **Escritorio.** `.modal-venta-caja` con `max-width: 520px`. La lista de ventas sigue en columnas.
3. **Cuadro hasta 980 px.** Alto `calc(100dvh - 40px)`, scroll interno, Cerrar sticky con `var(--panel)`, tabla de productos a ancho fijo del cuadro y texto que parte adentro.
4. **Lista de ventas hasta 980 px.** Filas en bloque, botón que puede partir línea, sin scroll horizontal. El desglose y el listado de cierres sin esa clase, así no cambian.
5. **Revisión en el navegador.** 360 px y más de 980 px, tema claro y oscuro. Dueño (columna costo) y empleado. Una venta corta y una larga. Sin xUnit.
6. **Cierre de tarjeta.** Tildar criterios y actualizar History (abajo). Eso es al implementar, no en este plan.

## Tests

Sin xUnit. La tarjeta lo dice: es el ancho del cuadro, no hay regla nueva.

Revisión a mano en `/cajas`:

- [ ] ≤980 px (probar ~360): Ver detalles muestra el cuadro entero en la pantalla.
- [ ] Venta con muchas líneas: el cuadro no crece más que la pantalla; se scrollea adentro; Cerrar se ve entero, sin cortarse.
- [ ] La tabla de productos (nombre largo, cantidad × precio, costo si es dueño, subtotal, ahorro) no se sale del cuadro.
- [ ] La lista de ventas de la caja muestra hora, total, método y Ver detalles dentro del ancho. El badge Tienda online no empuja la fila afuera.
- [ ] \>980 px: el cuadro sigue en 520 px y la lista sigue en tabla de cuatro columnas.
- [ ] Informes: abrir una venta no cambia (mismo cuadro de 520 px, sin estas clases).
- [ ] El listado de cierres (tarjeta 78) se ve igual que antes de este cambio.
- [ ] Claro y oscuro: el cuadro y la fila de Cerrar usan `var(--panel)` y el resto de variables, sin color suelto.

## Criterios

Los de la tarjeta:

- [ ] En el celular, Ver detalles muestra la venta y Cerrar enteros.
- [ ] La lista de ventas de la caja no se sale de la pantalla.
- [ ] En el escritorio el cuadro no cambia.
- [ ] Sin test de dominio: es el ancho del cuadro, no hay regla nueva.

Además:

- [ ] Hasta 980 px la tabla de la venta no se sale del cuadro.
- [ ] El listado de cierres no se reestiliza en este cambio.
- [ ] Sin secretos en el diff. Sin hex nuevo: solo variables CSS.

## Fuera de alcance

- El listado de cierres, los filtros, Unificar y el desglose por medio o usuario. Eso del listado es la tarjeta 78.
- Informes (tarjeta 77): Reimprimir, Copiar al carrito, Anular y el cuadro de esa pantalla. Mismo `sc-detalle-venta`, otras clases.
- Editar `detalle-venta.component.ts` o el ticket.
- API, dominio, migraciones, permisos, xUnit.
- WinForms (`StockControl/`).
- Otros modales (siguen en `max-width: 420px`).
- Acordeón, ruta nueva o pantalla distinta para la venta.
- Cambiar el texto «Ver detalles» o «Cerrar».
- `Manual-de-usuario.md`: no hay un paso nuevo, solo entra en el celular.

## History

Al cerrar la tarjeta, en `backlog/History.md` (la fila ya existe; no se inserta otra ni se renumera):

1. Fila `#orden` 80 (tarjeta 79): estado **no** → **sí**, sin huecos.
2. **Siguiente** queda en la primera fila que siga en **no** con menor `#orden`. Si 73–78 siguen en no, Siguiente no pasa a esta.
3. Línea en el **Log**: `2026-MM-DD · 79 Cajas: detalle en el celular · sí · Hasta 980 px el cuadro de la venta entra y scrollea adentro, Cerrar se ve entero y la lista de ventas de la caja cabe en el ancho. Escritorio en 520 px. Sin xUnit.`
4. Tildar los criterios en `backlog/79-cajas-detalle-movil.md`.
