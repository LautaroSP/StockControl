# Caja: no saltar al lector en el celular

- **Roles:** empleado, dueño
- **Tipo:** UI — caja en el celular
- **Depende de:** 07 Venta en caja, 32 Teclado de la caja

## Qué

En el celular, cuando el foco vuelve al lector del scanner, la página se va para arriba sola. Eso se apaga en la vista angosta. Para subir, un botón flotante.

## Reglas

- Hasta 980 px (el mismo corte en que el menú pasa a la barra de arriba): enfocar el lector no mueve el scroll. Ni al cobrar, ni al volver del carrito, ni por el tiempo de ocio.
- En esa vista, si la caja está scrolleada, un botón flotante «Volver arriba» lleva al inicio. Si ya está arriba, no se muestra.
- En el escritorio el lector sigue tomando el foco como ahora: el scanner lo necesita.

## Criterios de aceptación

- [x] En el celular, enfocar el scanner no tira la página para arriba.
- [x] El botón flotante aparece al bajar y vuelve al inicio.
- [x] En el escritorio, el foco del lector no cambia.
- [x] Sin test de dominio: es el scroll de la pantalla, no hay regla nueva.
