# Plan 80 · Estadísticas: las dos vistas en el celular

Tarjeta: `backlog/80-estadisticas-pestanas-movil.md`. Depende de 17 Estadísticas. Solo plan: no hay código en este cambio.

## Resumen

En `estadisticas.component.ts` el `.topbar` es un flex en fila (`space-between`, sin `flex-wrap`). A la izquierda van el título y las pestañas Rendimiento general / Ventas del día (`.tabs` / `.tab`). A la derecha, el `.row` con el local, el período (solo en Rendimiento general) y Actualizar.

`.tabs` y `.tab` son globales. La pestaña elegida ya usa `.tab.on` (`background: var(--panel)`, peso 650). El `@media (max-width: 980px)` de `styles.css` no toca `.topbar`, `.tabs` ni `.tab`. En el celular las dos vistas quedan sueltas, al lado del local y de Actualizar, y no se leen como par.

Hasta 980 px las dos pestañas van juntas, en una fila, del mismo tamaño y ocupando el ancho. La elegida se distingue con las variables de tema. Local, período y Actualizar pasan a la fila de abajo. Desde 981 px el topbar queda como está. El bloque Stock bajo actual no se toca (tarjeta 81).

## Decisiones

| Tema | Decisión |
|---|---|
| Corte | El mismo quiebre que ya usa la app: `@media (max-width: 980px)`. Hasta 980 px, el acomodo nuevo. Desde 981 px, el topbar actual. |
| Alcance | Solo el topbar de Estadísticas (`sc-estadisticas .topbar`). No se reescriben `.topbar`, `.tabs` ni `.tab` globales: la caja y el resto de pantallas siguen igual. |
| Par de vistas | En ese media, el `.tabs` del topbar es una fila (`flex-wrap: nowrap`, ancho 100 %). Cada `.tab` lleva `flex: 1 1 0` y el texto centrado. Mismo ancho las dos. El rótulo puede partir adentro del botón; la fila no. |
| Elegida | Se mantiene la clase `.on` y el click (`pestana = 'general'` / `'dia'`). En el par del celular, la elegida se pinta solo con variables ya definidas en claro y oscuro: fondo `var(--table-selected)`, borde `var(--moss)`, texto `var(--ink)`, peso 650. La otra sigue con `var(--table-head)` y `var(--line)`. Sin colores fijos. En el escritorio `.tab.on` no cambia. |
| Segunda fila | El `.topbar` de Estadísticas pasa a columna y estira el ancho. El título queda arriba. Debajo, la fila de las dos vistas. Después, el `.row` (local, período o fechas, Actualizar) ocupa el ancho y puede partirse entre sí. Esos controles no vuelven a sentarse al lado de las pestañas. En Ventas del día no hay período: la segunda fila es local y Actualizar. |
| Contenido | Cambiar de pestaña sigue mostrando Rendimiento general o Ventas del día. No se mueve lógica, datos ni el selector. |
| Stock bajo | El bloque «Stock bajo actual» queda en la plantilla. Sacarlo es la tarjeta 81. |
| Otras pestañas | «Por unidades» / «Por $ recaudado» (Top productos) no están en el topbar y no entran en este par. |
| Tests | Sin xUnit. No hay regla de dominio nueva. |

## Archivos

**Angular (`src/StockControl.Web/`)**
- `src/styles.css`: dentro del `@media (max-width: 980px)` de la app (el que ya pasa la grilla a una columna), reglas acotadas a `sc-estadisticas .topbar`, su `.tabs`, su `.tab` y el `.row`. Nada de hex nuevos.
- `src/app/paginas/estadisticas.component.ts`: sin cambio de comportamiento. El host `sc-estadisticas` alcanza para acotar el CSS. No hace falta una hoja de estilos del componente ni una clase nueva, salvo que el selector no llegue al topbar.

No hay dominio, API, migración ni WinForms.

## Pasos

1. **Fila de las dos vistas.** En el media de 980 px, el `.tabs` del topbar de Estadísticas ocupa el ancho, en una sola fila, con los dos botones del mismo tamaño.
2. **Elegida.** La que tiene `.on` se distingue con `--table-selected`, `--moss` e `--ink`. Probar tema claro y oscuro. El `.tab.on` de escritorio no se pisa.
3. **Segunda fila.** El topbar de Estadísticas en columna: título, par de vistas, y debajo local, período y Actualizar. El escritorio (más de 980 px) queda con el flex actual.
4. **Revisión.** En el navegador, ancho de celular (alrededor de 360 px) y escritorio. En las dos vistas, elegir una cambia el contenido. El bloque Stock bajo sigue. Las pestañas del top de productos y las de la caja no cambian.
5. **Cierre.** Tildar criterios y actualizar History. Sin test xUnit.

## Tests

Sin xUnit. La tarjeta lo dice: es el acomodo de los botones, no hay regla nueva.

Comprobación en el navegador:

- Hasta 980 px, Rendimiento general y Ventas del día en una fila, mismo ancho, ocupando el ancho. La elegida se distingue en claro y en oscuro.
- Elegir una sigue cambiando el contenido (KPIs del día o el rendimiento).
- Local, período (o las dos fechas) y Actualizar van en la fila de abajo, también en Ventas del día, donde no hay período.
- Desde 981 px el topbar se ve como hoy.
- Stock bajo actual sigue en pantalla.

## Criterios

Los de la tarjeta:

- [ ] En el celular las dos vistas se ven juntas y del mismo tamaño.
- [ ] Elegir una sigue cambiando el contenido.
- [ ] En el escritorio no cambia.
- [ ] Sin test de dominio: es el acomodo de los botones, no hay regla nueva.

Además:

- [ ] Hasta 980 px, local, período y Actualizar quedan en otra fila.
- [ ] La elegida se distingue en tema claro y en tema oscuro, solo con variables CSS.
- [ ] El bloque Stock bajo actual sigue (eso lo saca la 81).

## Fuera de alcance

- Quitar el bloque «Stock bajo actual», el conteo «en alerta» o su tabla. Eso es la tarjeta 81 (`backlog/81-estadisticas-sin-stock-bajo.md`), en celular y en escritorio.
- El filtro Stock bajo de Productos y el umbral de Configuración.
- WinForms (`StockControl/`) y el prototipo (`prototipo-web/`).
- API, dominio, migraciones, permisos.
- Pestañas «Por unidades» / «Por $ recaudado», y las pestañas de la caja.
- El `.topbar` de las demás pantallas.
- Cambiar métricas, períodos, locales o el texto de las vistas.
- Un corte distinto de 980 px.

## History

Al cerrar la tarjeta, en `backlog/History.md` (no en este plan):

1. Fila `#orden` 81 (tarjeta 80): estado **no** → **sí**, sin huecos.
2. **Siguiente** sigue en la primera tarjeta en **no** según `#orden`. Hoy es **#60 · 57**. No adelantar la 81: sacar Stock bajo es otra tarjeta (`#orden` 82).
3. Línea en el **Log**: `2026-MM-DD · 80 Estadísticas: pestañas en el celular · sí · Hasta 980 px las dos vistas juntas, mismo tamaño; local, período y Actualizar en la otra fila. Escritorio igual. Stock bajo queda para la 81.`
4. Tildar los criterios en `backlog/80-estadisticas-pestanas-movil.md`.
5. El manual no cambia: las dos vistas ya existen; solo se acomoda el celular.
