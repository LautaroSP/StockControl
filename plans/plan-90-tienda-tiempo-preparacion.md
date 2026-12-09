# Plan 90 · Tienda: tiempo de preparación

Tarjeta: `backlog/90-tienda-tiempo-preparacion.md`. Depende de 41, 50 y 37. Solo plan: no hay código en este cambio.

## Resumen

El local puede fijar un estimado default de preparación (minutos). Si es mayor a 0, el comprador lo ve en el carrito **antes de pedir**, con aviso de que es aproximado. En el panel, un botón aparte arma un `wa.me` con “en X minutos está listo para retirar / enviar”. No cambia el estado ni guarda el X en el pedido.

Se parece a la 55 (pedido mínimo): un entero en `Local`, se muestra en el carrito si > 0, y 0 apaga la vista y la precarga.

## Decisiones

| Tema | Decisión |
|---|---|
| Campo | `Local.MinutosPreparacion` (int, default 0). |
| Rango | 0 a 999. Entero. Fuera de rango → `ErrorNegocio`. |
| Quién configura | Dueño y socio (mismo PUT de Tienda › Configuración). Empleado no. |
| Comprador | Lo ve en el carrito/checkout si > 0, antes de confirmar. Texto: aproximado, puede ser menos o más. |
| Panel | Campo X + botón «Avisar en X min». No llama a cambiar estado. |
| Precarga | Si default > 0, el campo nace con ese valor. Si es 0, el campo arranca vacío / 0 y no abre WhatsApp hasta tipear un número > 0. |
| Persistencia del aviso | Ninguna. Solo arma el texto y abre `wa.me`. |
| Sin teléfono | No abre WhatsApp (mismo criterio que «Listo y avisar»). |
| Modalidad | `retiro` vs `envio` en el texto. |
| Listo (41) | No se toca. |
| Meta API | Fuera. |
| Empleado en panel | Necesita el default para precargar: va en la respuesta del listado de pedidos (meta), no solo en Configuración. |

## Migración

`TiempoPreparacion`: columna `MinutosPreparacion` integer NOT NULL DEFAULT 0 en `Locales`. Actualizar snapshot EF.

## Dominio

`ServicioTiempoPreparacion` (archivo nuevo, estilo `ServicioPedidoMinimo`):

- `Maximo = 999`
- `Asignar(Local, int minutos)` — valida rango y escribe
- `TextoAviso(nombreLocal, nombreComprador, numeroPedido, minutos, modalidad)` — null o vacío si minutos ≤ 0; si no, el mensaje con “aprox.” y retirar/enviar
- Opcional: `UrlWhatsApp(telefono, texto)` reutilizando lo que ya usa órdenes (`ServicioOrdenCompra.UrlWhatsApp`)

No hay entidad en el pedido. No hay caso de uso de “guardar estimado”.

## API

- `GET` / `PUT /configuracion/tienda`: leer y guardar `minutosPreparacion` (junto a `pedidoMinimo`).
- Catálogo público (`GET /tienda/{alias}` y lo que alimenta el carrito): incluir `minutosPreparacion` (0 si la tienda no muestra catálogo).
- `GET /pedidos-tienda` (panel): sumar `minutosPreparacion` del local en la respuesta (para precarga del empleado).
- Sin endpoint nuevo para “avisar”: el front arma el `wa.me` con el texto del dominio expuesto… o el front arma el mismo texto. Preferencia: **texto en el dominio** (testeable) y el front lo copia o lo pide en un helper compartido. En Angular el mensaje se arma igual que hoy en `panel-pedidos.component.ts` (`whatsApp`), pero con una función pura alineada al dominio; los tests cubren el dominio.

Contratos: `TiendaPedido`, DTO de configuración y DTO público de tienda.

## Angular

**Configuración** (`config-tienda.component.ts`)  
Campo «Tiempo de preparación (minutos)» cerca del pedido mínimo. Hint: 0 = no se muestra ni se precarga.

**Carrito** (`carrito-tienda.component.ts` / panel del carrito)  
Si `minutosPreparacion > 0`: línea visible antes de pedir, p. ej. «Preparación aproximada: X min (puede ser menos o más)».

**API client**  
`minutosPreparacion` en `ConfiguracionTiendaDto`, catálogo y listado del panel.

**Panel** (`panel-pedidos.component.ts`)  
- Al cargar el listado, guardar el default.  
- En el detalle: input numérico + botón «Avisar en X min».  
- Click: si X > 0 y hay teléfono → `window.open(wa.me…)` con el texto; si no, mensaje corto (sin teléfono / poné un tiempo).  
- No llama a `avanzarPedidoPanel`.

## Pasos

1. **Dominio + tests.** `Local.MinutosPreparacion`, `ServicioTiempoPreparacion`, tests de asignar y de texto.
2. **Migración** `TiempoPreparacion` + snapshot + `AppDbContext`.
3. **API.** Config, catálogo público y meta del listado de pedidos.
4. **Angular config + carrito.** Campo y aviso aproximado.
5. **Angular panel.** Input + botón sin cambiar estado.
6. **Prueba en el navegador.** Default 0 y 30; carrito; aviso retiro y envío; empleado con permiso; Listo y avisar sigue igual.
7. **Cierre.** Criterios, History, una línea en el manual (Tienda › Configuración y Pedidos).

## Tests

`src/StockControl.Tests/ServicioTiempoPreparacionTests.cs`:

- `Asignar_deja_en_cero`
- `Asignar_rechaza_negativo_y_fuera_de_rango`
- `TextoAviso_con_cero_no_arma_mensaje`
- `TextoAviso_retiro_dice_listo_para_retirar`
- `TextoAviso_envio_dice_listo_para_enviar`
- `TextoAviso_incluye_aproximado_y_minutos`

## Fuera de este plan

- Cambiar estados al avisar.
- Guardar `ListoAproximado` en `PedidoTienda`.
- Tiempo distinto por modalidad en configuración.
- API de WhatsApp Business.
