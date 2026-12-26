# Caja: precio sin flechitas

- **Roles:** empleado, dueño
- **Tipo:** arreglo de caja
- **Depende de:** 07 Venta en caja, 13 Producto sector

## Qué

En el carrito, el precio de sector, genérico o por kilo se escribe a mano. El campo no muestra flechitas que suman de a 0,01.

## Reglas

- Sigue aceptando coma o punto decimal.
- Enter sigue pasando a la cantidad o al lector, como hoy.
- El producto común no cambia: su precio no se edita en el carrito.

## Criterios de aceptación

- [x] El campo de precio del carrito no tiene flechas de más/menos.
- [x] Se puede tipear el precio, con coma o punto.
- [x] El total de la línea usa el precio escrito.

## Fuera de v1

- Precio libre en un producto común.
