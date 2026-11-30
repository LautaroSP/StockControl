# Plan 73 · Caja: no saltar al lector en el celular

Tarjeta: `backlog/73-caja-movil-volver-arriba.md`. Depende de 07 Venta en caja y 32 Teclado de la caja. Solo plan: no hay código en este cambio.

## Resumen

En la caja, todo lo que devuelve el cursor al scanner pasa por `focoLector()` (`caja.component.ts`): cobrar, Enter en cantidad o descuento, cambiar de carrito, cerrar un diálogo, volver a la pestaña y el ocio de 10 s (`reiniciarOcio`). Ese método hace `lector.focus()`. El navegador, al enfocar el input, lo trae a la vista.

Hasta 980 px el shell deja de ser una pantalla fija: en `styles.css`, `@media (max-width: 980px)` pone `.app` en `height: auto; overflow: visible` y el menú pasa a barra sticky. Quien scrollea es la ventana, no `.main`. El lector está en `.topbar`, arriba. El carrito va primero (`.caja-grid > .cart { order: -1 }`). Al bajar a la lista y volver el foco al lector, la página salta al inicio.

Esta tarjeta hace dos cosas, solo en esa vista:

1. Enfocar el lector no mueve el scroll (cobro, carrito, ocio y volver a la pestaña).
2. Un botón flotante «Volver arriba» aparece si la ventana está scrolleada y lleva al inicio. Arriba del todo, no se muestra.

En escritorio (`> 980 px`) `.main` sigue scrolleando dentro de `.app` a `100vh`, y `focus()` queda como está: el scanner necesita ese foco.

## Decisiones

| Tema | Decisión |
|---|---|
| Dónde se corta el salto | Solo dentro de `focoLector`. Los demás llamados no se tocan: ya pasan por ahí. |
| Vista angosta | `window.matchMedia('(max-width: 980px)')`, el mismo corte en que el menú pasa a barra. Vale por ancho, también si el escritorio está angosto. |
| Foco en esa vista | `focus({ preventScroll: true })`. Se guarda `window.scrollY` y, si el navegador igual movió (pasa en móviles), se repone en el acto y en el frame siguiente. |
| Foco en escritorio | `focus()` sin opciones, como ahora. `puedeRobarFoco` y los 10 s de `reiniciarOcio` no cambian. |
| `autofocus` | Se deja en el input. El salto que molesta es el `focus()` de después, con la página ya bajada. |
| Qué scrollea | La ventana. En ≤980 px `.main` crece con el contenido y no es el scrollport. El botón lee `window.scrollY` y sube con `window.scrollTo`. |
| Cuándo se ve el botón | Con la vista angosta y `scrollY > 0`. En el tope, o en escritorio, no está en el DOM. |
| Al tocarlo | Solo sube al inicio (`behavior: 'smooth'`; `auto` si `prefers-reduced-motion: reduce`). No llama a `focoLector`: el ocio sigue devolviendo el foco sin mover el scroll. |
| Look | Clase en el `styles` del componente, dentro de `@media (max-width: 980px)`. Fondo `var(--panel)`, texto `var(--ink)`, borde `var(--line)`, sombra `var(--shadow)`. El modo oscuro ya redefine esas variables. Fijo abajo a la derecha, con `env(safe-area-inset-bottom)`. `z-index` 15: por debajo del diálogo (50) y del modal (20). También lleva `btn`, así la regla de impresión que oculta `.btn` lo tapa. |
| Archivos | Un solo archivo existente: `caja.component.ts`. `styles.css` no se edita. |

## Archivos

**Angular (`src/StockControl.Web/src/app/paginas/caja.component.ts`)**

