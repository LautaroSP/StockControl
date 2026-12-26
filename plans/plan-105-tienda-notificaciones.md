# Plan 105 · Tienda: sección Notificaciones

Tarjeta: `backlog/105-tienda-notificaciones.md`. Depende de 41 Panel de pedidos y 50 Panel de tienda. Solo plan: no hay código en este cambio.

## Resumen

«Mis avisos» está en Pedidos: `<sc-preferencias-avisos />` en `panel-pedidos.component.ts`. Pasa a **Tienda › Notificaciones**, ruta `/mi-tienda/notificaciones`, carga bajo demanda. Pedidos queda en el listado y el detalle. La campanita no se mueve. Sin claves VAPID, el bloque ya avisa que el servidor no los tiene. No hay regla nueva de dominio.

## Decisiones

| Tema | Decisión |
|---|---|
| Ruta | `/mi-tienda/notificaciones`, `loadComponent`. |
| Menú | Label **Notificaciones**, debajo de Pedidos, misma condición `avisos.puedeVerPedidos()`. Ícono `campana`, que ya existe. |
| Guard | No usar `tiendaGuard`: exige dueño o socio y echaría al empleado habilitado. Guard nuevo `pedidosGuard`: dueño o socio entra; el empleado consulta `GET /avisos/contador` y entra solo si `puedeVerPedidos`. Si no, `/caja`. |
| Página | Componente chico con el título y `<sc-preferencias-avisos />`. No reescribir las preferencias. |
| Details | `open` en el `<details>`, para que la pantalla no quede cerrada. Textos y aviso de VAPID iguales. |
| Campanita | Igual: lista, contador, clic al pedido. |
| API | Sin cambio. `GET/PUT /avisos/preferencias` hoy no miran el permiso de pedidos; esconder el menú no alcanza para la ruta, por eso el guard. Poner el permiso en esos dos endpoints queda fuera de esta tarjeta. |

## Angular

- Nuevo `notificaciones-tienda.component.ts`: topbar, título Notificaciones, `sc-preferencias-avisos`.
- `app.routes.ts`: ruta `notificaciones` con `pedidosGuard`. Pedidos sigue sin `tiendaGuard`.
- `sesion.guard.ts`: `pedidosGuard`.
- `shell.component.ts`: link en el grupo Tienda.
- `panel-pedidos.component.ts`: sacar el import y el componente.
- `preferencias-avisos.component.ts`: `details` abierto.
- Manual público: §1 y §12.5 hablan de Tienda › Notificaciones, no de Mis avisos en Pedidos.

Sin CSS nuevo. Modo oscuro y celular salen de las clases que ya usa el panel.

## Prueba

- Dueño o socio: ve Notificaciones; Pedidos ya no muestra Mis avisos; guarda sonido, nuevos y cancelados; activa y saca «Recibir avisos acá».
- Empleado con la casilla: ve Pedidos y Notificaciones; entra por el menú y por la URL.
- Empleado sin la casilla: no ve el ítem; la URL va a `/caja`; no hay campanita.
- Sin VAPID: el texto del servidor; la campanita sigue.
- Tema oscuro y celular.

Correr la suite: `Ver_pedidos_de_la_tienda_depende_del_rol` y los de avisos del empleado no se tocan. Sin xUnit nuevo.

## Pasos

1. `pedidosGuard`.
2. Ruta y página.
3. Menú.
4. Sacar el bloque de Pedidos y abrir el details.
5. Manual.
6. `dotnet test`, `ng build` y navegador.
7. Cierre.

## Archivos

- `src/StockControl.Web/src/app/paginas/notificaciones-tienda.component.ts` (nuevo)
- `src/StockControl.Web/src/app/app.routes.ts`
- `src/StockControl.Web/src/app/guards/sesion.guard.ts`
- `src/StockControl.Web/src/app/shell/shell.component.ts`
- `src/StockControl.Web/src/app/paginas/panel-pedidos.component.ts`
- `src/StockControl.Web/src/app/paginas/preferencias-avisos.component.ts`
- `src/StockControl.Web/public/manual-de-usuario.md`

## Fuera de este plan

- Avisos que no sean de pedidos.
- Mover la campanita.
- Permiso de API en preferencias.
- Ícono nuevo.
- WinForms.
