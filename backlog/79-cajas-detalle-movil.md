# Cajas: el detalle de la venta cabe en el celular

- **Roles:** empleado, dueño
- **Tipo:** UI — detalle de una caja cerrada
- **Depende de:** 25 Consulta de cajas cerradas

## Qué

Dentro de una caja cerrada, Ver detalles abre la venta y el cuadro se corta. La tabla de productos y Cerrar quedan afuera. La lista de ventas de esa caja también se sale.

## Reglas

- Hasta 980 px, el cuadro de la venta entra en la pantalla. Si es más alto, se scrollea adentro.
- La tabla de la venta no se sale del cuadro. Cerrar se ve entero.
- La lista de ventas de la caja (hora, total, método y Ver detalles) cabe en el ancho.
- El escritorio sigue con el cuadro de hasta 520 px.

## Criterios de aceptación

- [x] En el celular, Ver detalles muestra la venta y Cerrar enteros.
- [x] La lista de ventas de la caja no se sale de la pantalla.
- [x] En el escritorio el cuadro no cambia.
- [x] Sin test de dominio: es el ancho del cuadro, no hay regla nueva.
