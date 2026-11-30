# Plan 76 · Combos en el celular

Tarjeta: `backlog/76-combos-movil.md`. Depende de 34 Configurar ofertas. Solo plan: no hay código en este cambio.

## Resumen

La pantalla Combos (`sc-combos`, ruta `/combos`, solo dueño) lista en `combos.component.ts` una `table.data` de siete columnas: Combo, Productos, Precio, Desde, Hasta, Estado y la celda de Editar y Borrar. Esa celda es `td.num`. En `styles.css`, `.num` fija `white-space: nowrap` y `width: 1%`, y `table.data .btn` también deja el botón en una sola línea. La tabla crece con ese contenido y `.main` (`overflow: auto`) scrollea de costado: Editar y Borrar quedan fuera del celular.

El shell ya pasa a una columna en `@media (max-width: 980px)` (`styles.css`). Esta tarjeta usa el mismo corte solo en la tabla del listado: la fila ocupa el ancho, se leen nombre, productos, precio, fechas y estado, y los dos botones se ven enteros. Si no entran al lado de los datos, bajan a la línea siguiente; si tampoco entran uno al lado del otro, Borrar queda debajo de Editar. Por encima de 980 px la tabla sigue en una fila, con encabezado y botones juntos.

## Decisiones

| Tema | Decisión |
|---|---|
| Corte | `@media (max-width: 980px)`, el mismo del shell. Hasta 980 px entra el layout nuevo. Desde 981 px no aplica ninguna regla nueva. |
| Alcance | Solo la tabla del listado. Clase `tabla-combos` en ese `<table class="data">`. La tabla de candidatos del formulario no la lleva. |
| Fila | Bajo el corte, `table`, `tbody` y `tr` pasan a bloque / flex con `flex-wrap: wrap`, `width: 100%` y `max-width: 100%`. `:host` en ese corte: `display: block; min-width: 0; max-width: 100%`. |
| Textos largos | Nombre y productos: `min-width: 0` y `overflow-wrap: anywhere`. Precio (sigue en `td.num`), fechas y estado: `white-space: nowrap` y `flex: 0 0 auto`, así la fecha y el importe bajan enteros a otra línea en vez de partirse. |
| Botones | Celda con clase `combo-botones` (además de `num`). `display: flex; flex-wrap: wrap; gap: 8px; flex: 1 1 12rem; width: auto; white-space: normal; justify-content: flex-end`. El `flex-basis` de 12rem los manda a la línea de abajo cuando no queda ese lugar al lado de los campos. El wrap interno pone Borrar debajo de Editar si ni en su propia línea caben los dos. Cada botón conserva `white-space: nowrap` (`table.data .btn`): «Editar» y «Borrar» no se cortan a la mitad. |
| Encabezado | Bajo 980 px el `thead` se oculta. Cada celda de dato lleva un `<span class="combo-etiqueta">` (Combo, Productos, Precio, Desde, Hasta, Estado) visible solo en ese corte: 11 px, mayúsculas, `letter-spacing: .05em`, `color: var(--ink-soft)`, igual que `table.data th`. En el escritorio el span está en `display: none` y el `thead` sigue. |
| Separación de filas | En el corte, el borde pasa al `tr` (`border-bottom: 1px solid var(--table-row)`) y el `td` pierde padding y borde propios. El hover de `table.data tr:hover td` se mantiene (`var(--table-hover)`). |
| Vacío | La fila «No hay combos cargados.» ocupa el ancho (`flex: 1 1 100%`). Sin etiquetas. |
| Dónde vive el CSS | En el `styles` de `combos.component.ts`, que ya tiene las clases `.combo-*`. No se tocan `table.data`, `.num`, `table.data .btn` ni el `@media (max-width: 980px)` del shell: valen para el resto de las pantallas. |
| Colores | Solo variables ya definidas (`--ink-soft`, `--table-row`, `--table-hover`, `--line`, `--panel`). El badge Vigente sigue en `badge-aviso`. Sin hex nuevos. |
| Scroll horizontal | No se envuelve el listado en `.tabla-scroll`. El scroll de `.main` no esconde los botones: la fila entra en el ancho. |

## Archivos

**Angular (`src/StockControl.Web/src/app/paginas/combos.component.ts`)**
- Plantilla del listado (la `table.data` de la sección, no la de candidatos): clase `tabla-combos`.
- Celda de Editar y Borrar: clase `combo-botones` junto a `num`.
- Etiquetas `combo-etiqueta` en las seis celdas de datos.
- `styles` del componente: etiquetas ocultas por defecto y el `@media (max-width: 980px)` de la fila.

