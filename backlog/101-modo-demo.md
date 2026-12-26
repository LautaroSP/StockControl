# Modo demo: entrar a probar sin cuenta

- **Roles:** visitante (entra como dueño de un local de ejemplo)
- **Tipo:** login + datos de ejemplo + limpieza automática
- **Depende de:** 01 Roles, 10 Informes, 17 Estadísticas, 28 Landing, 29 Tienda, 41 Panel de pedidos

## Qué

En el login, un botón **«Probar la demo»** entra sin usuario ni contraseña a un local de ejemplo ya cargado. El visitante usa la caja, los productos, la tienda online, los pedidos y los informes como si fuera el dueño.

Cada ingreso crea **su propia copia** del local de ejemplo. Lo que hace uno no lo ve otro, y el próximo que entra encuentra siempre lo mismo. La copia se borra sola al vencer.

## Datos de ejemplo

- **Productos:** unos 30, con categorías, stock y costo. Incluye uno de sector, uno con talles, uno por kilo y alguno con stock bajo.
- **Ofertas:** un descuento y un «llevás N, pagás M».
- **Tienda online:** abierta, con alias propio de la copia, productos publicados, imágenes y destacados.
- **Pedidos:** uno en cada estado (Nuevo, Preparando, Listo, Entregado y Cancelado).
- **Informes y Estadísticas:** ventas de los últimos 30 días con distintos medios de pago, y cajas cerradas.

Las fechas se calculan desde el día del ingreso, así los informes nunca quedan viejos.

## Reglas

- La copia es un `Local` marcado como demo, con vencimiento. Usa el mismo filtro `IdLocal` y las mismas políticas RLS que cualquier local.
- Dentro de la copia todo funciona de verdad: vender o entregar un pedido baja el stock **de esa copia** y aparece en Informes. El local de ejemplo original no cambia.
- La sesión de la demo se guarda en `sessionStorage`: al cerrar la pestaña no se vuelve a entrar, y no pisa la sesión real de quien ya tiene cuenta.
- El servidor no se entera de que se cerró la pestaña. La copia vence a las 4 horas del ingreso y un proceso en segundo plano la borra con todos sus datos. «Salir» la vence en el momento.
- Franja fija: «Estás en la demo. Los datos se borran al salir.», con **Crear mi cuenta** y **Empezar de nuevo**.
- Nada sale hacia afuera: sin Mercado Pago, mails, push, factura ARCA, dominio propio, píxel ni subida de archivos. El servidor los rechaza, no alcanza con ocultar el botón.
- En la tienda de la demo se pide con pago a coordinar. No genera gestión ni deuda.
- La demo no contrata locales, no crea usuarios y no cambia claves. No ve ni paga el abono.
- Su tienda no aparece en `/tiendas`, el sitemap ni Google (`noindex`). El admin no la cuenta en locales ni en el total del mes.
- Tope: 5 ingresos por hora por IP y 1 copia viva por IP. Al llegar al tope, avisa que se intente más tarde. «Empezar de nuevo» vence la copia anterior.
- Las imágenes de ejemplo son archivos compartidos: borrar una copia no las borra.

## Criterios de aceptación

- [x] «Probar la demo» en el login entra directo a un local con los datos de ejemplo.
- [x] Hay productos, tienda pública con link, pedidos en todos los estados y ventas en Informes y Estadísticas.
- [x] Una venta en la caja y un pedido desde la tienda se ven en la copia propia, y no en la de otro visitante.
- [x] Un ingreso nuevo encuentra los datos iniciales, con fechas al día.
- [x] Al vencer o al salir, el token deja de servir, la tienda de esa copia no abre y sus datos se borran.
- [x] El proceso de limpieza nunca borra un local que no sea demo.
- [x] Mercado Pago, mails, push, ARCA, subidas, usuarios y abono responden rechazo en la API.
- [x] La demo no figura en `/tiendas`, el sitemap ni los totales del admin.
- [x] Entrar a la demo no cierra ni reemplaza la sesión de una cuenta real.
- [x] Test xUnit: armado de los datos con fechas relativas, vencimiento, operaciones bloqueadas, tope de copias y limpieza solo de locales demo. Requiere migración `ModoDemo`.

## Fuera de v1

- Pasar lo cargado en la demo a una cuenta real.
- Entrar como empleado o como admin.
- Recorrido guiado paso a paso.
- Elegir el rubro del local de ejemplo.
