# Usuarios: la tabla cabe en el celular

- **Roles:** dueño
- **Tipo:** UI — Usuarios
- **Depende de:** 05 Empleados

## Qué

En el celular la tabla de usuarios se sale de la pantalla. Editar, Desactivar, Reiniciar clave y Cerrar sesiones quedan afuera.

## Reglas

- Hasta 980 px, cada usuario se lee entero: nombre, usuario, rol, locales, estado y las acciones. Si los botones no entran al lado, van debajo.
- El escritorio sigue en una fila.

## Criterios de aceptación

- [x] En el celular se ven las acciones del usuario sin salir de la pantalla.
- [x] En el escritorio la tabla no cambia.
- [x] Sin test de dominio: es el ancho de la pantalla, no hay regla nueva.
