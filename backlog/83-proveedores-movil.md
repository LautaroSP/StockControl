# Proveedores: la tabla cabe en el celular

- **Roles:** dueño, socio
- **Tipo:** UI — Proveedores
- **Depende de:** 26 Proveedores y órdenes

## Qué

En el celular la tabla de proveedores se sale de la pantalla. Nombre, tipo, WhatsApp, productos, última orden y las acciones quedan cortados.

## Reglas

- Hasta 980 px, cada proveedor se lee entero. Nueva orden y el resto de acciones se ven. Si no entran al lado, van debajo del nombre.
- El escritorio sigue en tabla.

## Criterios de aceptación

- [x] En el celular se ve el proveedor y sus acciones sin salir de la pantalla.
- [x] El nombre sigue abriendo la ficha.
- [x] En el escritorio la tabla no cambia.
- [x] Sin test de dominio: es el ancho de la pantalla, no hay regla nueva.
