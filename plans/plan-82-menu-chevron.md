# Plan 82 · Menú: el chevron del color del texto

Tarjeta: `backlog/82-menu-chevron.md`. Depende de 31 Iconos. Solo plan: no hay código en este cambio.

## Resumen

Los grupos Reportes, Tienda, Administración y Configuración son botones `.nav-grupo` en `shell.component.ts`. Cada uno lleva `<span class="flecha">▸</span>` y `aria-expanded`. El botón ya pinta el texto con `--sidebar-text` (`#e8f3ec` en claro y en oscuro) sobre la barra `--forest`. El `span` no hereda ese color: la regla global `.flecha { color: var(--ink-soft) }` lo pisa. `--ink-soft` es el gris de tablas y textos secundarios (`#4a574f` en claro, `#a8b8b0` en oscuro) y casi no se lee sobre el verde.

El arreglo es una sola propiedad en la regla que ya existe, `.nav-grupo .flecha`: `color: var(--sidebar-text)`. Esa especificidad (dos clases) gana a `.flecha` (una clase) aunque la regla global esté más abajo en `styles.css`. El giro al abrir queda en `.nav-grupo[aria-expanded="true"] .flecha`. El mismo markup y la misma hoja cubren el escritorio y el menú del celular (`.sidebar.abierto` bajo 980 px).

## Decisiones

| Tema | Decisión |
|---|---|
| Selector | `.nav-grupo .flecha`. No se toca la regla global `.flecha`. |
| Color | `color: var(--sidebar-text)` en esa regla. Sin variable nueva y sin regla aparte para `[data-tema="oscuro"]`: claro y oscuro ya definen `--sidebar-text`. |
| Dónde | Se agrega la propiedad a la regla existente de `styles.css` (hoy solo `font-size` y `transition`). |
| Giro | Se deja `.nav-grupo[aria-expanded="true"] .flecha { transform: rotate(90deg); }`. El color sigue aplicando con el grupo abierto y cerrado. |
| Opacidad | El botón sigue en `opacity: .65` y en `1` al hover. La flecha queda al mismo tono que la etiqueta del grupo. |
| Markup | Los cuatro `span.flecha` de `shell.component.ts` no se cambian. |
| Otras flechas | Siguen en `.flecha` / `.flecha.abierta` con `--ink-soft`: secciones de Productos e Informes. El carrusel de la tienda usa `.carrusel-flecha` y no entra en este selector. |
| Tests | Sin xUnit. Es color, no hay regla de dominio. |

## Archivos

**CSS (`src/StockControl.Web/src/styles.css`)**
- Regla `.nav-grupo .flecha`: sumar `color: var(--sidebar-text)`.

Nada más. No se editan `shell.component.ts`, `.flecha`, `.flecha.abierta`, `.carrusel-flecha`, el prototipo ni WinForms.

## Pasos

1. En `.nav-grupo .flecha`, agregar `color: var(--sidebar-text)`. Dejar `font-size` y `transition` como están.
2. Confirmar que `.nav-grupo[aria-expanded="true"] .flecha` sigue solo con el `rotate(90deg)`.
3. Revisar en el navegador, tema claro y oscuro, barra de escritorio y menú del celular (ancho ≤ 980 px, barra abierta). Dueño ve los cuatro grupos; un empleado ve al menos Reportes, con la misma regla.
4. Abrir y cerrar cada grupo visible: la flecha gira y el color no cambia.
5. Mirar una flecha de sección en Productos o Informes y una flecha del carrusel de la tienda: siguen como hoy.
6. Al cerrar la tarjeta: tildar criterios y actualizar History (abajo). Este plan no los toca.

## Tests

Sin xUnit y sin test de dominio. La tarjeta lo dice: es el color de la flecha, no hay regla nueva.

Comprobación visual:

- Flecha legible sobre el verde, grupo cerrado y abierto, en claro y en oscuro.
- Escritorio y menú del celular (misma barra, clase `.sidebar.abierto`).
- `aria-expanded="true"` sigue girando la flecha 90°.
- Secciones de Productos, el bloque Ventas de Informes y `.carrusel-flecha` no cambian de color.

## Criterios

Los de la tarjeta:

- [ ] La flecha se lee sobre el verde del menú, abierta y cerrada.
- [ ] Abrir y cerrar el grupo sigue igual.
- [ ] Sin test de dominio: es el color de la flecha, no hay regla nueva.

Además:

- [ ] El color sale de `var(--sidebar-text)` en `.nav-grupo .flecha`, en claro y en oscuro.
- [ ] La regla global `.flecha` sigue en `var(--ink-soft)`.
- [ ] Sin secretos en el diff. Sin cambios de TypeScript, API ni WinForms.

## Fuera de alcance

- Otras flechas de la app (secciones de Productos, Informes, carrusel de la tienda, categorías, carrito).
- Cambiar la opacidad del grupo, el verde de la barra o el tamaño de la flecha.
- Variables CSS nuevas, colores sueltos o una regla solo de modo oscuro.
- Markup, `aria-expanded` o la lógica `alternar` / `abierto` del shell.
- Iconos (tarjeta 31), prototipo y WinForms.
- Tests xUnit.

## History

Al cerrar la tarjeta, en `backlog/History.md`:

1. Fila `#orden` 83 (tarjeta 82, Menú: chevron): estado **no** → **sí**, sin huecos.
2. Actualizar **Siguiente** a la primera fila que siga en **no**, según `#orden`.
3. Línea en el **Log**: `2026-MM-DD · 82 Menú: chevron · sí · La flecha de los grupos usa --sidebar-text`.
4. Tildar los criterios en `backlog/82-menu-chevron.md`.
