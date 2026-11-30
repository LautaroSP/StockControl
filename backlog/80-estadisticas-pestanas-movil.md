# Estadísticas: las dos vistas en el celular

- **Roles:** dueño
- **Tipo:** UI — Estadísticas
- **Depende de:** 17 Estadísticas

## Qué

En el celular, Rendimiento general y Ventas del día no se leen como dos vistas de la misma pantalla. Quedan sueltos, al lado del local y de Actualizar, y uno parece un botón de otra cosa.

## Reglas

- Hasta 980 px, los dos van juntos, en una fila, del mismo tamaño, ocupando el ancho. El que está elegido se distingue del otro.
- El local, el período y Actualizar quedan en otra fila.
- El escritorio sigue con las pestañas como están.

## Criterios de aceptación

- [x] En el celular las dos vistas se ven juntas y del mismo tamaño.
- [x] Elegir una sigue cambiando el contenido.
- [x] En el escritorio no cambia.
- [x] Sin test de dominio: es el acomodo de los botones, no hay regla nueva.
