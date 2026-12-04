# Defensa del consumidor

- **Roles:** dueño (contrata el abono) · comprador de la tienda · local (vende en la tienda) · admin (resuelve arrepentimientos del abono)
- **Tipo:** legales + pantallas + dominio
- **Depende de:** 48 Legales, 86 Planes del abono, 37 Carrito y pedido, 38 Tienda: Mercado Pago y gestión
- **Bloquea:** abrir la tienda al público real

## Qué

La 48 dejó los textos, la aceptación, la baja y los dos botones de arrepentimiento. Revisado contra la Ley 24.240, la Resolución SCI 424/2020, la lealtad comercial (Ley 22.802, Decreto 274/2019) y la Ley 25.326, quedan huecos:

- El arrepentimiento anota un pedido y no cierra el trámite: sin mail, sin plazo, sin pago asociado y sin forma de marcarlo resuelto.
- Los términos del abono no coinciden con lo que hace hoy la pantalla de Abono.
- En la tienda, el comprador ve el cargo de gestión recién en el carrito y no ve el CUIT del vendedor.
- La gestión que paga el comprador es de StockControl, pero el texto dice que el reintegro lo hace el local.
- El comprador deja datos personales sin enterarse de quién los guarda.

Hay dos relaciones. Abono: StockControl ↔ dueño. Probablemente comercial, pero es un contrato de adhesión online y se trata con el estándar de consumo. Tienda: local ↔ comprador. Es de consumo siempre. En el tramo de la gestión a cargo del comprador, StockControl también es proveedor.

## Casos que cubre

### 1. Arrepentimiento del abono

- Formulario: aclara que no hace falta explicar el motivo. El mensaje es opcional.
- Plazo: 10 días corridos desde la contratación o desde el pago. La pantalla lo dice.
- Mail al pedir: código de trámite, fecha y que el pedido se recibió. Copia al admin.
- El admin ve el pago de Mercado Pago del abono que corresponde (si lo encuentra por el mail o el local) y si está dentro de los 10 días.
- Estados: pendiente → reintegrado o rechazado (fuera de plazo, sin pago). Rechazado pide motivo. Cada cambio manda mail.
- Reintegrar un pago de Mercado Pago del abono lo devuelve por el mismo medio. Si no se puede (pago viejo, otro canal), queda marcado a mano con la nota.
- Reintegrado deja el local sin renovar, como la baja.

### 2. Arrepentimiento de la tienda

- El enlace del pie dice «Botón de arrepentimiento», igual que en la web del servicio.
- El formulario pide el número de pedido. Si existe en esa tienda, el trámite queda atado a él.
- Mail al comprador con el código. Aviso al local por el mismo canal que un pedido nuevo (campanita y push).
- Tienda › Pedidos muestra el trámite en el pedido, con días que quedan de los 10.
- Estados: pendiente → resuelto o rechazado, los marca el dueño o el socio. Cada cambio manda mail al comprador.
- Gestión a cargo del comprador: si el pedido se reintegra por arrepentimiento, la gestión vuelve también. Con Mercado Pago, el reembolso total ya devuelve la comisión. Con transferencia o efectivo, la deuda de gestión del local se anula, como un pedido cancelado.
- El texto deja de decir que el reintegro de todo lo hace el local: lo del local, el local; la gestión, StockControl.

### 3. Información antes de comprar en la tienda

- Pie y carrito: nombre, dirección y CUIT del local. Sin CUIT cargado, la tienda no se publica. El CUIT es el de `ConfiguracionFiscal` (67), validado con `Cuit`; como esa pantalla está oculta, se carga desde Tienda › Configuración. Las tiendas publicadas sin CUIT se cierran al desplegar: hoy son todas de prueba.
- Si la gestión la paga el comprador, la ficha y el catálogo lo avisan antes del carrito («+ $ X de gestión por pedido»), no solo en el total.
- Antes de elegir transferencia: que la devolución, si hace falta, es a mano y la hace el local.
- Términos de la tienda: 10 días para arrepentirse, la cosa se devuelve en el estado en que se recibió, quién paga el envío de vuelta y qué pasa con lo perecedero o ya consumido (lo confirma el profesional).
- Términos de la tienda: el precio tachado de una oferta es responsabilidad del local; tiene que ser un precio que se cobró antes.

### 4. Términos del abono

- La baja y la cancelación del débito se hacen desde Abono, en la cuenta, no solo desde Mercado Pago.
- Planes de la 86: el precio de después del mensual y que el anual no se renueva, en el texto, no solo en la pantalla.
- Jurisdicción: si el dueño es consumidor, la del domicilio del consumidor.
- Enlace a Defensa del Consumidor de la Provincia de Buenos Aires en el pie público.
- La identificación del titular queda como está («identificación 23-40133767-9»).

### 5. Cambio de precio del abono

- Una suba que carga el admin no toca el período ya pagado: rige desde el próximo cobro de cada local.
- Al entrar por primera vez después de la suba, el dueño o el socio ve un popup: «A partir del próximo mes, el abono de {plan} es $ X». Botón «Confirmar lectura». Se guarda quién y cuándo. No bloquea la caja: el popup vuelve en cada ingreso hasta confirmar.
- El popup enlaza a la baja: si no quiere seguir, se da de baja sin cargo y el mes pagado sigue.
- Con débito automático, el importe de la suscripción se actualiza para el primer cobro con precio nuevo. Incluye los débitos que la 86 dejó en $ 14.999: la primera suba también les llega.
- El local que tiene el año pago no ve el popup, cambie el plan que cambie. Su año no se toca y no renueva solo: al terminar elige plan al precio del momento.
- Una baja de precio rige desde el próximo cobro, sin popup.
- El paso del precio de lanzamiento al de después (86) no es un cambio de precio: ya se informó al contratar.

