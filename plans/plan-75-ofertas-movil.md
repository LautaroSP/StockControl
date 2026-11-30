# Plan 75 · Ofertas: la tabla cabe en el celular

Tarjeta: `backlog/75-ofertas-movil.md`. Depende de 34 Configurar ofertas. Solo plan: no hay código en este cambio.

## Resumen

El listado de `/ofertas` es una `table.data` de seis columnas (Producto, Oferta, Desde, Hasta, Estado y la celda de Editar / Borrar). En anchos de hasta 980 px esa fila se sale de la pantalla: Editar y Borrar quedan afuera.

La causa está en el CSS global, no en el formulario. `table.data` es `width: 100%` con `border-collapse`, pero el ancho mínimo lo marca el contenido. La celda de acciones lleva `class="num"` (`white-space: nowrap` y `width: 1%`) y `table.data .btn` también es `nowrap`, así que los dos botones exigen una sola línea. Producto (`código · nombre`) y Oferta (`descripcion` más el renglón `.meta` de opciones) no parten. El listado no usa `.tabla-scroll`. `.main` tiene `overflow: auto`, y el scroll es de toda la página. El `@media (max-width: 980px)` de `styles.css` (el del shell, cerca de la línea 713) no toca las tablas. El otro `@media (max-width: 980px)` es solo de la landing.

El formulario ya se acomoda solo (`.oferta-campos` con `auto-fit`). Esta tarjeta es la tabla del listado.

Hasta 980 px esa fila cabe en el ancho. Producto, oferta, fechas, estado, Editar y Borrar se ven enteros. Si los dos botones no entran uno al lado del otro, el segundo va debajo. Por encima de 980 px la tabla sigue en una fila, como ahora. Sin xUnit. Colores solo con variables CSS.

## Decisiones

| Tema | Decisión |
|---|---|
| Qué tabla | Solo el listado (`Producto` … botones). La tabla de candidatos del buscador, dentro del formulario, no se toca. |
| Corte | `max-width: 980px`, el mismo corte del shell. Por encima, cero reglas nuevas. |
| Cómo cabe | La tabla sale del layout de tabla (`display: block` en `table`, `thead`, `tbody` y celdas; la fila es flex con `flex-wrap`). Si sigue en `display: table`, el `min-content` de `.num` sigue empujando el ancho. |
| Producto y oferta | Crecen (`flex: 1 1 12rem`, `min-width: 0`) y parten con `overflow-wrap: anywhere`. El nombre, la descripción y el `.meta` de opciones se leen enteros, en varias líneas si hace falta. |
| Fechas y estado | `flex: 0 0 auto` y `white-space: nowrap`. «30/11/2026», «Sin fin», «Vigente», «Programada» y «Terminó» no se cortan a la mitad. |
| Botones | La celda deja el `nowrap` y el `width: 1%` de `.num`. Adentro, flex con `flex-wrap` y `gap: 8px`. Cada botón sigue `nowrap`, así «Editar» y «Borrar» no se parten. Si los dos entran, quedan al lado. Si no, Borrar pasa debajo de Editar. |
| Sin scroll horizontal | No envolver el listado en `.tabla-scroll`. No usar `overflow-x: auto`, `overflow: hidden` ni ellipsis en esta tabla. |
| Escritorio | Por encima de 980 px no se aplican estas reglas. Sigue `table.data`: una fila, botones en la misma línea. |
| Dónde vive el CSS | En el `styles` de `ofertas.component.ts`, que ya tiene el CSS del formulario. No se reescriben `table.data`, `.num` ni `table.data .btn` en `styles.css`: los usan el resto de las pantallas y el escritorio. |
| Especificidad | La anulación de `.num` va como `.tabla-ofertas td.num` dentro del media, para ganarle al `white-space` global. |
| Colores | Ningún color nuevo. Bordes, texto, badge y botones siguen en `var(--table-row)`, `var(--table-head)`, `var(--table-hover)`, `var(--ink)`, `var(--ink-soft)`, `var(--line)`, `var(--panel)` y las de `.btn` / `.badge-aviso`. El oscuro acompaña porque esas variables ya cambian con `data-tema="oscuro"`. |
| Vacío | La celda `colspan="6"` («No hay ofertas cargadas.») ocupa el 100% del ancho de la fila (`flex: 1 1 100%`). |
| Encabezado | El `thead` envuelve igual que el cuerpo, con los mismos cortes. No se ocultan los títulos. |
| Separación de filas | En el media, el borde inferior pasa a la fila (`var(--table-row)`), no a cada celda envuelta, para que no queden rayas sueltas. |

