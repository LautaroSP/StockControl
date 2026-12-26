# Plan 102 · Caja y producto: sector con cantidad 1

Tarjeta: `backlog/102-sector-cantidad-uno.md`. Depende de 13 Producto sector y 07 Venta en caja. Solo plan: no hay código en este cambio.

## Resumen

El sector ya no descuenta stock (`ServicioCobro` sale de `DescontarStock` si `ProductoSector`) y en caja entra pidiendo el precio, con cantidad 1 y en otra línea. Faltan dos cosas:

1. El alta y la edición muestran Stock si no es indumentaria, **incluido el sector**. El API guarda `pedido.Cantidad`.
2. El input de cantidad del carrito queda en todas las líneas. El cobro acepta esa cantidad y cobra precio × cantidad.

«Por kilo» no es un tipo de producto. Es `PrecioPorKilo > 0` y una línea con `porKilo` salida del modo balanza. Ahí la cantidad es el peso.

## Decisiones

| Tema | Decisión |
|---|---|
| Sector sin venta por kilo | Cantidad 1, no editable. El mismo sector otra vez es otra línea: eso ya pasa. |
| Línea `porKilo` | La cantidad sigue siendo el peso. Común por kilo sigue descontando stock. Sector por kilo no. |
| Cobro | Forzar cantidad 1 si es sector y no es venta por kilo real (`PorKilo` y `Balanza.EnListado`). Un `PorKilo` sin precio por kilo no esquiva la regla. No rechazar: un POST a mano no rompe la venta. |
| Cantidad negativa | `ItemVentaPedido.Cantidad` tiene `[Range(0.001, 999999)]`: el filtro corta lo negativo antes del cobro. El dominio, si igual llega un sector negativo con la config habilitada, fuerza −1. |
| Stock | Ocultar el campo. Al tildar sector y al guardar, cantidad 0. POST y PUT de producto ponen `Cantidad = 0`. `POST /productos/{id}/stock` responde 400. Sumar stock no aplica a un sector. |
| Espera | Al cargar, si es sector y no es por kilo, mostrar 1. No cambiar la inferencia de `PorKilo` en `ServicioPedidosEspera`. |
| Sin conexión, fiar, MP | Pasan por `ServicioCobro.Cobrar`. Un cambio en el dominio los cubre. |
| Tienda | El sector no se publica. |

## Qué hay hoy

Alta, `productos.component.ts`: Stock si `!form.esIndumentaria`. `cambiarSector` no pone la cantidad en 0.

Caja: el sector pide precio y hace `push` con `cantidad: 1`, después `enfocarCantidad()`. El input `#cant` está en todas las líneas.

Cobro: `ArmarLinea` copia `item.Cantidad`. Un sector con cantidad 3 cobra el triple y no mueve stock.

## Dominio

En `ServicioCobro.Cobrar`, después de resolver el producto y antes de armar la línea: si es sector y no es venta por kilo real, cantidad 1 (o −1 si vino negativa). Helper corto `CantidadDeSector`. `Balanza.EnListado` ya existe.

## API

Sin endpoint nuevo. En `Program.cs`:

- POST y PUT de producto: si es sector, `Cantidad = 0`.
- POST de stock: si es sector, 400 «Un producto sector no tiene stock.»

## Angular

- `productos.component.ts`: Stock solo si no es indumentaria y no es sector. Tildar sector pone cantidad 0. Guardar manda 0. Sumar stock no abre para sector.
- `caja.component.ts`: la línea de sector sin `porKilo` muestra `1` y no tiene input. `itemsActivo` manda 1. Al agregar, foco al lector. Al cargar espera, cantidad 1.
- `balanza-caja.component.ts`: no se toca.
- `styles.css`: `.cant-fija` del mismo ancho que `input.cant`, con variables.

## Tests

En `ServicioCobroTests`:

- `Sector_con_cantidad_distinta_de_1_queda_en_1`
- `Sector_por_kilo_conserva_el_peso`
- `Sector_con_PorKilo_sin_precio_por_kilo_queda_en_1`
- `Dos_lineas_del_mismo_sector_se_cobran_aparte`

Siguen valiendo `Sector_no_mueve_stock`, `Descuento_no_aplica_a_sector` y `Por_kilo_usa_el_precio_cargado_y_descuenta_stock_del_comun`.

## Pasos

1. Dominio y los cuatro tests.
2. API: stock 0 y rechazar sumar stock.
3. Productos: ocultar Stock.
4. Caja: cantidad fija, espera, foco al lector.
5. CSS mínimo.
6. `dotnet test` y `ng build`.
7. Navegador: alta sin Stock, caja con 1, dos líneas del mismo sector, genérico editable, balanza con peso, ticket, espera, sin conexión.
8. Cierre: criterios, History, manual (la cantidad del sector no se edita; el por kilo sí).

## Archivos

- `src/StockControl.Dominio/ServicioCobro.cs`
- `src/StockControl.Tests/ServicioCobroTests.cs`
- `src/StockControl.Api/Program.cs`
- `src/StockControl.Web/src/app/paginas/productos.component.ts`
- `src/StockControl.Web/src/app/paginas/caja.component.ts`
- `src/StockControl.Web/src/styles.css`
- `src/StockControl.Web/public/manual-de-usuario.md`

No tocar: genérico, común, indumentaria, balanza, WinForms, tienda.

## Riesgos

- Un carrito o una espera viejos con sector y cantidad distinta de 1: el front y el servidor dejan 1. Queda aceptado.
- Si solo se oculta Stock y el POST de stock sigue abierto, se puede cargar stock a un sector.
