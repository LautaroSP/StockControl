# Informes: el detalle de la venta cabe en el celular

- **Roles:** empleado, dueño
- **Tipo:** UI — Informes
- **Depende de:** 10 Informes de ventas

## Qué

En Informes, al abrir una venta, el cuadro se corta. La tabla de productos y los botones Reimprimir, Copiar al carrito, Anular y Cerrar quedan afuera.

## Reglas

- Hasta 980 px, el cuadro entra en la pantalla. Si el contenido es más alto, se scrollea adentro del cuadro.
- La tabla de la venta (producto, cantidad, precio, costo y subtotal) no se sale del cuadro.
- Los botones se ven enteros y pasan a la línea de abajo si no entran juntos.
- El escritorio sigue con el cuadro de hasta 520 px.

## Criterios de aceptación

- [x] En el celular, abrir una venta muestra el detalle y los botones enteros.
- [x] En el escritorio el cuadro no cambia.
- [x] Sin test de dominio: es el ancho del cuadro, no hay regla nueva.
