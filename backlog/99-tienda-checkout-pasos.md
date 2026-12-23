# Tienda: checkout por pasos

- **Roles:** comprador
- **Tipo:** carrito público
- **Depende de:** 37 Carrito y pedido, 38 Mercado Pago, 39 Transferencia, 40 Envío por km

## Qué

El carrito hoy es un formulario largo (datos, entrega y pago juntos). Pasa a tres pasos con una línea de progreso arriba, en el celular **y en la web de escritorio**:

```
(1) Tus datos ─── (2) Entrega ─── (3) Pago
```

El resumen del pedido sigue a la derecha en escritorio y arriba, plegable, en el celular. El botón final dice «Pagar $ X» o «Confirmar pedido» como hoy, con «Pago seguro con Mercado Pago» debajo si corresponde.

## Reglas

- Paso 1: nombre, teléfono y mail. Paso 2: retiro o envío (dirección y mapa). Paso 3: medio de pago y confirmar.
- Si la tienda no hace envíos, el paso 2 muestra el retiro y sigue con un botón.
- «Siguiente» valida solo ese paso. Se puede volver a un paso hecho tocando la línea de progreso.
- Los datos del paso 1 se recuerdan en el navegador para el próximo pedido (sin cuenta).
- Las reglas de hoy no cambian: pedido mínimo, envío, gestión, tope de stock, honeypot.
- La caja de «Sumalo a tu pedido» (97) va en el paso 3, arriba del total.

## Criterios de aceptación

- [x] El carrito muestra tres pasos con progreso, en celular y escritorio.
- [x] Siguiente no avanza si falta un dato del paso.
- [x] Sin envíos, el paso 2 muestra el retiro.
- [x] El resumen sigue visible.
- [x] El pedido se crea igual que antes.
- [x] Sin test de dominio: es presentación, no hay regla nueva.

## Fuera de v1

- Cuenta del comprador.
- Pago con tarjeta fuera de Mercado Pago.
