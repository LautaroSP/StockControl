# Plan 83 · Proveedores: la tabla cabe en el celular

Tarjeta: `backlog/83-proveedores-movil.md`. Depende de 26 Proveedores y órdenes. Solo plan: no hay código en este cambio.

## Resumen

`ProveedoresComponent` lista en `table.data` ocho columnas: Nombre, Tipo de productos, WhatsApp, Productos, Última orden, Estado, Nueva orden y Editar / Eliminar o Activar. El nombre es un enlace a `/proveedores/:id`. Nueva orden (solo si está activo) es un `btn-primary` al mismo id con `fragment="orden"`. En `styles.css`, `table.data` es una tabla de ancho 100 % y `table.data .btn` no parte (`white-space: nowrap`). El `@media (max-width: 980px)` pasa el shell a una columna y no toca las tablas. La fila queda más ancha que la pantalla y `.main` hace scroll horizontal.

Esta tarjeta solo cambia el listado hasta 980 px: cada proveedor se lee entero y las acciones se ven. El escritorio sigue en la tabla de ocho columnas.

## Decisiones

| Tema | Decisión |
|---|---|
| Corte | Hasta 980 px (`max-width: 980px`), el mismo corte del shell. Desde 981 px la tabla no cambia. |
| Alcance | Solo la tabla de `sc-proveedores`. El resto de `table.data` queda igual. No envolver en `.tabla-scroll`: eso seguiría cortando columnas. |
| Bloque | Cada fila es un bloque de ancho completo. Se leen nombre, tipo, WhatsApp, productos, última orden, estado y acciones, sin salir de la pantalla. |
| Nueva orden | Sigue el enlace a `/proveedores/:id#orden` y solo con proveedor activo. Va al lado del nombre; si no entra, debajo del nombre. |
| Otras acciones | Activo: Editar y Eliminar. Inactivo: Activar. Se ven. Si no entran al lado del nombre, también van debajo. |
| Ficha | El nombre sigue abriendo `/proveedores/:id`. No se cambia la ruta ni el componente de la ficha. |
| Etiquetas | En el celular, tipo, WhatsApp, productos, última orden y estado muestran el texto de su columna. El `thead` no se muestra. En escritorio esas etiquetas no se ven. |
| Vacío | «Todavía no cargaste proveedores.» ocupa el ancho del bloque. |
| Colores | El CSS nuevo usa solo variables ya definidas (`--panel`, `--line`, `--table-row`, `--table-hover`, `--ink`, `--ink-soft`). Sin hex nuevo. Claro y oscuro salen de las variables. |
| Datos | Sin API, dominio ni migración. Misma lista, mismos botones, mismos enlaces. |
| Tests | Sin xUnit. Es el ancho de la pantalla; no hay regla nueva. |

## Archivos

**Angular (`src/StockControl.Web/src/app/`)**
- `paginas/proveedores.component.ts`: en la tabla, una clase propia (para no afectar otras `table.data`). En las celdas de tipo, WhatsApp, productos, última orden y estado, una etiqueta que el CSS muestra solo hasta 980 px. Nombre, Nueva orden y el grupo Editar / Eliminar / Activar quedan en un orden que el flex puede poner al lado del nombre y bajar si no entran. El `routerLink` del nombre, el de Nueva orden (`fragment="orden"`), el modal y los métodos no cambian.

**CSS (`src/StockControl.Web/src/styles.css`)**
- Un bloque `@media (max-width: 980px)` acotado a esa tabla. No se edita el bloque que ya aplasta `.app`, `.sidebar` y las grillas.
- En ese bloque: la fila es flex con `flex-wrap`; nombre y acciones comparten la primera línea y bajan; cada dato ocupa el 100 % con su etiqueta (`color: var(--ink-soft)`); el bloque usa `var(--panel)`, `var(--line)` y `var(--table-row)`. Se anula el `width: 1%` de `.num` solo ahí.
- Por encima de 980 px no hay reglas nuevas: siguen `table.data` y `table.data .btn { white-space: nowrap }`.

## Pasos

1. **Marcado.** Clase en la tabla y etiquetas en las cinco celdas de dato. Nombre y acciones sin etiqueta. Sin tocar TypeScript.
2. **CSS del celular.** Bloque `max-width: 980px` solo para esa tabla: bloque por proveedor, Nueva orden y el resto de acciones al lado del nombre y debajo si no entran, datos enteros con etiqueta. Solo variables.
3. **Revisión.** 360 px y 980 px (activo con Nueva orden, Editar y Eliminar; inactivo con Activar; nombre largo; lista vacía). 981 px y escritorio: las ocho columnas iguales que hoy. Tema claro y oscuro.
4. **Cierre.** Tildar criterios y actualizar History (abajo). Sin xUnit.

## Tests

Sin xUnit. La tarjeta lo dice: no hay regla de dominio.

Revisión a mano:

- 360 px, proveedor activo: se leen nombre, tipo, WhatsApp, productos, última orden y «Activo»; se ven Nueva orden, Editar y Eliminar; nada se sale de la pantalla.
- Si Nueva orden no entra al lado del nombre, queda debajo. Igual Editar y Eliminar.
- El nombre abre `/proveedores/:id`. Nueva orden abre la ficha en `#orden`.
- Proveedor inactivo: «Inactivo» y Activar; no hay Nueva orden.
- Lista vacía: el texto entra en el ancho.
- 981 px y escritorio: tabla de ocho columnas, sin etiquetas de celular, botones en la fila.
- Tema claro y oscuro: bordes y texto salen de las variables.

## Criterios

Los de la tarjeta:

- [ ] En el celular se ve el proveedor y sus acciones sin salir de la pantalla.
- [ ] El nombre sigue abriendo la ficha.
- [ ] En el escritorio la tabla no cambia.
- [ ] Sin test de dominio: es el ancho de la pantalla, no hay regla nueva.

Además:

- [ ] Nueva orden se ve y, si no entra al lado del nombre, va debajo.
- [ ] Editar, Eliminar y Activar se ven según el estado.
- [ ] El CSS nuevo no pisa otras `table.data` ni agrega colores literales.
- [ ] Sin secretos en el diff.

## Fuera de alcance

- WinForms (`StockControl/`) y el prototipo (`prototipo-web/`).
- Otras tablas. Usuarios en el celular es la tarjeta 84.
- Ficha, catálogo, Excel, PDF, WhatsApp de la orden y el modal de alta o edición.
- API, dominio, migraciones, RLS y permisos (siguen dueño y socio).
- xUnit.
- Mover el corte de 980 px del shell o agregar scroll horizontal (`.tabla-scroll`).
- Variables CSS nuevas. `Manual-de-usuario.md` (no hay dato nuevo).

## History

Al cerrar la tarjeta, en `backlog/History.md` (no en este plan):

1. Fila `#orden` 84 (tarjeta 83, Proveedores en el celular): estado **no** → **sí**, sin huecos.
2. Actualizar **Siguiente** a la próxima fila con estado **no** según `#orden`.
3. Línea en el **Log**: `2026-MM-DD · 83 Proveedores: la tabla cabe en el celular · sí · …` (cada proveedor se lee entero hasta 980 px; Nueva orden debajo del nombre si no entra; escritorio sigue en tabla).
4. Tildar los criterios en `backlog/83-proveedores-movil.md`.
