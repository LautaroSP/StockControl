# Manual de usuario — TiendaCaja

Guía para usar TiendaCaja desde el navegador: caja, stock, informes, proveedores y tienda online. No hay que instalar nada.

---

## 1. Quién puede hacer qué

TiendaCaja tiene tres tipos de usuario por local:

| Rol | Qué puede hacer |
| --- | --- |
| **Dueño** | Todo: configura el local, paga el abono, crea usuarios y socios, contrata locales nuevos. |
| **Socio** | Casi todo lo del dueño. No contrata locales nuevos ni crea otros socios. |
| **Empleado** | Cobra en la caja, ve productos, cierra su caja. Lo demás depende de los permisos que le dé el dueño. |

Los permisos del empleado se activan en **Configuración › Local › Empleados** y valen para todos los empleados del local:

- **El empleado puede modificar precios de lista**: cambia solo el precio de venta (no el de sector ni el de un grupo).
- **El empleado puede fiar**: ve **Dejar a cuenta** en la caja y el menú **Cuentas**.
- **El empleado ve y entrega los pedidos de la tienda**: ve la campanita, **Tienda › Pedidos** y **Tienda › Notificaciones**.
- **El empleado ve las ventas de su caja**: en Informes ve también las ventas de otros usuarios de su puesto.
- **El empleado puede sumar stock a productos**.

Siempre son solo del dueño o socio, sin importar los permisos: cobrar al costo, anular ventas, marcar una cuenta como incobrable, ver el costo de los productos y manejar los medios de pago.

---

## 2. Primeros pasos

### 2.1 Crear la cuenta

1. En el inicio, tocá **Registrate**.
2. Completá **Tu nombre**, **Mail**, **Usuario**, **Contraseña** y **Nombre del local**.
3. La contraseña lleva al menos 8 caracteres, una mayúscula y un carácter especial (por ejemplo `. - ! # $ %`).
4. Elegí **Probar 7 días gratis** o **Pagar ahora**.
5. Aceptá los términos y tocá **Crear cuenta**.

Si te llega un mail de confirmación, abrí el enlace antes de entrar. El enlace dura 48 horas.

El local arranca con los medios de pago **Efectivo**, **Mercado Pago** y **Transferencia**.

### 2.2 Entrar

Entrá con **Usuario** y **Contraseña** del local. Después de 5 intentos fallidos el usuario queda frenado por 15 minutos.

**¿Olvidaste tu contraseña?** Sirve para el dueño y el socio: escribís tu mail o usuario y te llega un link que vence en 10 minutos. Al guardar la contraseña nueva se cierran todas las sesiones abiertas. Si sos empleado, pedile al dueño que te la cambie desde **Usuarios**.

### 2.3 Elegir local y caja

- **Mis locales** muestra tus locales con su estado: **Al día**, **Prueba**, **Por vencer**, **Vencido** o **Esperando pago**.
- Tocá un local para entrar. Si tiene una sola caja, entrás directo. Si tiene varias, elegís el puesto en **Elegir caja** (cada uno dice **Libre** o quién lo está usando).
- Desde el menú podés volver con **Cambiar caja** o **Cambiar local**.

### 2.4 Configuración inicial

