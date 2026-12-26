# Plan 107 · Caja: código que no existe, nuevo o genérico

Tarjeta: `backlog/107-caja-codigo-inexistente.md`. Depende de 07 Venta en caja, 11 Productos, 32 Teclado de la caja. Solo plan: no hay código en este cambio.

## Resumen

Al escanear un código que el local no tiene, la caja abre un popup con el código y tres botones: Agregar nuevo producto, Agregar como genérico y Cancelar. Mientras está abierto, el lector no hace nada. Todo el cambio es de Angular: sin API, dominio ni migración.

## Decisiones

| Tema | Decisión |
|---|---|
| Popup | Bloque propio en la caja, como el de talles (`tallePendiente`). No se usa `DialogoService.elegir`: un Enter del lector podría apretar el botón con foco. |
| Alta | Se reusa la de Productos: la caja navega a `/productos` con el código, y al guardar o cancelar vuelve. Los carritos ya se conservan al cambiar de pantalla (`guardarCarritos`). No se copia el formulario ni se separa en otro componente. |
| Cómo viaja el código | Por `SesionService`, en memoria, como `carritoPendiente`. No va en la URL. |
| Genérico | Se llama a `agregarGenerico()` como está. |
| Quién ve el alta | `sesion.esDueno()` (dueño, socio y admin), los mismos roles de `Permisos.PuedeCrearProducto`. La API ya rechaza al empleado. |
| Error del servidor | Si la búsqueda falla con conexión (500, 429), se muestra el error y no el popup: no se sabe si el código existe. |
| Sin conexión | Se busca en el catálogo guardado. Si no está, sale el popup con el alta deshabilitada y «Necesitás conexión». |

## Escaneos: qué pasa en cada momento

| Momento | Otro escaneo |
|---|---|
| Buscando el código anterior | Espera en una cola. Si el anterior existe, se procesa. Si no existe, se abre el popup y la cola se descarta. |
| Popup abierto | Se ignora entero, incluido el Enter. |
| Popup cerrado | Normal. |

La cola evita dos cosas: que un segundo código entre antes que el popup, y que se pierda un producto válido por escanear rápido.

## Angular

### `caja.component.ts`

- Estado: `codigoInexistente: string | null`, `buscandoCodigo` y `colaEscaneos: string[]`.
- `escanear()`: limpia el campo y, si `buscandoCodigo`, encola. Si no, llama a `procesarCodigo(codigo)`, que tiene la búsqueda de hoy (lista, API, catálogo guardado). Al terminar sigue con la cola.
- `escanearDesdeCache()`: donde hoy pone «No hay producto …», llama a `abrirCodigoInexistente(codigo)`.
- `abrirCodigoInexistente()`: guarda el código, vacía la cola y el campo del lector, y pasa el foco al contenedor del popup (`tabindex="-1"`), no a un botón.
- `puedeRobarFoco()`: suma `codigoInexistente === null`. Cubre la vuelta a la ventana y el reloj de 10 segundos.
- `atajo()` (`window:keydown`): con el popup abierto, Escape cancela y el resto de las teclas se frena con `preventDefault`, también F1–F4. Las combinaciones con Ctrl, Alt o Meta pasan, para no romper las del navegador.
- `nuevoDesdeCodigo()`: deja el código en `SesionService` y navega a `/productos`.
- `genericoDesdeCodigo()`: cierra el popup y llama a `agregarGenerico()`.
- `cancelarCodigo()`: cierra y vuelve al lector.
- `ngOnInit()`: después de restaurar los carritos, toma el código creado. Lo busca por la API y lo pasa a `agregarProducto()`, que ya pide el precio del sector o el talle. Si la búsqueda falla, muestra un error y no el popup.

### `sesion.service.ts`

- `pedirAltaDesdeCaja(codigo)` / `tomarAltaDesdeCaja()` y `dejarProductoCreado(codigo)` / `tomarProductoCreado()`. Tomar borra el valor.
- `limpiarCaja()` borra los dos: cambiar de local o salir no arrastra un código.

### `productos.component.ts`

- `ngOnInit()`: si hay un alta pedida y `esDueno()`, llama a `nuevo()`, carga el código y marca `vieneDeCaja`.
- Guardar con `vieneDeCaja`: deja el código guardado (puede haberlo corregido) y navega a `/caja`. Si la API rechaza, el formulario queda abierto con el error.
- Cancelar con `vieneDeCaja`: vuelve a `/caja` sin producto. El botón pasa a llamar a `cerrarForm()`.
- El alta normal no cambia.

### Popup y celular

- `role="dialog"`, `aria-modal="true"` y título «No tenés este producto», con el código abajo.
- Usa `.modal-back` y `.modal`, que ya limitan el alto y tienen scroll. Botones en columna, a lo ancho y de 44 px como mínimo.
- El código lleva `overflow-wrap: anywhere`. Colores solo por variables.
- Revisar también a 360 px el diálogo de nombre y precio y el formulario del alta, con el teclado abierto. Se corrige solo lo que no entre.

## Tests

No hay regla de dominio nueva. Las dos que pide la tarjeta ya tienen test xUnit:

- `PermisosTests.Empleado_no_crea_producto`
- `ServicioCobroTests.Generico_no_mueve_stock`

El popup, el foco y la cola se prueban en el navegador.

## Pasos

1. Popup con Cancelar, bloqueo del teclado y foco.
2. Cola de escaneos y separación entre «no existe» y error del servidor.
3. Genérico desde el popup.
4. Alta: `SesionService`, ida a Productos y vuelta al carrito.
5. Estilos y revisión a 360 px, claro y oscuro.
6. `dotnet test` y build de producción de Angular.
7. Prueba en el navegador (lista de abajo).
8. Cierre: criterios, History (estado, hueco de la 07 y Log), criterio de alta en la 07 y una línea en `Manual-de-usuario.md`.

## Prueba en el navegador

- Código inexistente como dueño y como empleado.
- Con el popup abierto: código existente + Enter, código inexistente + Enter, F2 y más de 10 segundos de espera. No cambia nada.
- Dos códigos seguidos con la red lenta: inexistente y existente (solo popup), existente e inexistente (entra el primero y sale el popup).
- Alta de un producto común, un sector y una indumentaria desde el carrito F2, con otro carrito cargado: vuelve a F2 y no se pierde nada.
- Cancelar el popup, el alta y el genérico; código duplicado en el alta.
- Sin conexión: el alta deshabilitada y el genérico entra.
- 360 px con un código largo, claro y oscuro.
- Con un lector real, si hay uno a mano.

## Riesgos

- `caja.component.ts` maneja el foco en varios lugares. El bloqueo queda en `puedeRobarFoco()` y `atajo()`, sin sumar otros.
- Después de elegir genérico, el diálogo de nombre acepta Enter: un escaneo ahí se escribe como nombre. Ya pasa hoy con el botón Genérico y queda igual.
- La 104 (error del alta) y la 106 (imprimir ticket) tocan los mismos archivos. Conviene no hacerlas en paralelo.

## Fuera de este plan

- La app de escritorio y el modo balanza.
- Recordar el código escaneado de un genérico.
