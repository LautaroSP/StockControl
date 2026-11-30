# Plan 84 · Usuarios en el celular

Tarjeta: `backlog/84-usuarios-movil.md`. Depende de 05 Empleados. Solo plan: no hay código en este cambio.

## Resumen

`usuarios.component.ts` lista en `table.data` las columnas Nombre, Usuario, Rol, Locales, Estado y una celda de acciones. Esa celda es `td.num`: `white-space: nowrap` y `width: 1%`, y `table.data .btn` tampoco parte el texto. Editar, Desactivar (o Activar), Reiniciar clave y Cerrar sesiones quedan en una sola línea y la tabla se sale de la pantalla. La página no usa `.tabla-scroll`. El corte del panel ya es `@media (max-width: 980px)` en `styles.css`.

Esta tarjeta solo acomoda ese ancho. Hasta 980 px cada usuario se lee entero. Si los botones no entran al lado, van debajo. Por encima de 980 px la tabla sigue en una fila. No hay regla de dominio nueva.

## Decisiones

| Tema | Decisión |
|---|---|
| Corte | 980 px, el `@media (max-width: 980px)` del panel (el de `.app` y `.sidebar`). No el del landing. |
| Cada usuario | En ese corte la fila de Usuarios es un bloque de ancho completo. Se leen Nombre, Usuario, Rol, Locales, Estado y las acciones, sin scroll horizontal. |
| Datos | Cada dato muestra su etiqueta y el valor. El texto parte línea (`overflow-wrap`). Locales largos no se cortan con puntos suspensivos. |
| Botones | Siguen en este orden: Editar, Desactivar o Activar, Reiniciar clave, Cerrar sesiones. Van en una fila con `flex-wrap`. Si entran al lado, se quedan; si no, bajan. Cada rótulo sigue en una línea (`table.data .btn`). |
| Escritorio | Por encima de 980 px no hay reglas nuevas: una fila, las mismas columnas, la celda `num` como hoy. |
| Alcance del CSS | Selector acotado a `sc-usuarios table.data`. El resto de `table.data` no cambia. |
| Encabezado | En el corte, la fila de títulos se oculta a la vista: cada campo lleva su nombre. Sigue en el DOM. |
| Colores | Solo variables ya definidas (`--ink`, `--ink-soft`, `--panel`, `--line`, `--table-row`, `--table-hover`, `--danger`). Sin hex nuevos. El tema oscuro sale de `:root[data-tema="oscuro"]`. |
| Permisos | No se toca `puedeEditar` ni `sesion.esDuenoTitular()`. Los mismos `@if` deciden qué botones hay. |
| Tests | Sin xUnit. |

## Archivos

**Angular (`src/StockControl.Web/src/app/`)**
- `paginas/usuarios.component.ts`: solo el template de la tabla. Clase para acotar el CSS, `data-etiqueta` en Nombre, Usuario, Rol, Locales y Estado, y la celda de acciones preparada para el `flex-wrap`. Los `@if` de Editar, Desactivar/Activar, Reiniciar clave y Cerrar sesiones quedan iguales. No se tocan métodos, el modal ni «Nuevo usuario».

**CSS (`src/StockControl.Web/src/styles.css`)**
- Dentro del `@media (max-width: 980px)` del panel: la tabla de Usuarios pasa a bloques de ancho 100 %, con etiqueta por campo y acciones que saltan de línea. Ahí se anula el `nowrap` y el `width: 1%` de `td.num`, solo en esa tabla.
- Por encima de 980 px, ninguna regla nueva.

## Pasos

1. **Marcar la tabla.** Clase y etiquetas en el template de Usuarios, sin mover botones ni condiciones.
2. **Bloque hasta 980 px.** Cada usuario a ancho completo: Nombre, Usuario, Rol, Locales y Estado se leen enteros. El encabezado de columnas no se muestra.
3. **Acciones.** `flex-wrap` en la celda. Si no entran al lado, quedan debajo. El `nowrap` de `.num` no aplica en ese corte.
4. **Escritorio.** Confirmar que por encima de 980 px la fila es la de hoy.
5. **Navegador.** A 360 px y en escritorio, tema claro y oscuro. Dueño titular con usuario activo (Editar, Desactivar, Reiniciar clave, Cerrar sesiones) e inactivo (Activar en lugar de Desactivar). Quien no es dueño titular no ve Cerrar sesiones. Si `puedeEditar` es falso, la fila no muestra acciones. Lista vacía y error siguen igual.
6. **Cierre.** Tildar criterios y actualizar History. Sin test xUnit.

## Tests

Sin xUnit. La tarjeta lo dice: es el ancho de la pantalla, no hay regla nueva. La prueba es el paso 5 en el navegador.

## Criterios

Los de la tarjeta:

- [ ] En el celular se ven las acciones del usuario sin salir de la pantalla.
- [ ] En el escritorio la tabla no cambia.
- [ ] Sin test de dominio: es el ancho de la pantalla, no hay regla nueva.

Además:

- [ ] Hasta 980 px se leen Nombre, Usuario, Rol, Locales, Estado y las acciones.
- [ ] Si los botones no entran al lado, van debajo, en el mismo orden y con los mismos textos.
- [ ] Dueño titular, socio y empleado ven los mismos botones que hoy.
- [ ] Claro y oscuro solo con variables CSS.
- [ ] Sin secretos en el diff.

## Fuera de alcance

- WinForms (`StockControl/`).
- API, dominio, migraciones y tests xUnit.
- Cambiar `puedeEditar`, `esDuenoTitular`, el alta, la edición, desactivar, reiniciar la clave o cerrar sesiones.
- La tabla de usuarios del admin (`admin.component.ts`).
- Otras tablas `table.data` (proveedores, medios de pago, categorías, ofertas, combos).
- Barra «Nuevo usuario», modal, diálogos de confirmación y de clave.
- Envolver la tabla en `.tabla-scroll` para esconder el desborde.
- `Manual-de-usuario.md`: no hay comportamiento nuevo.

## History

Al cerrar la tarjeta, en `backlog/History.md`:

1. Fila `#orden` 85 (tarjeta 84): estado **no** → **sí**, sin huecos.
2. Actualizar **Siguiente** a la próxima tarjeta en **no** según `#orden`. Cerrar esta no la convierte en la siguiente: hoy **Siguiente** es **#60 · 57**. La de atrás en el tablero es `#orden` 86, tarjeta 85 (Medios de pago en el celular).
3. Línea en el **Log**: `2026-MM-DD · 84 Usuarios en el celular · sí · …` (cada usuario se lee entero hasta 980 px; los botones bajan si no entran al lado; el escritorio sigue en una fila).
4. Tildar los criterios en `backlog/84-usuarios-movil.md`.
