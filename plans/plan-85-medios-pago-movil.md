# Plan 85 · Medios de pago: la tabla cabe en el celular

Tarjeta: `backlog/85-medios-pago-movil.md`. Depende de 16 Medios de pago. Solo plan: no hay código en este cambio.

## Resumen

`MediosPagoComponent` lista en `table.data` cinco columnas: Descripción, Cobro, Descuento %, Estado y las acciones. Cobro es un `select` (`manual`, `qr_impreso`, `qr_pantalla`, `point`) que guarda con `integracion()`. Descuento % es un `input type="number"` `min="0"` `max="99"` con `style="width:72px"` que guarda con `descuento()`. Estado es el texto Activo o Inactivo. Activo muestra Editar y Desactivar; inactivo, Activar. La celda de acciones lleva la clase `num`.

En `styles.css`, `table.data` es una tabla de ancho 100 %. `table.data .btn` y `.num` no parten (`white-space: nowrap`); `.num` además tiene `width: 1%`. El `@media (max-width: 980px)` pasa el shell a una columna y no toca las tablas. La fila (select con opciones largas, input fijo y dos botones) queda más ancha que la pantalla y `.main` hace scroll horizontal.

Esta tarjeta solo cambia el listado hasta 980 px: cada medio se lee entero, se puede cambiar el cobro y el descuento, y se ven Editar y Desactivar. El escritorio sigue en una fila.

## Decisiones

| Tema | Decisión |
|---|---|
| Corte | Hasta 980 px (`max-width: 980px`), el mismo corte del shell. Desde 981 px la tabla no cambia. |
| Alcance | Solo la tabla de `sc-medios-pago`. El resto de `table.data` queda igual. No envolver en `.tabla-scroll`: eso seguiría cortando columnas. |
| Bloque | Cada fila es un bloque de ancho completo. Se leen descripción, cobro, descuento, estado y acciones, sin salir de la pantalla. |
| Cobro y descuento | El `select` y el input siguen en la fila y se pueden usar. Si no entran al lado de la descripción, van debajo. `max-width: 100%` para que el combo no empuje el ancho. El `style="width:72px"` pasa a una clase: en escritorio el input sigue en 72 px; hasta 980 px no ensancha la fila. |
| Acciones | Activo: Editar y Desactivar. Inactivo: Activar. Se ven. Si no entran al lado de la descripción, van debajo. |
| Integración | No se toca `integracion()` ni las cuatro opciones. Sigue el mismo guardado. |
| Descuento | No se toca el rango 0–99 ni `descuento()` (entero, fuera de rango no guarda). Solo cambia el ancho visual. |
| Etiquetas | En el celular, cobro, descuento y estado muestran el texto de su columna. El `thead` no se muestra. En escritorio esas etiquetas no se ven. |
| Colores | El CSS nuevo usa solo variables ya definidas (`--panel`, `--line`, `--table-row`, `--table-hover`, `--ink`, `--ink-soft`). Sin hex nuevo. Claro y oscuro salen de las variables. |
| Datos | Sin API, dominio ni migración. Misma lista, mismos botones, mismos guardados. |
| Tests | Sin xUnit. Es el ancho de la pantalla; no hay regla nueva. |

## Archivos

**Angular (`src/StockControl.Web/src/app/`)**
- `paginas/medios-pago.component.ts`: clase propia en la tabla (para no afectar otras `table.data`). Clase en el input de descuento en lugar del `style="width:72px"`. En las celdas de cobro, descuento y estado, una etiqueta que el CSS muestra solo hasta 980 px. Descripción y el grupo Editar / Desactivar / Activar quedan en un orden que el flex puede poner al lado de la descripción y bajar si no entran. `integracion()`, `descuento()`, `editar()`, `desactivar()`, `activar()`, el `select` y el `min`/`max` no cambian.