## Archivos

**Angular**
- `src/StockControl.Web/src/app/paginas/ofertas.component.ts`
  - En la tabla del listado (la de `<section class="panel">`, no la de `.oferta-candidatos`): agregar la clase `tabla-ofertas` junto a `data`.
  - En el bloque `styles` del componente, un `@media (max-width: 980px)` con las reglas de la tabla de decisiones. Nada en el TypeScript: cargar, editar, borrar y paginar quedan igual.

**CSS global**
- `src/StockControl.Web/src/styles.css`: no se edita. `table.data`, `.num`, `table.data .btn` y los dos media de 980 px quedan como están.

## Pasos

1. **Marcar la tabla.** Clase `tabla-ofertas` solo en el listado. La de candidatos sigue en `table.data` pelada.
2. **Media 980.** Reglas en el `styles` del componente, como en Decisiones: fila que envuelve, producto y oferta parten, fechas y estado en una sola línea, botones al lado o debajo. Variables que ya existen. Sin hex nuevo.
3. **Casos de la misma tabla.** Fila vacía a todo el ancho. Paginación (`.row.pad`) sin cambio: ya envuelve. Hover de la fila se sigue viendo.
4. **Revisión en el navegador.** A 360 px y a 981 px o más, tema claro y oscuro. En el celular: nombre largo, oferta con varias opciones en el `.meta`, fecha, «Sin fin», Vigente, Programada y Terminó, Editar y Borrar enteros, sin scroll horizontal de la página. En el escritorio: la misma fila de siempre, botones uno al lado del otro.
5. **Cierre.** Tildar los criterios de la tarjeta y actualizar History como dice la sección History. Sin test xUnit.

## Tests

Sin xUnit. La tarjeta lo dice: es el ancho de la pantalla, no hay regla nueva de dominio. No se agrega proyecto de tests ni caso en `src/StockControl.Tests/`.

La revisión es en el navegador (paso 4): 360 px y escritorio, claro y oscuro, con los textos largos y los tres estados.

## Criterios

Los de la tarjeta:

- [ ] En el celular se ven Editar y Borrar sin salir de la pantalla.
- [ ] En el escritorio la tabla no cambia.
- [ ] Sin test de dominio: es el ancho de la pantalla, no hay regla nueva.

Además:

- [ ] Hasta 980 px se leen enteros producto, oferta, fechas y estado. Si Editar y Borrar no entran al lado, Borrar queda debajo.
- [ ] El listado no gana un scroll horizontal propio.
- [ ] Claro y oscuro usan las variables que ya tiene la tabla. Sin color escrito a mano en el CSS nuevo.
- [ ] La tabla de candidatos y el formulario se ven como antes.

## Fuera de alcance

- El formulario de alta y edición (grilla, opciones de caja, «También en la tienda»).
- La tabla de candidatos del buscador de producto.
- Otras tablas del panel (categorías, combos, proveedores, usuarios, medios, informes, cajas). Cada una tiene su tarjeta.
- `styles.css` global: `table.data`, `.num`, `.tabla-scroll` y los media de 980 px.
- API, dominio, migraciones, permisos, RLS.
- WinForms (`StockControl/`).
- El manual de usuario: no hay un dato nuevo del negocio.
- Cambiar el texto de los botones, la paginación o la barra «Ofertas / Nueva oferta».
- El borde fijo `#e4b8b2` de `.btn-danger`: no es de esta tarjeta.

## History

Al cerrar la tarjeta, en `backlog/History.md`:

1. Fila `#orden` 76 (tarjeta 75, Ofertas en el celular): estado **no** → **sí**. No renumerar. El hueco de `#orden` 70 que ya está en el tablero no se toca.
2. **Siguiente** no se mueve: sigue **#60 · 57 Tiendas: buscar producto**. Esta fila no es la próxima por `#orden`.
3. Línea en el **Log**: `2026-MM-DD · 75 Ofertas en el celular · sí · Hasta 980 px la fila envuelve y Editar y Borrar entran; el escritorio sigue en una fila. Sin test de dominio.`
4. Tildar los criterios en `backlog/75-ofertas-movil.md`.