### 6. Corte del servicio

- El admin registra el corte: inicio y fin.
- Descuento en el próximo abono de cada local que estaba al día al empezar el corte (la prueba no cuenta):
  - Más de 48 horas: 25 %.
  - Más de 72 horas: 50 %.
  - Más de 5 días: 75 %.
  - Más de 7 días: gratis.
- El porcentaje es sobre el importe de un mes del plan del local. En el anual, sobre su precio por mes.
- Pago a mano: la preferencia de Mercado Pago sale con el descuento. Gratis: el mes se acredita sin cobro.
- Débito automático: Mercado Pago cobra el importe entero y al acreditarse se reintegra el porcentaje.
- Un descuento por cobro. Si hay más de uno pendiente, el siguiente va al cobro que sigue.
- En Abono, el dueño ve el descuento pendiente y por qué corte.
- Los términos publican la misma escala en lugar de «no hay garantía de que esté disponible todo el tiempo».

### 7. Comprobante del abono

- Cada cobro de StockControl (mes, año, promo, gestión) deja un comprobante que el dueño ve y descarga desde Abono.
- Si el titular factura con ARCA, es la factura C del titular. La 67 sirve de base pero es otra cuenta fiscal: la de StockControl, no la del local.

### 8. Datos personales

- Carrito de la tienda: aviso corto antes de confirmar. Los datos son para el pedido; los guarda StockControl por el local; el pago pasa por Mercado Pago. Enlace a privacidad.
- Privacidad: plazos de respuesta (10 días corridos para el acceso, 5 días hábiles para corregir o borrar).
- Privacidad: cuánto se guarda un pedido o una venta después de la baja del local, y que el comprobante fiscal se guarda lo que pida la ley aunque se borre el dato personal.
- Términos generales: cláusula de encargo de tratamiento con el local (art. 25 de la Ley 25.326).

### 9. Versión

- Términos, términos de la tienda online y privacidad pasan a versión 2. El dueño vuelve a aceptar al entrar (ya lo hace la 48).

## Fuera

- Libro de quejas en papel.
- Garantía legal de los productos de la tienda: es del local.
- Inscripción de las bases en la AAIP y revisión del profesional: siguen en la 48, «Después, cuando haya clientes». Esta tarjeta deja los textos listos para esa revisión.

## Criterios de aceptación

- [x] Arrepentimiento del abono: mail con código al pedir, plazo de 10 días visible, motivo opcional.
- [x] Admin: pago asociado, dentro o fuera de plazo, y estados pendiente, reintegrado y rechazado con motivo. Cada cambio manda mail.
- [x] Reintegrar devuelve el pago de Mercado Pago del abono o queda marcado a mano con nota. El local queda sin renovar.
- [x] Tienda: «Botón de arrepentimiento» en el pie, número de pedido en el formulario, trámite atado al pedido.
- [x] Tienda: mail al comprador, aviso al local, trámite en Tienda › Pedidos con días restantes y estados resuelto o rechazado.
- [x] Reintegro por arrepentimiento devuelve la gestión a cargo del comprador (Mercado Pago) o anula la deuda de gestión (transferencia o efectivo).
- [x] La tienda muestra nombre, dirección y CUIT del local. Sin CUIT no se publica.
- [x] Con gestión a cargo del comprador, el aviso se ve en el catálogo y en la ficha, antes del carrito.
- [x] Aviso de devolución a mano antes de elegir transferencia.
- [x] Carrito: aviso de datos personales con enlace a privacidad.
- [x] Términos generales, de la tienda, de la tienda online y privacidad en versión 2 con todo lo de arriba.
- [x] Pie público con enlace a Defensa del Consumidor.
- [x] Una suba de precio no cambia el período pagado: rige desde el próximo cobro de cada local.
- [x] Popup «A partir del próximo mes…» al primer ingreso después de la suba, con «Confirmar lectura» guardado por usuario y enlace a la baja. El local con el año pago no lo ve.
- [x] Con débito activo, la suscripción cobra el precio nuevo desde ese cobro.
- [x] El admin registra cortes. Más de 48 h: 25 %; más de 72 h: 50 %; más de 5 días: 75 %; más de 7 días: gratis, en el próximo abono de cada local al día.
- [x] El descuento se aplica en el pago a mano, se reintegra en el débito y se ve en Abono.
- [x] Comprobante de cada cobro de StockControl visible en Abono.
- [x] Tests xUnit: plazo de 10 días (dentro y fuera); estados del trámite y motivo obligatorio al rechazar; trámite de tienda con pedido de otro local se rechaza; reintegro anula la gestión del pedido; tienda sin CUIT no se publica; suba diferida al próximo cobro; escala del corte en cada borde.
- [x] Requiere migración (estado, motivo, pedido y pago en `Arrepentimientos`; cambios de precio y lecturas; cortes y descuentos).