**CSS (`src/StockControl.Web/src/styles.css`)**
- La clase del input: ancho 72 px en escritorio.
- Un bloque `@media (max-width: 980px)` acotado a esa tabla. No se edita el bloque que ya aplasta `.app`, `.sidebar` y las grillas.
- En ese bloque: la fila es flex con `flex-wrap`; descripción, cobro, descuento y acciones comparten línea y bajan si no entran; cobro, descuento y estado ocupan el ancho que les toca con su etiqueta (`color: var(--ink-soft)`); el `select` y el input quedan en `max-width: 100%`; el bloque usa `var(--panel)`, `var(--line)` y `var(--table-row)`. Se anulan el `width: 1%` y el `white-space: nowrap` de `.num` solo ahí, para que Editar y Desactivar puedan pasar abajo.
- Por encima de 980 px no hay reglas de fila nuevas: siguen `table.data` y `table.data .btn { white-space: nowrap }`.

## Pasos

1. **Marcado.** Clase en la tabla, clase de ancho en el input y etiquetas en cobro, descuento y estado. Sin tocar los métodos ni el rango 0–99.
2. **CSS del celular.** Bloque `max-width: 980px` solo para esa tabla: bloque por medio; cobro, descuento y Editar o Desactivar al lado de la descripción y debajo si no entran. Solo variables.
3. **Revisión.** 360 px y 980 px (activo con Editar y Desactivar; inactivo con Activar; descripción larga; cambiar cobro y un descuento de 0 a 99). 981 px y escritorio: las cinco columnas iguales que hoy, input de 72 px. Tema claro y oscuro.
4. **Cierre.** Tildar criterios y actualizar History (abajo). Sin xUnit.

## Tests

Sin xUnit. La tarjeta lo dice: no hay regla de dominio.

Revisión a mano:

- 360 px, medio activo: se leen descripción, cobro, descuento y «Activo»; se ven Editar y Desactivar; el select y el input se usan sin salir de la pantalla.
- Si el combo, el porcentaje o los botones no entran al lado de la descripción, quedan debajo.
- Cambiar el cobro sigue llamando al mismo guardado (`manual`, `qr_impreso`, `qr_pantalla`, `point`). Un descuento entero de 0 a 99 guarda; uno fuera de rango no.
- Medio inactivo: «Inactivo» y Activar.
- 981 px y escritorio: una fila, sin etiquetas de celular, botones en la fila, input de 72 px.
- Tema claro y oscuro: bordes y texto salen de las variables.

## Criterios

Los de la tarjeta:

- [ ] En el celular se cambian el cobro y el descuento, y se ven Editar y Desactivar, sin salir de la pantalla.
- [ ] En el escritorio la tabla no cambia.
- [ ] Sin test de dominio: es el ancho de la pantalla, no hay regla nueva.

Además:

- [ ] Si cobro, descuento o los botones no entran al lado de la descripción, van debajo.
- [ ] En un medio inactivo se ve Activar.
- [ ] El rango 0–99 y las opciones de cobro quedan iguales.
- [ ] El CSS nuevo no pisa otras `table.data` ni agrega colores literales.
- [ ] Sin secretos en el diff.

## Fuera de alcance

- WinForms (`StockControl/`) y el prototipo (`prototipo-web/`).
- Otras tablas. Usuarios en el celular es la tarjeta 84.
- Lógica de integración, opciones del combo, `integracion()`, `descuento()` y el rango 0–99.
- API, dominio, migraciones, RLS y Mercado Pago (tokens, QR, Point).
- Alta, edición del texto y activar o desactivar: mismos diálogos y mismos endpoints.
- xUnit.
- Mover el corte de 980 px del shell o agregar scroll horizontal (`.tabla-scroll`).
- Variables CSS nuevas. `Manual-de-usuario.md` (no hay dato nuevo).

## History

Al cerrar la tarjeta, en `backlog/History.md` (no en este plan):

1. Fila `#orden` 86 (tarjeta 85, Medios de pago en el celular): estado **no** → **sí**, sin huecos.
2. Actualizar **Siguiente** a la próxima fila con estado **no** según `#orden`.
3. Línea en el **Log**: `2026-MM-DD · 85 Medios de pago: la tabla cabe en el celular · sí · …` (cada medio se lee entero hasta 980 px; cobro, descuento y Editar o Desactivar debajo de la descripción si no entran; escritorio sigue en una fila).
4. Tildar los criterios en `backlog/85-medios-pago-movil.md`.
