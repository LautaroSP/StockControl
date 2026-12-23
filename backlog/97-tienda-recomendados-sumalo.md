# Tienda: recomendados y «Sumalo a tu pedido»

- **Roles:** dueño y socio (marcan destacados) · comprador (los ve)
- **Tipo:** catálogo público + carrito
- **Depende de:** 37 Carrito y pedido, 72 Banner y destacados

## Qué

Usa los mismos productos **Destacados** de la 72 (hasta 10 publicados), sin columna nueva en Productos ni migración. Además del carrusel del catálogo, los destacados aparecen en dos lugares:

- **Carrito:** caja «¡Sumalo a tu pedido!» arriba del total, con foto, nombre, precio y un botón para agregarlo en un toque.
- **Ficha del producto:** fila «También te puede interesar» debajo del producto.

## Reglas

- Sale de los productos marcados como **Destacado** (publicados, tope 10).
- En el carrito se muestran hasta 3 que no estén ya en el carrito y tengan stock. Si no queda ninguno, no hay caja.
- En la ficha, hasta 4, sin repetir el producto que se está viendo.
- El precio es el de la tienda, con la oferta «también en la tienda» si corre.
- Agregar desde el carrito suma 1 y vuelve a cotizar. Indumentaria abre la ficha para elegir talle.

## Criterios de aceptación

- [x] El carrito muestra «Sumalo a tu pedido» con hasta 3 destacados que no estén en el carrito y tengan stock.
- [x] Agregar suma 1 y actualiza el total.
- [x] La ficha muestra «También te puede interesar» con hasta 4 destacados, sin el producto actual.
- [x] Sin destacados disponibles no hay caja ni fila.
- [x] Test xUnit: filtro de los que ya están en el carrito, sin stock, tope 3 en carrito y tope 4 en ficha sin el actual. Sin migración.

## Fuera de v1

- Lista separada de recomendados distinta de Destacados.
- Recomendados por producto (este va con aquel).
- Precio especial solo en el carrito.
- Recomendaciones automáticas por ventas.
