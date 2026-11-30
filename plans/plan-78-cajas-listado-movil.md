# Plan 78 · Cajas: listado en el celular

Tarjeta: `backlog/78-cajas-listado-movil.md`. Depende de 25 Consulta de cajas cerradas. Solo plan: no hay código en este cambio. El detalle de la caja y de la venta es la tarjeta 79.

## Resumen

`cajas.component.ts` lista los cierres en una `table.data` de cinco columnas: Puesto (`nroCaja`), Fecha (`fechaHora`), Quién (`nombreCierre`), Tickets y Total (ambas con clase `num`). `table.data` ocupa el 100 % del panel, pero el contenido no se achica: `.num` lleva `white-space: nowrap` y `width: 1 %`, la fecha trae día y hora, y el nombre puede ser largo. En un celular las cinco columnas juntas se salen a la derecha.

La barra de filtros (desde, hasta, quién cerró, medio, Buscar y el conteo) está en un `.toolbar`, que ya hace `flex-wrap`. Los `input` y `select` no tienen tope de ancho: un valor largo puede empujar el panel.

Esta tarjeta hace dos cosas, solo en la pantalla Cajas cerradas y solo hasta 980 px:

1. Cada cierre se lee entero: puesto, fecha, quién, tickets y total, sin scroll horizontal.
2. Los filtros siguen usables, apilados dentro del panel.

Por encima de 980 px la tabla queda como está. Tocar un cierre sigue llamando a `abrir(idCierre)`. No hay regla de dominio nueva.

## Decisiones

| Tema | Decisión |
|---|---|
| Corte | El mismo corte que el shell: `@media (max-width: 980px)` (el de `.app`, no el de la landing). |
| Escritorio | Por encima de 980 px no se agrega CSS de la tabla. Sigue `table.data` con Puesto, Fecha, Quién, Tickets y Total. |
| Listado móvil | Segunda lista, clase `lista-cierres-movil`, solo visible hasta 980 px. La tabla del listado lleva además `lista-cierres` y se oculta en ese corte. No se convierte `table.data` en bloques: así las otras tablas de la página no cambian. |
| Una ficha | Cada ítem de `items` es una ficha. Adentro, cinco filas con etiqueta y valor: Puesto, Fecha, Quién, Tickets, Total. Los mismos campos y el mismo formato (`fechaHora`, `dinero`). |
| Quién y fecha | El valor puede partirse (`minmax(0, 1fr)`, `overflow-wrap: anywhere`). No se recorta con puntos suspensivos: el criterio es ver el nombre. |
| Toque | La ficha entera llama a `abrir(c.idCierre)`, igual que `tr.clickable`. No se agrega otro botón. |
| Filtros | Clase `filtros-cajas` solo en esa barra. Hasta 980 px, fechas, «Quién cerró» y «Medio» ocupan el ancho del panel (`width: 100%`, `max-width: 100%`, `min-width: 0`) y pasan a la línea de abajo. Buscar y «N cierres» siguen visibles. No se toca el `.toolbar` global. |
| Colores | Solo variables que ya existen: `--ink`, `--ink-soft`, `--panel`, `--line`, `--table-row`, `--table-hover`. Sin hex nuevo. Sirve en claro y oscuro. |
| Alcance del CSS | Reglas con `.lista-cierres` y `.filtros-cajas`. El desglose, la tabla de ventas y el cuadro de la venta no llevan esas clases. |
| Sin dominio | No hay endpoint, DTO ni migración. `buscar()`, `consultaCajas` y `abrir` quedan igual. |

## Archivos

**Angular (`src/StockControl.Web/src/app/`)**
- `paginas/cajas.component.ts`: clase `filtros-cajas` en la barra de fechas / quién / medio. Clase `lista-cierres` en la tabla del listado (la de Puesto, Fecha, Quién, Tickets, Total). Debajo, `lista-cierres-movil` con el mismo `@for` de `items` y el mismo `(click)="abrir(c.idCierre)"`. Vacío, error y unificar no se reescriben.