La primera vez que el dueño entra a un local, TiendaCaja lo lleva a **Configuración del local**. Revisá los valores y tocá **Guardar configuración**: recién ahí se habilita la caja. Ver [Configuración del local](#11-configuración-del-local).

### 2.5 Menú y modo oscuro

El menú lateral tiene: **Caja**, **Productos**, **Cuentas**, **Grupos**, **Categorías**, **Ofertas**, **Combos**, y los grupos **Reportes**, **Tienda**, **Administración** y **Configuración**. Cada usuario ve solo lo que le corresponde.

Arriba del menú está el interruptor de sol y luna para el **modo oscuro**. La elección queda guardada en ese navegador; si nunca elegiste, sigue la del dispositivo.

---

## 3. La caja (vender)

### 3.1 Abrir la caja

Al entrar a una caja cerrada aparece **Abrir Caja N**. Cargá con cuánta plata arranca la caja por medio de pago (podés dejar $ 0) y tocá **Abrir caja**. Sin apertura no se puede cobrar.

### 3.2 Agregar productos al carrito

Hay varias formas:

- **Lector de código de barras**: escaneá o escribí el código en el campo **Código + Enter** y presioná Enter. El cursor vuelve solo a ese campo.
- **Clic en la lista**: buscá por nombre o código y hacé clic en la fila.
- **Producto sector** (fiambrería, panadería, etc.): te pide el precio al agregarlo. En el carrito la cantidad queda en 1 y no se edita.
- **Indumentaria**: te pide elegir el talle.
- **Genérico**: un ítem que no está en el stock. Te pide nombre y precio.
- **Modo balanza**: para productos con precio por kilo. Funciona con una balanza por puerto serie o escribiendo el peso a mano (hasta 100 kg). Tocá **Aceptar** para pasar las pesadas al carrito.

Si escaneás un código que no tenés cargado, aparece un aviso con dos opciones: **Agregar nuevo producto** (dueño o socio; necesita conexión) abre el alta con el código puesto y al guardar vuelve a la caja con el producto en el carrito; **Agregar como genérico** pide nombre y precio y no crea el producto. Mientras el aviso está abierto, el lector no hace nada.

Las filas en **naranja** son productos con stock bajo.

### 3.3 El carrito

- La cantidad se puede editar, salvo el sector: queda siempre en 1. Los genéricos, sector y por kilo también dejan editar el precio. El por kilo sí deja editar el peso.
- **Doble clic** en una línea la quita.
- Si hay oferta o combo, se ve en la línea y en el total ("Combo aplicado: ahorrás $ …").
- **Vista de cliente** abre una pestaña para mostrarle el carrito al cliente en otra pantalla.

Tenés **4 carritos** a la vez (F1 a F4) y podés sumar más con **+**. Sirven para atender a otro cliente sin perder la venta en curso. Los carritos se pierden si recargás la página; para dejar una venta guardada usá **Guardar en espera**.

### 3.4 Opciones de la venta

- **Descuento %**: se aplica sobre la ganancia (precio menos costo), no sobre el precio entero. Por ejemplo: precio $ 1.500, costo $ 1.000 y 50 % de descuento: queda en $ 1.250. No afecta sector, genérico ni por kilo.
- **Cobrar al costo** (dueño o socio): la venta sale al costo.
- **Imprimir ticket**: viene marcado o no según la configuración del local.
- **No aplicar ofertas**: aparece cuando el carrito tiene una oferta o combo que se puede sacar.

### 3.5 Cobrar

1. Elegí el medio de pago.
2. Si el cliente paga con más de un medio, tocá **Agregar otro medio** y repartí el importe. **Resto** pone en esa línea lo que falta. Los importes tienen que sumar exactamente el total.
3. Tocá **COBRAR**.

Si un medio tiene descuento o recargo, se aplica solo cuando ese medio paga toda la venta.

Si el local tiene **stock rígido**, no deja vender más de lo que hay en stock.

### 3.6 Cobrar con Mercado Pago

Con Mercado Pago conectado (ver [Mercado Pago del local](#113-mercado-pago-del-local)), un medio de pago puede cobrar por:

- **QR en pantalla**: el QR aparece en la caja y en la vista de cliente.
- **QR impreso**: el cliente escanea el QR fijo del puesto.
- **Point**: el monto va directo al lector.

La caja muestra **Esperando el pago** y se actualiza sola. Con **Cancelar cobro** volvés al carrito sin perderlo. El QR pide al menos $ 15. La plata entra en la cuenta de Mercado Pago del local.

### 3.7 Pedidos en espera

Para dejar una venta armada y cobrarla después:

1. Tocá **Guardar en espera** y escribí una nota (por ejemplo "María, pedido de las 11").
2. Para retomarla: **Pedidos en espera** › **Cargar**.

Los pedidos en espera son del puesto: todos los que usan esa caja los ven. Hasta 50 por puesto. Si un precio cambió desde que se guardó, la línea muestra el precio anterior.

### 3.8 Dejar a cuenta (fiado)

1. Armá el carrito y tocá **Dejar a cuenta**.
2. Buscá al cliente y tocá **Elegir**, o cargá uno nuevo (nombre y teléfono opcional) y tocá **Crear y dejar a cuenta**.

El stock se descuenta igual. La deuda se cobra después desde **Cuentas**.

### 3.9 Ticket

El ticket se imprime con la impresora del navegador, en formato POS 58 mm, POS 80 mm o A4 (se elige en Configuración). Lleva el nombre del local, la fecha, la caja, los productos, el total y los medios de pago. **El ticket no es factura.**

Si el ticket no sale, la venta igual queda guardada. Podés reimprimirlo desde **Informes**.

### 3.10 Sin conexión

Si se corta internet, la caja sigue cobrando **en efectivo o con medios manuales** (no Mercado Pago ni pedidos en espera). Las ventas quedan guardadas en el equipo y se mandan solas cuando vuelve la conexión. Arriba se ve un aviso con las ventas pendientes de mandar.

Para cerrar la caja, todas las ventas tienen que estar mandadas. Si alguna quedó **para revisar**, podés **Reintentar** o **Descartar** desde el aviso.

La primera vez que se usa un equipo hace falta conexión para bajar el catálogo.

### 3.11 Atajos de teclado

| Tecla | Qué hace |
| --- | --- |
| **F1 a F4** | Cambia entre los carritos 1 a 4. |
| **Enter** en el campo de código | Agrega el producto. |
| **+** en el campo de código | Salta al medio de pago. Otro **+** salta a COBRAR. |
| **Enter** en cantidad o precio | Vuelve al campo de código. |
| **Esc** | Cierra la ventana abierta (talle, confirmación). |

Después de 10 segundos sin actividad, el cursor vuelve solo al campo de código.

---

## 4. Cerrar la caja e informes

### 4.1 Cerrar la caja

1. Andá a **Reportes › Informes**.
2. Tocá **Cerrar caja de hoy** (o elegí una fecha y **Cerrar caja anterior**).
3. Indicá cuánta plata queda en la caja por medio de pago (podés dejar $ 0) y tocá **Confirmar cierre**.

El cierre toma todas las ventas abiertas de ese día en ese puesto, de todos los usuarios. El empleado cierra solo su puesto; el dueño puede cerrar también los otros.

Al terminar ves el resumen por **medio de pago** o por **usuario** (se elige con **Desglose**).

### 4.2 Ventas del día

En **Informes › Ventas** ves los tickets del día con hora, puesto, total y medio de pago. Al tocar una venta podés:

- **Reimprimir** el ticket.
- **Copiar al carrito**: carga esos productos en la caja.
- **Anular** (dueño o socio): devuelve el stock. No se puede anular una venta de una caja ya cerrada.

**Para revisar** muestra las ventas marcadas por el sistema (por ejemplo, ventas sin conexión con stock insuficiente). El dueño las da por vistas con **Marcar como revisada**.

### 4.3 Cajas cerradas

**Reportes › Cajas** es el historial de cierres. Filtrá por fechas, por quién cerró y por medio de pago. Al tocar un cierre ves el detalle por medio de pago, el inicio de caja, lo que quedó al cerrar y las ventas de ese cierre.

Si la misma persona cerró el mismo puesto varias veces en el día, podés juntarlos con **Unificar**.

### 4.4 Estadísticas (dueño y socio)

**Reportes › Estadísticas** tiene dos pestañas:

- **Ventas del día**: ganancia estimada, unidades vendidas y la lista de productos vendidos hoy con el stock que queda.
- **Rendimiento general**: por mes o por rango de fechas. Total vendido, tickets, ticket promedio, margen estimado, mostrador contra tienda online, productos más vendidos, medios de pago, ventas por grupo, productos vendidos a pérdida y lo que te deben en cuentas.

Si tenés más de un local, podés ver uno o **Todos mis locales**.

---

## 5. Cuentas (fiado)

En **Cuentas** ves las deudas de los clientes. Filtrá por **Abiertas**, **Pagadas**, **Incobrables** o **Todas**.

Al abrir una cuenta ves qué se llevó, cuánto debe y los pagos que hizo.

- **Cobrar**: escribí el importe (puede ser un pago parcial), elegí el medio y tocá **Cobrar**. El pago entra como venta en tu caja actual.
- **Incobrable** (dueño o socio): da la deuda por perdida.

---

## 6. Productos

### 6.1 La lista

En **Productos** buscás por nombre o código y filtrás por tipo (**Común** o **Sector**), grupo, categoría, **Stock bajo** y si está publicado en la tienda.

El empleado ve la lista y, si tiene permiso, puede **Sumar stock** o cambiar el precio.

### 6.2 Crear o editar un producto

Tocá **Nuevo producto**, o hacé doble clic en uno para editarlo.

| Campo | Para qué |
| --- | --- |
| **Código** | Código de barras o propio. No se cambia después. |
| **Nombre** | Lo que sale en la caja y en el ticket. |
| **Stock** | Unidades disponibles. Un producto sector no tiene stock: el campo no aparece. |
| **Costo** | Al cargarlo, el precio se calcula solo: costo × factor de ganancia × IVA. |
| **Precio** | Lo podés cambiar a mano. Si queda distinto del calculado, el producto mantiene su propio margen aunque después cambies el factor. |
| **Producto sector** | El precio se pone en la caja al vender (fiambrería, pan). La cantidad en el carrito queda en 1. |
| **Precio por kilo** | Para el modo balanza. En 0 no aparece en la balanza. |
| **Indumentaria (talles)** | Stock por talle, con código de barras opcional por talle. |
| **Precio en dólares** | Solo si el local trabaja con dólar. |
| **Grupo** | El producto toma el costo y precio del grupo. |
| **Categoría** | Ordena el producto en la tienda online y en los listados. |
| **Descripción para la tienda** | Texto opcional para la ficha de la tienda. |

Al borrar un producto, sus ventas quedan en los informes. No se puede borrar si está en un combo, en un pedido en espera o en un pedido de la tienda sin entregar.

### 6.3 Sumar stock

Elegí el producto, tocá **Sumar stock**, poné la cantidad (y el talle si es indumentaria) y tocá **Sumar**. Un producto sector no tiene stock: no se puede sumar.

### 6.4 Aumentar precios

**Aumentar** sube precio y costo de muchos productos a la vez:

1. Elegí el alcance: **Productos marcados**, **Toda una categoría** o **Todo un proveedor**.
2. Indicá el aumento de precio y de costo por separado, en porcentaje o en pesos.
3. Si querés, redondeá el precio hacia arriba a $ 10, $ 50 o $ 100.
4. Tocá **Ver vista previa** para revisar y después **Aplicar**.

Si un producto está en un grupo, sube todo el grupo. **Deshacer último aumento** vuelve atrás el último aumento, salvo los productos que alguien tocó después.

Con alcance **Todo un proveedor** también podés **Subir lista en Excel** con código de barras y costo: actualiza costo y precio de los productos que encuentra (no crea productos nuevos). Descargá primero la **Plantilla de lista**.

### 6.5 Otras acciones

- **Asignar categoría**: marcá productos y asignales una categoría de una vez.
- **Imprimir stock**: listado por categoría con una columna vacía para el conteo físico.
- **Dólar $**: si trabajás con dólar, guardá la cotización y se recalculan los productos en dólares.

### 6.6 Grupos de precio (dueño y socio)

Un grupo junta productos que comparten costo y precio (por ejemplo, todos los sabores de una gaseosa). Al cambiar el grupo, se actualizan todos.

1. **Grupos** › **Nuevo grupo**: nombre, costo, precio y categoría.
2. Marcá los productos que entran y tocá **Guardar**.

Los productos sector no entran en un grupo. Al borrar un grupo, los productos quedan sin grupo.

### 6.7 Categorías (dueño y socio)

Las categorías ordenan la tienda online y los listados. Hay un nivel de subcategoría.

Para empezar rápido, tocá **Plantillas** y elegí el rubro: se cargan categorías y subcategorías que después podés cambiar.

### 6.8 Carteles de precio (dueño y socio)

Desde **Productos › Carteles**: marcá los productos, elegí **Grande (6 por hoja)** o **Chico (30 por hoja)** y tocá **Generar**. Se abre la impresión. Hasta 300 carteles por vez. El fondo de los carteles se puede personalizar en Configuración.

---

## 7. Ofertas y combos (dueño y socio)

### 7.1 Ofertas

En **Ofertas › Nueva oferta** elegís un producto y el tipo:

- **Descuento %** (de 1 a 99).
- **Llevás N, pagás M** (por ejemplo 3x2).
- **Este producto a $** (precio de oferta).
- **Desde N unidades, cada una a $**.
- **Exactamente N unidades, cada una a $**.

Ponés las fechas **Desde** y **Hasta**, o **Sin fecha de fin**. También elegís si el descuento de la caja o el cobro al costo la anulan, y si se aplica **También en la tienda**.

Un producto tiene una sola oferta por período. Sector y genéricos no tienen oferta.

### 7.2 Combos

Un combo es un precio total para varios productos juntos (por ejemplo "2 Coca + Fernet").

En **Combos › Nuevo combo** ponés nombre, precio total, fechas y al menos dos productos con su cantidad. En la caja se aplica solo, y solo si le conviene al cliente. No se aplica si hay descuento, cobro al costo o **No aplicar ofertas**.

---

## 8. Proveedores (dueño y socio)

### 8.1 Cargar proveedores

**Administración › Proveedores › Nuevo proveedor**: nombre, tipo de productos y WhatsApp (con código de área, sin 0 ni 15).

### 8.2 Hacer una orden de compra

1. Entrá al proveedor.
2. Agregá productos a **Nueva orden** desde su lista o buscando uno nuevo. Podés indicar presentación (Pack, Caja, Bulto) y unidades por pack.
3. Elegí cómo mandarla: **WhatsApp**, **Excel** o **PDF**.
4. Tocá **Generar orden**.

**Repetir** copia la última orden.

### 8.3 Recibir la mercadería

En **Órdenes**, tocá **Marcar recibida**, ajustá lo que realmente llegó y **Confirmar recepción**. El stock se suma solo (si es por pack, multiplica por las unidades del pack). La indumentaria se carga por talle desde Productos.

### 8.4 Cargar productos desde Excel

En el proveedor, **Cargar productos (Excel)**:

1. **Descargar plantilla** (columnas Código, Nombre de producto, Costo, Cantidad).
2. Completala y tocá **Subir Excel** (hasta 2000 filas).
3. Revisá la vista previa y tocá **Confirmar**.

Los productos nuevos se crean con precio = costo × factor × IVA. Si el código ya existe, se actualiza y la cantidad se suma al stock.

---

## 9. Usuarios

En **Administración › Usuarios › Nuevo usuario** cargás nombre, usuario, clave inicial, rol y en qué locales puede entrar.

- Solo el dueño crea **socios**.
- **Desactivar** le quita el acceso sin borrarlo.
- **Reiniciar clave** le pone una clave nueva.
- **Cerrar sesiones** (dueño) lo saca de todos los equipos.

Los empleados no tienen costo extra.

---

## 10. Medios de pago (dueño y socio)

En **Configuración › Medios de pago** creás medios nuevos (por ejemplo "Tarjeta") y elegís para cada uno:

- **Cobro**: **Manual**, **QR impreso**, **QR en pantalla** o **Point**.
- **Descuento %** o **Recargo %** (no los dos a la vez). Se aplican solo cuando ese medio paga toda la venta.

Los cambios se guardan solos. Un medio que no usás se puede **Desactivar**.

---

## 11. Configuración del local

**Configuración › Local** (dueño y socio). Al terminar, tocá **Guardar configuración**.

### 11.1 Precios y stock

- **Nombre del local**: sale en el ticket.
- **Factor de ganancia** e **IVA**: el precio de lista es costo × factor × IVA. Por ejemplo, factor 1.4 e IVA 1.21.
- **Factor sector** y **Factor genérico**: sirven para estimar la ganancia de lo que se cobra a precio libre.
- **Precios en dólares**: activa la cotización del dólar y el precio en dólares por producto.
- **No permitir vender sin stock suficiente** (stock rígido).
- **Umbral de stock bajo**: desde cuántas unidades se marca en naranja (por defecto 5).

Si cambiás el factor o el IVA, te pregunta si querés actualizar los precios. Solo cambian los productos comunes sin grupo y sin margen propio.

### 11.2 Empleados, tickets y cajas

- **Empleados**: los permisos explicados en [Quién puede hacer qué](#1-quién-puede-hacer-qué).
- **Tickets**: formato **POS 58 mm**, **POS 80 mm** o **A4**, e **Imprimir ticket al cobrar por defecto**.
- **Cantidad de cajas/puestos**: de 1 a 50.

### 11.3 Mercado Pago del local

Es la cuenta donde entra la plata del mostrador y de la tienda (no es el pago del abono).

1. Tocá **Conectar Mercado Pago** e iniciá sesión con la cuenta del local.
2. Para QR impreso: en cada puesto tocá **Preparar QR** y después imprimilo.
3. Para Point: tocá **Conectar Point**, elegí el **Lector Point** de cada puesto y **Guardar lector**. Reiniciá el Point para que tome el modo PDV.
4. En **Medios de pago**, poné el tipo de cobro del medio Mercado Pago.

El empleado no puede cambiar la cuenta.

### 11.4 Carteles

Podés subir un fondo propio para los carteles **Grande** y **Chico** (PNG o JPG, hasta 1 MB), o usar la plantilla genérica.

---

## 12. Tienda online

La tienda es un catálogo público de tu local: el cliente arma el pedido desde el celular y vos lo preparás y entregás. La configuran el dueño y el socio.

### 12.1 Abrir la tienda

1. **Tienda › Configuración**: poné el **URL** (nombre de la tienda, por ejemplo `almacen-don-pepe`), cargá el **CUIT o CUIL** del local y pasá el **Estado** a **Activa**.
2. Aceptá los términos de la tienda online.
3. En **Productos**, marcá la casilla **Tienda** de los productos que querés publicar (o **Publicar la lista en la tienda**).
4. Compartí el link o imprimí el **QR de la tienda**.

Sin CUIT o CUIL la tienda no se publica. Los productos sector y genéricos no se publican porque no tienen precio fijo.

### 12.2 Configuración de la tienda

- **Estado**: **Activa**, **Pausada** (avisa que no está disponible) o **Apagada** (el link no abre).
- **Filtro de categorías**: chips o menú lateral.
- **Datos de contacto**: horario, WhatsApp, mail, Instagram.
- **Pedido mínimo** y **Tiempo de preparación**.
- **Políticas de devolución**: texto propio del local.
- **Envío y retiro**: si hacés envíos, precio por km, envío mínimo, envío gratis desde cierto monto y radio máximo.
- **Ubicación**: buscá la dirección o marcala en el mapa.
- **Logo**, **Banner** y **Barra de aviso** (un mensaje arriba de la tienda).
- **Colores**: fondo, ficha y botones.
- **Publicidad**: ID de Meta Pixel y de Google Analytics (opcional).
- **Pago con Mercado Pago**: se habilita solo si el local tiene Mercado Pago conectado.
- **Pago por transferencia**: CBU o CVU, alias, titular y plazo para confirmar. Si no confirmás a tiempo, el pedido se cancela solo.

Tocá **Guardar tienda** al terminar.

### 12.3 Gestión por pedido

TiendaCaja cobra un cargo de gestión por cada pedido concretado (el importe se ve en Configuración de la tienda). Elegís si lo paga **el comprador** (se suma al total) o **el local**. Un pedido cancelado no paga gestión.

Con Mercado Pago la gestión se descuenta sola. Con transferencia o efectivo queda como deuda y se paga en **Abono**. Si no se paga a tiempo, se cierra la tienda online; la caja del mostrador sigue funcionando.

### 12.4 Destacados, imágenes y claves

- **Destacado**: en Productos, hasta 10 productos publicados salen en el carrusel y como sugerencia en el carrito.
- **Imágenes de productos**: hasta 2 por producto publicado. TiendaCaja puede sugerir una foto por código de barras; nada se publica sin que lo aceptes.
- **Claves de productos**: hasta 3 frases cortas por producto que se ven en la ficha (por ejemplo "Tapa hermética: no gotea").

### 12.5 Atender los pedidos

Los pedidos llegan a **Tienda › Pedidos** y la **campanita** avisa. Estados:

| Estado | Qué significa |
| --- | --- |
| **Nuevo** | Recién llegó. |
| **Preparando** | Lo estás armando. |
| **Listo para retirar / enviar** | Está listo. Podés avisarle al cliente por WhatsApp. |
| **Entregado** | La venta entra en la caja. |
| **Cancelado** | Se libera el stock reservado. |

- Si pagó por transferencia, primero **Confirmar transferencia** (dueño o socio) cuando veas la plata.
- Si no pagó online, al entregar elegís el medio y tocás **Entregar y cobrar**.
- Si se paga con Mercado Pago y cancelás, el pago se devuelve desde la cuenta del local.
- Los pedidos abiertos reservan stock.

En **Tienda › Notificaciones** podés activar el sonido, los avisos de pedidos nuevos o cancelados, y las notificaciones aunque la pestaña esté cerrada.

### 12.6 Lo que ve el cliente

El cliente entra al link, busca productos, arma el carrito y completa tres pasos: **Tus datos**, **Entrega** (retiro o envío) y **Pago** (Mercado Pago, transferencia o al retirar). Recibe un link para seguir su pedido.

En el pie de la tienda están los términos, las políticas de devolución y el **botón de arrepentimiento** (10 días corridos desde la compra o la entrega).

---

## 13. Abono

**Configuración › Abono** (dueño y socio).

### 13.1 Planes y pago

- Hay un plan **mensual** y uno **anual** por local. Los precios vigentes se ven en esta pantalla y en el inicio.
- La prueba gratis es de **7 días** y solo para el primer local.
- **Pagar este mes**: elegís el plan y pagás con Mercado Pago (QR o desde la compu).
- **Débito automático**: autorizás una vez con tarjeta y Mercado Pago cobra cada mes.
- El plan anual se paga de una vez y **no se renueva solo**.

Los empleados no tienen costo. Cada local se paga aparte.

### 13.2 Vencimiento

- Si el abono vence, ese local **no puede cobrar**. Podés seguir cerrando caja y viendo informes y productos.
- La tienda online muestra "Tienda temporalmente cerrada".
- Con débito automático hay **3 días de gracia** si el cobro falla.

### 13.3 Descuentos por cortes del servicio

Si el servicio se corta, el próximo abono de los locales al día tiene descuento: más de 48 horas, 25 %; más de 72 horas, 50 %; más de 5 días, 75 %; más de 7 días, el mes es gratis.

### 13.4 Constancias y baja

- **Pagos** lista los pagos con su **Constancia** para imprimir.
- **Dar de baja**: el mes pagado sigue hasta el vencimiento y después no se renueva. También cancela el débito.
- Si sube el precio, te avisa antes y rige desde el próximo cobro.

---

## 14. Varios locales

Desde **Mis locales**, el dueño toca **Contratar otro local**, elige el plan, pone el nombre de la sucursal y paga con Mercado Pago. El local nuevo no tiene prueba gratis: se habilita cuando se acredita el pago.

Cada usuario puede tener acceso a uno o varios locales (se elige en **Usuarios**). Para pasar de uno a otro, usá **Cambiar local**.

---

## 15. Preguntas frecuentes

**¿Hay que instalar algo?** No. Se usa desde el navegador, en la compu, tablet o celular.

**¿Puedo usar un lector de código de barras?** Sí. Funciona como teclado: escanea en el campo de código y agrega el producto.

**¿Qué pasa si se corta internet?** La caja sigue cobrando en efectivo y medios manuales, y manda las ventas cuando vuelve la conexión.

**¿El ticket es factura?** No. La factura la emite el local si corresponde.

**¿Dónde entra la plata de Mercado Pago?** En la cuenta de Mercado Pago del local, no en la de TiendaCaja.

**¿Cómo cambio el precio de muchos productos?** Con **Aumentar** en Productos, o subiendo la lista de costos del proveedor en Excel.

**¿Un empleado puede ver la ganancia?** No. El costo y la ganancia solo los ven el dueño y el socio.

**¿Tenés otra duda?** Escribinos desde **Contacto**.
