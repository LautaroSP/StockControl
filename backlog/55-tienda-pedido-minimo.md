# Tienda: pedido mínimo

- **Roles:** dueño y socio (configuran) · comprador (lo ve en el carrito)
- **Tipo:** configuración de la tienda + checkout
- **Depende de:** 37 Tienda: carrito y pedido, 50 Tienda: panel

## Qué

En Tienda › Configuración el dueño fija un importe mínimo para tomar un pedido online. Si es 0, no hay mínimo. El carrito avisa cuánto falta y no deja confirmar hasta llegar.

## Reglas

- Importe entero en pesos, de 0 a 1.000.000. Arranca en 0 (sin mínimo).
- Se compara con el subtotal de productos que cotiza el servidor. El envío (40) y la gestión (38) no suman.
- Vale igual para retiro y para envío, y para cualquier medio de pago.
- Al abrir la tienda el comprador recibe el mínimo y lo guarda. El carrito avisa cuánto falta con ese dato, sin otra consulta.
- Al crear el pedido el servidor valida contra el mínimo vigente. El importe que manda el navegador no decide. Si el mínimo cambió, la respuesta trae el importe nuevo y avisa que cambió.
- Cambiar el mínimo no toca los pedidos ya creados.
- El catálogo muestra «Pedido mínimo $ X» en el carrito cuando es mayor a 0.
- Dueño y socio. El empleado no lo configura.

## Criterios de aceptación

- [x] Tienda › Configuración guarda el mínimo; 0 lo deja sin mínimo.
- [x] El catálogo y el carrito muestran el mínimo cuando es mayor a 0.
- [x] El carrito dice cuánto falta y no deja confirmar por debajo del mínimo.
- [x] Crear un pedido por debajo del mínimo se rechaza en el servidor.
- [x] Envío y gestión no cuentan para llegar al mínimo.
- [x] Test del dominio: mínimo 0, subtotal debajo, igual y arriba del mínimo, envío y gestión que no suman, importe fuera de rango.

## Fuera de v1

- Un mínimo distinto para envío y para retiro.
