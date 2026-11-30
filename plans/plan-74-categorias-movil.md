# Plan 74 · Categorías: la tabla cabe en el celular

Tarjeta: `backlog/74-categorias-movil.md`. Depende de 49 Categorías de productos. Solo plan: no hay código en este cambio.

## Resumen

En Categorías la fila es una `table.data` de cuatro columnas: nombre, Productos, Grupos y los botones. Subcategoría (solo en la raíz), Editar y Eliminar están en la última celda, que además lleva la clase `num`.

Esa celda no puede bajar de línea: `.num` pone `white-space: nowrap` y `width: 1%`, y `table.data .btn` repite `white-space: nowrap`. El ancho mínimo de la fila es el nombre más los tres botones enteros. `table.data` mide `width: 100%`, pero el mínimo lo marca el contenido, así que la tabla empuja `.main` (padding 24 px) y Subcategoría, Editar y Eliminar quedan fuera de la pantalla.

El `@media (max-width: 980px)` solo adapta el shell (sidebar arriba, grillas a una columna). No toca esta tabla. `.tabla-scroll` tampoco sirve: el criterio es ver los botones sin salir de la pantalla, no deslizar para alcanzarlos.

Esta tarjeta solo reacomoda esa fila hasta 980 px. Si los botones entran al lado del nombre, se quedan ahí; si no, bajan juntos debajo. El escritorio sigue en una fila: categoría, productos, grupos y los botones. No hay regla de dominio.

## Decisiones

| Tema | Decisión |
|---|---|
| Corte | El mismo que el shell: `@media (max-width: 980px)`. Por encima de 980 px no se agrega CSS. |
| Qué fila | Solo la tabla de `sc-categorias`. El resto de `table.data` (productos, ofertas, etc.) no se toca. |
| Cómo entra | La fila pasa a flex con `flex-wrap`. Orden: nombre, Productos, Grupos, botones. |
| Nombre | No se aplasta para hacer lugar a los botones. Mínimo `min(100%, max-content)`. Una palabra más larga que la fila parte con `overflow-wrap: anywhere`. |
| Botones | Un solo grupo, `flex-shrink: 0`. Si entra al lado del nombre, queda ahí (`margin-left: auto`). Si no entra, baja entero. Cada rótulo sigue en una línea. |
| Números | Productos y Grupos siguen visibles, compactos, entre el nombre y los botones. |
| Encabezado | El `thead` se mantiene. Categoría, Productos y Grupos entran a ~390 px. |
| Scroll | No se envuelve la tabla en `.tabla-scroll`. |
| Dónde vive el CSS | En el `styles` de `categorias.component.ts`, dentro del media. No se edita el `@media (max-width: 980px)` global ni `.btn` / `table.data` compartidos. |
| Clase `num` en botones | Sigue en escritorio (nowrap, ancho al contenido). Hasta 980 px esa celda pasa a `white-space: normal` y `width: auto`, con una clase `acciones` para no pisar Productos ni Grupos. |
| Colores | Solo variables ya usadas (`--ink`, `--ink-soft`, `--line`, `--panel`, `--table-row`, `--table-hover`, `--danger`). Sin hex nuevo. El borde `#e4b8b2` de `.btn-danger` no se toca. |
| Subcategoría | Sigue solo si no hay `idPadre`. La fila hija conserva `tr.sub` y el sangrado. |
| Dominio | Sin test xUnit. No cambia alta, edición, baja ni plantillas. |

## Archivos

**Angular (`src/StockControl.Web/src/app/paginas/categorias.component.ts`)**

- Plantilla: en la celda de Subcategoría / Editar / Eliminar, sumar la clase `acciones` junto a `num`. Mismas columnas y los mismos botones.
- `styles` del componente: un único `@media (max-width: 980px)` con la fila flex, el mínimo del nombre, el grupo de botones y el borde de fila con `var(--table-row)`. La fila vacía (`colspan="4"`) ocupa todo el ancho.
- Por encima de 980 px ese bloque no aplica: la tabla sigue siendo `table.data` en una fila.