- `focoLector`: rama angosta con `preventScroll` y reposición de `scrollY`; rama de escritorio igual que hoy.
- Template: botón `type="button"` con el texto «Volver arriba», `@if (mostrarVolverArriba)`, junto al toast (fuera del `@if (bloqueada())`, para que también sirva con el local vencido).
- `styles` del componente: reglas de `.volver-arriba` solo en `max-width: 980px`.
- `@HostListener('window:scroll')` y `@HostListener('window:resize')` actualizan `mostrarVolverArriba`. Un chequeo en `ngAfterViewInit` por si la caja abre ya scrolleada.
- La detección de cambios del componente es `Eager`: el `@if` se entera del scroll sin otra cosa.

No hay archivo nuevo, ni cambio de API, ni de dominio.

## Pasos

1. **Foco.** En `focoLector`, si la vista es angosta, enfocar con `preventScroll: true` y reponer `window.scrollY` si cambió (sincrónico y en el frame siguiente). Si no es angosta, `focus()` como está.
2. **Botón.** En el template, «Volver arriba» visible solo con vista angosta y `scrollY > 0`. El click hace `scrollTo({ top: 0 })`, suave salvo movimiento reducido.
3. **Estilo.** En el `styles` del componente, botón fijo abajo a la derecha con variables ya definidas (`--panel`, `--ink`, `--line`, `--shadow`) y margen de safe area. Sin color suelto.
4. **Scroll y resize.** Los dos `HostListener` y el chequeo de `ngAfterViewInit` prenden o apagan el botón. Al pasar de 980 px, desaparece; al volver a angosto, reaparece si sigue habiendo scroll.
5. **Cierre, cuando se implemente.** Chequeo manual (Tests). Ahí sí: tildar criterios y actualizar History como dice la sección History. Este plan no lo hace.

## Tests

No hay test xUnit. La tarjeta lo dice: es el scroll de la pantalla, no hay regla nueva del dominio. `puedeRobarFoco`, el ocio y el scanner no cambian de regla.

Chequeo manual:

- **~390 px** (vista angosta), tema claro y oscuro. Bajar la página. Esperar el ocio (10 s), confirmar una cantidad del carrito con Enter, cobrar (o el camino que llama a `focoLector`) y volver a la pestaña: el scroll no se mueve y el lector queda enfocado. El botón aparece al bajar, el toque lleva al inicio y arriba no se muestra.
- **Escritorio** (`> 980 px`). El lector toma el foco como hoy (el scanner lo necesita) y `.main` puede subir hasta el input. El botón no aparece aunque `.main` esté scrolleado.

## Criterios

Los de la tarjeta:

- [ ] En el celular, enfocar el scanner no tira la página para arriba.
- [ ] El botón flotante aparece al bajar y vuelve al inicio.
- [ ] En el escritorio, el foco del lector no cambia.
- [ ] Sin test de dominio: es el scroll de la pantalla, no hay regla nueva.

## Fuera de alcance

- WinForms (`StockControl/`).
- Cambiar `puedeRobarFoco`, los 10 s del ocio, atajos F1–F4 o el teclado `+` hacia el medio de pago.
- Dejar de enfocar el lector en el celular, o poner el input `readonly` para tapar el teclado: el scanner escribe en ese foco.
- El scroll interno de la lista (`.list-wrap .scroll`) y del carrito (`.cart .scroll`).
- Otras pantallas que no son la caja.
- Mover el corte de 980 px o rehacer la barra del menú.
- Test xUnit, migración, API.

## History

Este plan no toca `backlog/History.md` ni la tarjeta. La 73 sigue en **no**. **Siguiente** sigue en **#60 · 57 Tiendas: buscar producto** hasta que la tarjeta se implemente.

Al cerrarla, en el mismo cambio que el código:

1. Tildar los criterios en `backlog/73-caja-movil-volver-arriba.md`.
2. En `backlog/History.md`, fila `#orden` 74 (tarjeta 73): estado **no** → **sí**, sin huecos.
3. **Siguiente** queda en la 57. No pasa a la 74 ni a Categorías en el celular.
4. Una línea en el **Log**: `2026-MM-DD · 73 Caja: no saltar al lector en el celular · sí · En ≤980 px el foco del scanner no mueve el scroll y hay Volver arriba. Siguiente sigue en 57.`
