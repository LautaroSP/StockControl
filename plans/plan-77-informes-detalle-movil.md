# Plan 77 · Informes: el detalle de la venta cabe en el celular

Tarjeta: `backlog/77-informes-detalle-movil.md`. Depende de 10 Informes de ventas. Solo plan: no hay código en este cambio.

## Resumen

En Informes, abrir una venta muestra un cuadro fijo (`informes.component.ts`, modal de detalle). El fondo es `.modal-back` (`position: fixed`, `display: grid`, `place-items: center`, padding 20 px). El cuadro es `.modal` con `width: 100%` y, en línea, `max-width: 520px`. Adentro van el título, `sc-detalle-venta` (tabla Producto, Cant × Precio, Costo si es dueño, Subt) y una fila `.row` con Reimprimir, Copiar al carrito, Anular (solo dueño) y Cerrar.

En el celular el cuadro se corta. La grilla centra el ítem y el mínimo del ítem es el contenido: la tabla, con `.num { white-space: nowrap }`, ensancha el cuadro más que la pantalla, y si la venta es alta el centro recorta arriba y abajo. El fondo fijo no scrollea. Los botones quedan en esa fila ancha y se van con el recorte. `.row` ya tiene `flex-wrap: wrap`, pero no llega a pasar de línea porque el padre creció con la tabla.

Esta tarjeta solo acomoda ese cuadro:

1. Hasta 980 px entra en la pantalla. Si es más alto, se scrollea adentro del cuadro.
2. La tabla no se sale del cuadro.
3. Los botones se ven enteros y pasan de línea si no entran juntos.
4. Por encima de 980 px el cuadro sigue en hasta 520 px, como ahora.

No hay regla de dominio nueva. Sin xUnit.

## Decisiones

| Tema | Decisión |
|---|---|
| Alcance | Solo el modal de detalle de Informes. Una clase en ese cuadro (por ejemplo `modal-venta`). No se toca el `.modal` genérico ni el de Cajas, que usa el mismo `sc-detalle-venta` y el mismo `max-width: 520px` en línea (eso es la 79). |
| Tope de 520 px | Sacar el `style="max-width:520px"`. Una clase después de `.modal` deja `max-width: min(520px, 100%)`. En escritorio sigue en 520 px. En una pantalla más chica no pasa del fondo. Sin `!important`: el estilo en línea ganaría a la media query. |
| Por qué se corta | El ítem de la grilla no encoge (`min-width` / `min-height` automáticos). En el cuadro de la venta: `min-width: 0` y, hasta 980 px, `min-height: 0`. |
| Alto | Hasta 980 px, `max-height: 100%` del fondo (el padding de 20 px ya está) y `overflow: auto`. El scroll es del cuadro, no de la página. Título, tabla y botones van en ese scroll. Los botones no se fijan abajo. Por encima de 980 px no se agrega tope de alto. |
| Corte | El mismo que ya usa el panel: `@media (max-width: 980px)`. No un corte nuevo. |
| Tabla | No se cambia el template de `sc-detalle-venta` (lo comparte Cajas). El CSS cuelga de la clase del cuadro. El host `sc-detalle-venta` pasa a bloque con `max-width: 100%` y `min-width: 0` solo ahí. La tabla queda en `width: 100%`. El nombre del producto puede partirse (`overflow-wrap` en la primera columna). Los importes siguen en una línea. Hasta 980 px se achica el padding de esas celdas para que Producto, Cant × Precio, Costo y Subt entren. El caso justo es el dueño (columna Costo). |
| Si igual sobra | El `overflow: auto` del cuadro contiene lo que sobre. Nada pinta fuera de la pantalla. No hace falta una segunda barra horizontal de la página. |
| Botones | No se rehace `.row` global. Al dejar de ensanchar el cuadro, el `flex-wrap` que ya tiene pasa Reimprimir, Copiar al carrito, Anular y Cerrar a la línea de abajo. En esa fila, cada botón con `max-width: 100%` para que la etiqueta se vea entera. Siguen siendo botones completos, no texto cortado. |
| Empleado | Sin Costo ni Anular. El mismo CSS; no hay rama aparte. |
| Color | Sin colores nuevos. El cuadro ya usa `var(--panel)` y la tabla las variables de fila. El velo del fondo queda como está. Claro y oscuro salen de las variables de la tarjeta 23. No se toca el borde fijo de `.btn-danger`. |
| Escritorio | Por encima de 980 px: ancho hasta 520 px, tabla y botones como hoy, sin scroll interno nuevo. |

## Archivos