No hace falta otro archivo. `styles.css` queda como está.

## Pasos

1. **Marcar la celda.** Clase `acciones` en la celda de botones, sin sacar `num` ni mover botones de columna.
2. **CSS del celular.** En el `styles` del componente, solo dentro de `max-width: 980px`: tabla y filas a bloque/flex con wrap, nombre con `min-width: min(100%, max-content)`, botones en un grupo que no se encoge y baja junto si no entra, `white-space: normal` y `width: auto` en `td.acciones`. `max-width: 100%` en la tabla. Sin scroll horizontal.
3. **Escritorio intacto.** Confirmar que fuera del media no hay reglas nuevas: cuatro columnas, botones en la misma línea, `thead` igual.
4. **Chequeo visual.** ~390 px y escritorio, tema claro y oscuro (pasos de Tests).
5. **Cierre de la tarjeta.** Recién al implementar: tildar criterios y actualizar History. Este plan no lo hace.

## Tests

Sin xUnit: no hay caso de uso nuevo. Chequeo manual de la pantalla Categorías.

A ~390 px (dentro del corte de 980 px):

- [ ] Una categoría raíz muestra Subcategoría, Editar y Eliminar enteros, sin deslizar la página ni la tabla.
- [ ] Con un nombre largo, los tres botones bajan juntos debajo del nombre; ninguna letra del botón se parte.
- [ ] Con un nombre corto, si el grupo entra al lado del nombre, se queda en esa línea.
- [ ] Productos y Grupos se leen en la fila. El `thead` sigue visible.
- [ ] Una subcategoría no muestra Subcategoría, conserva el sangrado y Editar y Eliminar entran igual.
- [ ] La fila vacía y el bloque de plantillas no desbordan.
- [ ] Tema claro y oscuro: los colores salen de las variables (fila, texto, peligro).

Escritorio (más de 980 px):

- [ ] La tabla sigue en una fila: Categoría, Productos, Grupos y los botones.
- [ ] Subcategoría, Editar y Eliminar quedan en la última columna, en línea, como hoy.
- [ ] Otra pantalla con `table.data` no cambia.

## Criterios

Los de la tarjeta:

- [ ] En el celular se ven Subcategoría, Editar y Eliminar sin salir de la pantalla.
- [ ] En el escritorio la tabla no cambia.
- [ ] Sin test de dominio: es el ancho de la pantalla, no hay regla nueva.

Además:

- [ ] Si los botones no entran al lado del nombre, bajan juntos debajo.
- [ ] El CSS nuevo está acotado a `sc-categorias` y al media de 980 px.
- [ ] Sin hex nuevo y sin secretos en el diff.

## Fuera de alcance

- WinForms (`StockControl/`).
- API, dominio, migraciones y tests xUnit.
- Otras tablas del panel: ofertas (75), combos (76), informes, cajas, proveedores, usuarios, medios de pago.
- La barra Plantillas / Nueva categoría, el diálogo de nombre y el texto de ayuda.
- Envolver la tabla en `.tabla-scroll` o achicar el rótulo de los botones.
- Cambiar `.btn`, `.btn-danger` o el `@media (max-width: 980px)` del shell.
- Chips o menú de categorías en la tienda.

## History

Este plan no cierra la tarjeta: no se tildan criterios ni se edita `backlog/History.md`.

Al implementar y cerrar, en `backlog/History.md`:

1. Fila `#orden` 75 (tarjeta 74): estado **no** → **sí**, sin huecos.
2. Actualizar **Siguiente** a la próxima tarjeta en **no** según `#orden`.
3. Línea en el **Log**: `2026-MM-DD · 74 Categorías en el celular · sí`.
4. Tildar los criterios en `backlog/74-categorias-movil.md`.
