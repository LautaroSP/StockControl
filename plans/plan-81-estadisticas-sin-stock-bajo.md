# Plan 81 · Estadísticas: sacar stock bajo

Tarjeta: `backlog/81-estadisticas-sin-stock-bajo.md`. Depende de 17 Estadísticas. Solo plan: no hay código en este cambio.

## Resumen

En Rendimiento general, `estadisticas.component.ts` arma un `div.split` con dos paneles: «Ventas por grupo de precio» y «Stock bajo actual». El segundo muestra el título, el conteo `resumen.stockBajo.length` («en alerta») y la tabla (local si está «Todos mis locales», código, producto, stock y umbral). Si la lista pasa de 50 filas, un `IntersectionObserver` (`#masStock`, `stockVisible`, `masStockBajo`) pide más. En el celular el mismo bloque baja a una columna porque `.split` pasa a `1fr` bajo 980 px.

`resumen.stockBajo` llega en `ResumenEstadisticasDto` (`api.service.ts`, ítems `ItemStockBajoDto`). `GET /estadisticas` devuelve el `ResumenEstadisticas` de `ServicioEstadisticas.Calcular`, que arma la lista con el umbral `UmbralStockBajo` de cada local (si falta, 5), sin sector ni genérico.

Productos ya filtra con la casilla «Stock bajo» (`productos.component.ts` → `stockBajo` en el listado). Configuración ya guarda «Umbral de stock bajo» (`configuracion.component.ts`, `form.umbralStockBajo`). Esos dos quedan como están.

Esta tarjeta saca de Estadísticas el título, el conteo y la tabla, en escritorio y en celular. El resto de la pantalla sigue igual. El endpoint y el dominio siguen devolviendo el campo.

## Decisiones

| Tema | Decisión |
|---|---|
| Qué sale | El `<section>` «Stock bajo actual»: título, `N en alerta`, texto de lista vacía, tabla y el centinela `#masStock`. |
| Dónde | Escritorio y celular. Es el mismo template; no hay markup aparte para el ancho chico. |
| API | `GET /estadisticas` queda quieto. Sigue devolviendo `resumen.stockBajo`. |
| Dominio | `ItemStockBajo`, `ResumenEstadisticas.StockBajo` y el armado en `ServicioEstadisticas.Calcular` se quedan. El test que ya cubre ese filtro se queda. |
| DTO del cliente | `ItemStockBajoDto` y `stockBajo` en `ResumenEstadisticasDto` se quedan. El componente asigna el resumen entero y los literales siguen con `stockBajo: []` para compilar. La plantilla deja de leerlo. |
| Scroll de la tabla | Se borra lo que solo paginaba esa tabla: `stockTope`, `ViewChild('masStock')`, el `IntersectionObserver`, `stockVisible`, `masStockBajo`, `seguirSiSigueVisible`, y los imports que queden sin uso (`AfterViewChecked`, `OnDestroy`, `ElementRef`, `NgZone`, `ViewChild`, `ItemStockBajoDto`). La clase queda en `OnInit`. |
| Panel de grupos | Se quita el `div.split` que envolvía grupos y stock bajo, para que «Ventas por grupo de precio» no quede en media columna con la derecha vacía. Título, vacío y tabla de grupos siguen igual. El otro `div.split` (top productos) no se toca. `.split` en `styles.css` no se toca: lo usan Proveedor y Grupos. |
| Pestañas | Rendimiento general y Ventas del día quedan como están. Acomodarlas en el celular es la tarjeta 80. |
| Productos | La casilla «Stock bajo», el resaltado de fila y `umbralStockBajo` del listado no se tocan. |
| Configuración | El campo «Umbral de stock bajo» no se toca. Sigue alimentando el filtro de Productos y, mientras el dominio calcule la lista, también `stockBajo` del resumen. |
| CSS | Solo se borra markup. No hay variables nuevas ni cambio de tema. |

## Archivos

**Angular (`src/StockControl.Web/src/app/`)**
- `paginas/estadisticas.component.ts`: borrar la sección, el `div.split` de ese par, y el observer. Dejar el panel de grupos con el mismo contenido.

