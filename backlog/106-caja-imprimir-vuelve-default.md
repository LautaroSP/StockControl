# Caja: imprimir ticket vuelve al default

- **Roles:** empleado, dueño
- **Tipo:** arreglo de caja
- **Depende de:** 18 Ticket, 08 Varios carritos

## Qué

«Imprimir ticket al cobrar por defecto» es del local. Si está destildado, en caja se puede tildar **Imprimir ticket** para esa venta. Al cobrar, cancelar o vaciar el carrito, el tilde vuelve al valor de Configuración.

Hoy, si lo tildás en una venta, el próximo pedido sigue tildado.

## Reglas

- Cada carrito (F1–F4 y extras) vuelve al default al vaciarse.
- Un carrito que no se tocó no cambia el de al lado.
- Cargar un pedido en espera no pisa el default para siempre: al terminar, vuelve.

## Criterios de aceptación

- [x] Config con imprimir por defecto apagado: tildar en caja, cobrar, el carrito siguiente nace destildado.
- [x] Cancelar o vaciar también vuelve al default.
- [x] Con el default tildado, el carrito nuevo nace tildado.
- [x] Cada pestaña de carrito vuelve al default por su cuenta.

## Fuera de v1

- Recordar el último tilde del cajero entre ventas.
