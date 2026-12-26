# Plan 103 · Caja: precio sin flechitas

Tarjeta: `backlog/103-caja-precio-sin-flechas.md`. Depende de 07 Venta en caja y 13 Producto sector. Solo plan: no hay código en este cambio.

## Resumen

En el carrito, el precio de sector, genérico o por kilo es `input type="number"` con `step="0.01"`. El navegador muestra flechas que suman de a 0,01, y `type="number"` no toma bien la coma. El diálogo al agregar sector o genérico ya es texto y parsea `replace(',', '.')`.

No hay regla nueva de dominio: el cobro ya recibe el precio unitario. Como la 32, no lleva test xUnit.

## Decisiones

| Tema | Decisión |
|---|---|
| Campo | `type="text"` e `inputmode="decimal"`. Ocultar las flechas por CSS deja la coma rota. |
| Parseo | El del diálogo: `Number((valor ?? '').trim().replace(',', '.'))`. No usar el parser de apertura de caja: ese borra el punto de miles. |
| Mientras se escribe | Guardar el texto en la línea (`textoPrecio`) para que `"10,"` no vuelva a `10`. El subtotal y el cobro leen `precioUnitario` ya parseado. |
| Alcance | Solo el input `.precio` del carrito, el que ya está detrás de `l.generico \|\| l.sector \|\| l.porKilo`. |
| Común | Sigue sin campo de precio. |
| Diálogo de alta | No entra: ya es texto y no tiene flechas. |
| Balanza y vista de cliente | No tienen este input. La línea por kilo se edita cuando ya está en el carrito. |
| Enter | Sigue `enterCantidad`: vuelve al lector. |
| Cantidad, descuento, pago | Siguen `type="number"`. |

## Cambios

`caja.component.ts`: el input de precio pasa a texto, sin `min` ni `step`. Un método `parsearPrecio` igual al del diálogo. Vacío o no numérico queda en 0, como un number vacío hoy.

`sesion.service.ts`: `textoPrecio?` en la línea del carrito. No se manda al API.

CSS: no hace falta. `.cart input.precio` no depende del tipo.

## Prueba en el navegador

- Sector, genérico y por kilo: sin flechas.
- `10,5` y `10.5`: la línea y el total usan 10,50. La coma no se borra al tipear.
- Enter vuelve al lector.
- Producto común: sin campo de precio.
- Vista de cliente, si está abierta: sigue el precio escrito.
- Tema claro y oscuro. En el celular, `inputmode="decimal"`.

## Pasos

1. Cambiar el input y el parseo.
2. `ng build`.
3. Probar en el navegador.
4. Al implementar: tildar la tarjeta y History. Sin test de dominio.

## Archivos

- `src/StockControl.Web/src/app/paginas/caja.component.ts`
- `src/StockControl.Web/src/app/servicios/sesion.service.ts`

No tocar diálogo, balanza, vista de cliente, dominio, API ni WinForms.

## Fuera de este plan

- Precio libre en un producto común.
- Sacar las flechas de cantidad.
- La tarjeta 102: si el sector deja de tener input de cantidad, Enter en el precio ya vuelve al lector.