**Angular y CSS (`src/StockControl.Web/src/`)**

- `app/paginas/informes.component.ts`: en el modal de detalle (el de `@if (detalle)`), sacar el `max-width: 520px` en línea y poner la clase del cuadro. No mover botones ni columnas.
- `styles.css`: la clase junto a `.modal` / `.modal-back`, y el bloque `max-width: 980px` con alto, scroll, tabla y botones. Solo con variables que ya existen.

No se abre `detalle-venta.component.ts` si el CSS del padre alcanza. No se toca la API, el dominio ni `StockControl/` (WinForms).

## Pasos

1. **Clase del cuadro.** En el modal de detalle de Informes, reemplazar el ancho en línea por la clase. Escritorio: hasta 520 px, igual que ahora.
2. **Que entre.** Hasta 980 px: `min-width: 0`, `min-height: 0`, `max-height: 100%`, `overflow: auto`. El cuadro no puede ser más ancho que el fondo ni más alto que la pantalla.
3. **Tabla.** Host y tabla limitados al cuadro. Nombre que parte. Padding más chico solo en esa tabla y solo hasta 980 px. Costo sigue visible para el dueño.
4. **Botones.** La fila pasa de línea dentro del cuadro. Reimprimir, Copiar al carrito, Anular y Cerrar se leen enteros.
5. **Cierre.** Mirar en el navegador a 360 px, en 980 px y por encima de 980 px, tema claro y oscuro, con una venta corta y una larga, como dueño y como empleado. Tildar criterios y actualizar History.

## Tests

Sin xUnit. La tarjeta es el ancho del cuadro: no hay caso de uso nuevo en el dominio.

Comprobar a mano:

- A 360 px, abrir una venta muestra el cuadro entero en la pantalla. Una venta con muchas líneas scrollea adentro; el fondo de la página no se lleva la tabla ni los botones.
- La tabla muestra producto, cantidad, precio, costo (dueño) y subtotal sin salirse del cuadro. Un nombre largo parte adentro de la celda.
- Reimprimir, Copiar al carrito, Anular y Cerrar se ven enteros. Si no entran en una línea, bajan a la siguiente.
- El empleado no ve Costo ni Anular, y el cuadro igual entra.
- A más de 980 px el cuadro sigue en hasta 520 px, sin el scroll ni el padding chico del celular.
- Tema claro y oscuro: el cuadro usa el panel del tema. Sin color nuevo en el diff.

## Criterios

Los de la tarjeta:

- [ ] En el celular, abrir una venta muestra el detalle y los botones enteros.
- [ ] En el escritorio el cuadro no cambia.
- [ ] Sin test de dominio: es el ancho del cuadro, no hay regla nueva.

Además:

- [ ] Hasta 980 px, si el contenido es alto, el scroll es interno.
- [ ] La tabla no se sale del cuadro.
- [ ] Los botones pasan de línea si no entran juntos.
- [ ] Colores solo por variables CSS; claro y oscuro.
- [ ] Sin secretos en el diff.

## Fuera de alcance

- El listado de ventas de Informes (la tabla de hora, puesto, total).
- El modal de venta de Cajas (`cajas.component.ts`), aunque comparte `sc-detalle-venta` y el ancho de 520 px. Eso es la tarjeta 79.
- El listado de cajas (tarjeta 78) y el resto de pantallas del celular.
- Reimprimir, copiar, anular o cerrar: no cambia qué hacen, solo dónde se ven.
- El ticket (`sc-ticket`) y la impresión.
- Cambiar columnas, textos o el orden de los botones.
- WinForms, prototipo, API, dominio, migraciones.
- `Manual-de-usuario.md`: no hay un paso nuevo.

## History

Al cerrar la tarjeta, en `backlog/History.md` (fila `#orden` 78, tarjeta 77):

1. Esa fila: estado **no** → **sí**. No dejar huecos en la numeración.
2. **Siguiente** hoy no es esta tarjeta (dice **#60 · 57**). No adelantarla a la 79: las que siguen en **no** con `#orden` menor van primero. Solo si, al cerrar, esta era la de menor `#orden` en **no**, pasar **Siguiente** a la próxima en **no**.
3. Línea en el **Log**: `2026-MM-DD · 77 Informes: detalle en el celular · sí · El cuadro entra hasta 980 px, scrollea adentro y los botones pasan de línea. Escritorio sigue en 520 px. Sin test de dominio.`
4. Tildar los criterios en `backlog/77-informes-detalle-movil.md`.
5. Sin cambio en `Manual-de-usuario.md`.
