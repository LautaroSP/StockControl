# Cajas: el listado cabe en el celular

- **Roles:** empleado, dueño
- **Tipo:** UI — Cajas cerradas
- **Depende de:** 25 Consulta de cajas cerradas

## Qué

En el celular el listado de cajas cerradas se sale de la pantalla. Puesto, fecha, quién cerró, tickets y total no entran juntos.

## Reglas

- Hasta 980 px, cada cierre se lee entero, sin salirse a la derecha. Los filtros (fechas, quién cerró, medio) siguen usables.
- El escritorio sigue en tabla.

## Criterios de aceptación

- [x] En el celular se ve el puesto, la fecha, quién cerró, los tickets y el total de cada cierre.
- [x] Tocar un cierre sigue abriendo el detalle.
- [x] En el escritorio la tabla no cambia.
- [x] Sin test de dominio: es el ancho de la pantalla, no hay regla nueva.