**Quedan quietos**
- `servicios/api.service.ts`: `ItemStockBajoDto`, `ResumenEstadisticasDto.stockBajo`, `estadisticas()`.
- `src/StockControl.Dominio/ServicioEstadisticas.cs`.
- `src/StockControl.Api/Program.cs`: `GET /estadisticas` y la lectura de `UmbralStockBajo` para ese cálculo.
- `paginas/productos.component.ts` y `paginas/configuracion.component.ts`.
- `src/StockControl.Tests/ServicioEstadisticasTests.cs`.
- `styles.css`.
- WinForms (`StockControl/`).

## Pasos

1. **Plantilla.** En `estadisticas.component.ts`, borrar la sección «Stock bajo actual» y el `div.split` que la junta con «Ventas por grupo de precio». El `<section>` de grupos queda con su título, el vacío y la tabla.
2. **Observer.** Sacar el scroll infinito de esa tabla y los imports que ya no se usen. `cargar()` sigue pidiendo `api.estadisticas` y guardando `resp.resumen` (con `stockBajo` adentro, sin mostrarlo).
3. **Revisión.** En escritorio y en celular (hasta 980 px, y un ancho de 360 px): Estadísticas no muestra el título, «en alerta» ni la tabla. Rendimiento, ventas del día, top, mix, comparativa, deuda y grupos se ven como antes. Las dos pestañas no se reacomodan. En Productos la casilla «Stock bajo» filtra. En Configuración el umbral se edita y se guarda.
4. **Cierre.** Tildar criterios y actualizar History. Sin migración y sin test nuevo.

## Tests

Sin test de dominio nuevo: se deja de mostrar un bloque y no hay regla nueva.

`Estadisticas_stock_bajo_filtra_por_umbral_y_excluye_sector_y_genericos` sigue, porque `Calcular` sigue armando `StockBajo`. No se borra ni se reescribe.

## Criterios

Los de la tarjeta:

- [ ] Estadísticas no muestra «Stock bajo actual», ni en ancho completo ni en el celular.
- [ ] Productos sigue pudiendo filtrar por stock bajo.
- [ ] Sin test de dominio: se deja de mostrar un bloque, no hay regla nueva.

Además:

- [ ] No aparecen el conteo «en alerta» ni la tabla de productos bajo el umbral.
- [ ] «Ventas por grupo de precio» conserva título, vacío y columnas, y ocupa el ancho del panel.
- [ ] El otro `div.split`, las pestañas, el resto de Estadísticas, el umbral de Configuración y la caja no cambian.
- [ ] `GET /estadisticas` sigue devolviendo `stockBajo`. El dominio no se borra.

## Fuera de alcance

- Reacomodar Rendimiento general y Ventas del día en el celular (tarjeta 80).
- Filtro «Stock bajo» de Productos, resaltado de filas y umbral que devuelve el listado.
- Campo «Umbral de stock bajo» de Configuración y la clave `UmbralStockBajo`.
- Casilla «Stock bajo» y el aviso naranja de la caja.
- Recortar `stockBajo` del JSON, de `ServicioEstadisticas` o del DTO.
- Dejar de cargar productos o umbrales en `GET /estadisticas`.
- Variables CSS, modo oscuro y `styles.css`.
- WinForms.
- `Manual-de-usuario.md` (no describe este bloque).

## History

Al cerrar la tarjeta, en `backlog/History.md`:

1. Fila `#orden` 82 (tarjeta 81): estado **no** → **sí**, sin huecos.
2. **Siguiente** sigue en **#60 · 57 Tiendas: buscar producto**. Esa fila sigue en **no** y es la próxima por `#orden`. La 82 (chevron) va después.
3. Línea en el **Log**: `2026-MM-DD · 81 Estadísticas: sacar stock bajo · sí · Sale el bloque Stock bajo actual en escritorio y celular. El filtro de Productos y el umbral quedan. El API sigue devolviendo stockBajo`.
4. Tildar los criterios en `backlog/81-estadisticas-sin-stock-bajo.md`.
