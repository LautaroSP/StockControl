# Caja y producto: sector con cantidad 1

- **Roles:** dueño (alta) · empleado y dueño (caja)
- **Tipo:** arreglo
- **Depende de:** 13 Producto sector, 07 Venta en caja

## Qué

Un producto sector no lleva cantidad. En el alta y en la edición no se pide stock. En el carrito la cantidad es siempre 1: no hay campo para cambiarla.

Si el mismo sector entra otra vez, es otra línea con cantidad 1.

## Reglas

- El sector no descuenta stock (sigue la 13).
- Por kilo sigue usando la cantidad como peso. El genérico sigue pudiendo cambiar cantidad.
- El cobro rechaza o fuerza cantidad 1 si llega un sector con otra cantidad.

## Criterios de aceptación

- [x] Alta y edición de un sector no muestran Stock.
- [x] En el carrito, la línea de sector muestra 1 y no se puede editar.
- [x] El cobro de un sector queda con cantidad 1.
- [x] Test xUnit: cobro de sector con cantidad distinta de 1 no pasa, o queda en 1.

## Fuera de v1

- Cantidad distinta de 1 en un sector.
