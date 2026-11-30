# Medios de pago: la tabla cabe en el celular

- **Roles:** dueño
- **Tipo:** UI — Medios de pago
- **Depende de:** 16 Medios de pago

## Qué

En el celular la tabla de medios se sale de la pantalla. El combo de cobro, el descuento y Editar o Desactivar quedan afuera.

## Reglas

- Hasta 980 px, cada medio se lee entero. El combo de cobro, el porcentaje y los botones se pueden usar sin salir de la pantalla. Si no entran al lado de la descripción, van debajo.
- El escritorio sigue en una fila.

## Criterios de aceptación

- [x] En el celular se cambian el cobro y el descuento, y se ven Editar y Desactivar, sin salir de la pantalla.
- [x] En el escritorio la tabla no cambia.
- [x] Sin test de dominio: es el ancho de la pantalla, no hay regla nueva.
