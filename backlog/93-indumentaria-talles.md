# Indumentaria: talles y stock por talle

- **Roles:** dueño (carga talles y stock) · empleado y dueño (venden en la caja) · comprador (elige talle en la tienda)
- **Tipo:** producto, mostrador y tienda
- **Depende de:** 11 Productos, 12 Stock, 07 Venta en caja, 37 Tienda: carrito y pedido, 41 Tienda: panel de pedidos, 68 Caja sin conexión

## Qué

En la ficha del producto, el tilde **Indumentaria** pide un **tipo de talle** y una grilla de talles con su stock. El producto sigue siendo uno solo: mismo nombre, precio, categoría, ofertas e imágenes. Cada talle tiene su cantidad y, si el local quiere, su propio código de barras.

En la caja se vende un talle. En la tienda el comprador elige el talle antes de agregar al carrito.

## Modelo

- `Producto.EsIndumentaria` (bool) y `Producto.TipoTalle` (`ropa`, `calzado_arg`, `calzado_eur`, `calzado_us`, `pantalon`, `libre`).
- Tabla `TallesProducto`: `Id`, `IdLocal`, `IdProducto`, `Talle` (texto, hasta 15), `Orden`, `Cantidad`, `Codigo` (opcional). RLS por `IdLocal` como el resto.
- `Producto.Cantidad` es la suma de los talles. Solo se mueve a través de los talles.
- La línea de venta, la línea del pedido de la tienda y el ítem del carrito guardan `IdTalleProducto` y `Talle`.

## Tipos de talle

El tipo precarga la grilla. El dueño saca los que no trabaja y agrega los que falten; se guarda el texto.

| Tipo | Precarga | Etiqueta en tienda / caja |
|---|---|---|
| Ropa | XS, S, M, L, XL, XXL | Talle |
| Calzado ARG | 34 a 45 | Talle (ARG) |
| Calzado EUR | 35 a 46 | Talle (EUR) |
| Calzado US | 5 a 13 (incluye medios: 5.5, 6.5…) | Talle (US) |
| Pantalón | 36 a 50 (de 2 en 2) | Talle |
| Libre | Vacía (ej. «Único», «2-4 años») | Talle |

## Reglas

- Indumentaria no se combina con sector, genérico ni precio por kilo.
- Al menos un talle. El talle no se repite dentro del producto (sin distinguir mayúsculas).
- El código de un talle es único en el local, igual que el de un producto, y no puede ser el código de otro producto.
- Precio único del producto. Ofertas y combos van por producto: cuentan las unidades de todos los talles.
- Sacar un talle con stock pide confirmación. Un talle con ventas no se borra de las ventas: la línea guarda el texto.
- Destildar indumentaria con talles pide confirmación. El stock pasa a ser la suma.
- Ajuste de stock (12) en un producto de indumentaria elige el talle.
- Recibir una orden (27) o el catálogo Excel del proveedor (26) no suma stock a un producto de indumentaria: avisa que se cargue por talle con el ajuste.

### Caja

- El código de un talle agrega ese talle directo.
- El código del producto, o elegirlo en el buscador, abre el selector de talles con el stock de cada uno. Esc cancela.
- La línea muestra «Nombre · Talle». El ticket y los informes usan ese nombre.
- Cobrar descuenta el stock del talle. Con stock rígido se controla por talle, restando lo reservado de ese talle.
- Anular la venta devuelve el stock a ese talle.
- Sin conexión (68): el catálogo local guarda los talles y la venta sube con el talle.

### Tienda

- La ficha y el listado muestran chips de talle (con la escala si es calzado: «Talle (ARG)», «Talle (EUR)» o «Talle (US)»). Sin stock (o todo reservado), el chip sale tachado y apagado.
- No se agrega al carrito sin elegir talle. En el catálogo, Agregar lleva a la ficha.
- En el carrito, cada talle es una línea.
- La reserva del pedido es por talle. Entregar crea la venta con el talle y lo descuenta.
- «Sin stock» del producto solo si todos los talles están sin stock.

## Criterios de aceptación

- [x] Tilde Indumentaria en la ficha del producto con tipo de talle y grilla precargada, editable.
- [x] El stock del producto es la suma de los talles; el listado de Productos lo muestra así.
- [x] Código de barras opcional por talle, único en el local.
- [x] Caja: el código del talle agrega directo; el del producto abre el selector.
- [x] Cobrar descuenta el talle; stock rígido controla por talle; anular lo devuelve.
- [x] Ticket e informes muestran el talle.
- [x] Caja sin conexión vende con talle y sincroniza.
- [x] Tienda: chips de talle, sin stock apagados, carrito por talle, reserva y entrega por talle.
- [x] Ajuste de stock por talle.
- [x] Test del dominio: cobrar descuenta el talle; stock rígido por talle con reserva; anular devuelve al talle; suma de talles; talle repetido rechazado; código de talle repetido rechazado; indumentaria con sector rechazado; reserva y entrega de pedido por talle; oferta cuenta unidades de varios talles.

## Fuera de v1

- Color u otra segunda dimensión (remera M roja / M azul).
- Precio distinto por talle.
- Órdenes a proveedor y recepción por talle.
- Aumento por Excel con código de talle.
- Imágenes por talle.
- Guía de talles (medidas) en la tienda.
