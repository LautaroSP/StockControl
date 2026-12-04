# Oferta a un precio

- **Roles:** dueño (arma la oferta y ve Estadísticas). Empleado y dueño la ven aplicada en la caja.
- **Tipo:** mostrador
- **Depende de:** 34 Ofertas, 17 Estadísticas

## Qué

En Ofertas hay un tipo más: este producto a un precio. El precio es mayor a 0. Mientras la oferta esté vigente, cada unidad sale a ese precio, desde la primera. No cambia el precio de lista, el costo ni el factor de ganancia del producto.

La ganancia de la venta sigue siendo lo cobrado menos el costo. Lo cobrado es el precio de oferta. Si queda debajo del costo, esa línea suma ganancia negativa.

Al guardar, si el precio de oferta es menor al costo actual del producto, un aviso pide confirmación. Confirmado, se guarda. En la caja no se vuelve a preguntar.

En Estadísticas, una sección aparte lista los productos del período que se vendieron a pérdida. Si no hay ninguno, la sección no se muestra.

## Reglas

- El precio de oferta tiene que ser menor al precio de lista. Si es igual o mayor, no se guarda.
- Mismas fechas, solapamiento, opciones de caja y «también en la tienda» que las otras ofertas. No aplica a sector ni a genérico.
- «Desde N» y «exactamente N» no cambian: siguen pidiendo cantidad y no avisan si el precio queda bajo el costo.
- El aviso mira el costo de ese momento. Si el costo sube después, la oferta sigue.
- A pérdida es una línea del período con ganancia negativa (lo cobrado − costo × cantidad). Entra cualquier venta, no solo esta oferta. Sin costo no entra. Cobrar al costo, que deja ganancia en cero, tampoco.
- Si el mismo producto se vendió a pérdida y también con ganancia, la sección cuenta solo las unidades a pérdida.
- Mismo período y mismo local que el resto de Estadísticas. Solo el dueño.

## Criterios de aceptación

- [x] En Ofertas, el dueño elige «este producto a un precio» y carga un precio mayor a 0.
- [x] En la caja y, si está marcada, en la tienda, cada unidad de ese producto sale a ese precio mientras la oferta esté vigente.
- [x] El precio de lista, el costo y el factor de ganancia del producto quedan igual.
- [x] La ganancia de la línea es lo cobrado menos el costo. Con precio de oferta menor al costo, la ganancia es negativa.
- [x] Si el precio de oferta es menor al costo, guardar pide confirmación. Confirmado, se guarda. Si es igual o mayor, no hay aviso.
- [x] En Estadísticas, la sección «Vendidos a pérdida» muestra producto, unidades, cobrado y pérdida, de la mayor pérdida a la menor.
- [x] Si en el período no hay líneas a pérdida, esa sección no se muestra.
- [x] Sin migración: el precio ya está en la oferta.
- [x] Tests xUnit del dominio (`ServicioOfertas` y la sección de Estadísticas).