**CSS global (`src/StockControl.Web/src/styles.css`)**
- No se modifica. Ahí están `table.data` (líneas ~309–325), `.num` (`nowrap`, `width: 1%`) y el corte de 980 px del shell (línea ~713). El componente los pisa solo dentro de `table.tabla-combos`.

## Pasos

1. **Marcas en la plantilla.** `tabla-combos` en la tabla del listado, `combo-botones` en la celda de acciones y un `span.combo-etiqueta` por dato. La tabla de candidatos, el formulario y los botones Guardar / Cancelar / Quitar quedan como están.
2. **Escritorio.** `.combo-etiqueta { display: none; }`. Sin media query todavía: la fila sigue en una línea, con `thead` y los dos botones juntos.
3. **Hasta 980 px.** En el `styles` del componente, la fila en flex con wrap, textos largos que parten, precio y fechas enteros, `thead` oculto, etiquetas visibles y botones con el basis de 12rem. `:host` limitado al ancho de `.main`.
4. **Revisión en el navegador.** 360 px y ancho mayor a 980 px, tema claro y oscuro. Combo con nombre largo, varias líneas de productos, «Sin fin», Vigente y Terminó o Programado. La fila vacía. Confirmar que el formulario (alta, edición, candidatos) sigue usable.
5. **Cierre.** Tildar criterios y actualizar History (orden 77, tarjeta 76). Sin xUnit.

## Tests

Sin xUnit. La tarjeta lo fija: es el ancho de la pantalla y no hay regla nueva de dominio. No se agregan tests de API, de `ServicioOfertas` ni de combos de caja.

Revisión manual:

- A 360 px, Editar y Borrar se ven enteros, sin scroll horizontal de la página. Si no entran al lado de los datos, están en la línea de abajo; si no entran juntos, Borrar queda debajo de Editar.
- Nombre, productos, precio, desde, hasta y estado se leen enteros, con su etiqueta.
- A más de 980 px la tabla coincide con la de hoy: encabezado, una fila, botones juntos, etiquetas ocultas.
- Claro y oscuro: bordes, hover y badge salen de las variables.
- Borrar sigue pidiendo confirmación y Editar abre el formulario.

## Criterios

Los de la tarjeta:

- [ ] En el celular se ven Editar y Borrar sin salir de la pantalla.
- [ ] En el escritorio la tabla no cambia.
- [ ] Sin test de dominio: es el ancho de la pantalla, no hay regla nueva.

Además:

- [ ] Hasta 980 px se ven nombre, productos, precio, fechas y estado, enteros.
- [ ] Los botones pasan debajo cuando no entran al lado; Borrar debajo de Editar cuando ni juntos entran.
- [ ] El listado no usa scroll horizontal para esconder columnas.
- [ ] Colores solo con variables CSS, en claro y en oscuro.
- [ ] La tabla de candidatos y el formulario no cambian de layout.

## Fuera de alcance

- WinForms (`StockControl/`) y el prototipo.
- API, dominio, migraciones, permisos y la lógica de combos en la caja.
- La tarjeta 75 (ofertas) y el resto de las pantallas con `table.data`.
- Editar las reglas globales `table.data`, `.num`, `table.data .btn` o el media query del shell.
- Envolver el listado en `.tabla-scroll`.
- El formulario de alta y edición: campos, líneas, Quitar, buscador, tabla de candidatos, Guardar y Cancelar.
- El diálogo de confirmación (ya usa `min(420px, 100%)`).
- Tests xUnit, `Manual-de-usuario.md` y colores o hex nuevos.
- Barra, menú y botón «Nuevo combo» (el corte de 980 px del shell ya los acomoda).

## History

Al cerrar la tarjeta, en `backlog/History.md`:

1. Fila `#orden` 77 (tarjeta 76): estado **no** → **sí**, sin huecos.
2. **Siguiente** queda en la primera fila que siga en **no** según `#orden`. Hoy es la 60 (tarjeta 57), si sigue abierta. La 78 no pasa a Siguiente mientras haya tarjetas anteriores abiertas.
3. Línea en el **Log**: `2026-MM-DD · 76 Combos en el celular · sí · …` (fila del listado hasta 980 px, escritorio igual, sin xUnit).
4. Tildar los criterios en `backlog/76-combos-movil.md`.
5. Sin cambio de manual: no hay una regla de uso nueva.
