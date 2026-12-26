# Tienda: sección Notificaciones

- **Roles:** dueño, socio, empleado con acceso a pedidos
- **Tipo:** navegación
- **Depende de:** 41 Panel de pedidos y avisos, 50 Panel de tienda

## Qué

«Mis avisos» sale de Pedidos. En el grupo **Tienda** hay una entrada **Notificaciones**, con la misma pantalla de sonido, avisos al dispositivo y «Recibir avisos acá».

Pedidos queda para el listado y el detalle.

## Reglas

- Ruta `/mi-tienda/notificaciones`, carga bajo demanda.
- Quien puede ver pedidos ve Notificaciones. El empleado sin ese permiso no entra.
- La campanita de la barra sigue igual.
- Sin claves Web Push, la pantalla avisa que el servidor todavía no las tiene; la campanita sigue.

## Criterios de aceptación

- [x] El grupo Tienda muestra Notificaciones.
- [x] Pedidos ya no muestra el bloque «Mis avisos».
- [x] En Notificaciones se guarda sonido, pedidos nuevos y cancelados, y se activa o saca el aviso de este dispositivo.
- [x] Un empleado sin acceso a pedidos no ve la entrada ni entra por la ruta.
- [x] Modo oscuro y celular.

## Fuera de v1

- Avisos que no sean de pedidos de la tienda.