**CSS (`src/StockControl.Web/src/styles.css`)**
- Dentro del `@media (max-width: 980px)` del shell: ocultar `table.lista-cierres`, mostrar `.lista-cierres-movil`, ficha en columna, filtros al 100 % del ancho.
- Por encima de 980 px: `.lista-cierres-movil { display: none; }`. La tabla no recibe reglas nuevas.

No se tocan API, dominio, tests, WinForms ni `prototipo-web/`.

## Pasos

1. **Marcas en la pantalla.** `filtros-cajas` en la barra. `lista-cierres` en la tabla del listado. Lista móvil con las cinco filas y `abrir(c.idCierre)`.
2. **CSS del corte.** Hasta 980 px, fichas y filtros como en Decisiones. Por encima, la lista móvil no se ve y la tabla no cambia.
3. **Revisión.** 360 px y justo bajo 980 px: las cinco filas entran, no hay scroll horizontal, los filtros se usan y un toque abre el detalle. Por encima de 980 px la tabla se ve como hoy. Tema claro y oscuro.
4. **Cierre.** Tildar criterios y actualizar History. Sin xUnit.

## Tests

Sin xUnit. La tarjeta lo dice: es el ancho de la pantalla, no hay regla nueva. No se agrega proyecto ni test de dominio.

Revisión a mano, en claro y oscuro:

- 360 px: puesto, fecha, quién, tickets y total de cada cierre se leen enteros; la página no se corre a la derecha.
- Justo bajo 980 px: igual.
- Filtros: fechas `dd/mm/aaaa`, quién, medio y Buscar se pueden usar; el conteo se ve; «No hay cajas con esos filtros.» sigue.
- Tocar una ficha abre el detalle (el detalle en sí es la 79).
- Por encima de 980 px la tabla de cinco columnas se ve como antes.

## Criterios

Los de la tarjeta:

- [ ] En el celular se ve el puesto, la fecha, quién cerró, los tickets y el total de cada cierre.
- [ ] Tocar un cierre sigue abriendo el detalle.
- [ ] En el escritorio la tabla no cambia.
- [ ] Sin test de dominio: es el ancho de la pantalla, no hay regla nueva.

Además:

- [ ] Hasta 980 px los filtros (fechas, quién, medio, Buscar) caben en el panel.
- [ ] Colores solo con variables CSS, en claro y en oscuro.
- [ ] El desglose, la lista de ventas y el cuadro de la venta no se reestilan (tarjeta 79).

## Fuera de alcance

- El detalle de la venta y el de la caja cerrada: tarjeta 79. No entra el desglose (medio o usuario, cantidad, total), la lista de ventas (hora, total, método, Ver detalles), el cuadro de la venta ni Cerrar.
- Informes (tarjeta 77) y el resto de las pantallas móviles (73–76, 80–85).
- La barra superior («Cajas cerradas» / Ir a Informes) y el aviso de unificar.
- API, dominio, migraciones, permisos, RLS.
- WinForms en `StockControl/`.
- xUnit y tests de framework.
- Colores nuevos o un corte distinto de 980 px.

## History

Al cerrar la tarjeta, en `backlog/History.md`:

1. Fila `#orden` 79 (tarjeta 78, Cajas: listado en el celular): estado **no** → **sí**, sin huecos.
2. **Siguiente** sigue la primera fila en **no** por `#orden`. Hoy es **#60 · 57**. Cerrar la 78 no la pasa a la 79: la 79 es `#orden` 80 y hay filas anteriores abiertas.
3. Línea en el **Log**: `2026-MM-DD · 78 Cajas: listado en el celular · sí · …` (fichas hasta 980 px; la tabla de escritorio igual; el detalle queda en la 79).
4. Tildar los criterios en `backlog/78-cajas-listado-movil.md`.
