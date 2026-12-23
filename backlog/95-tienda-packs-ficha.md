# Tienda: packs en la ficha del producto

- **Roles:** comprador
- **Tipo:** catálogo público
- **Depende de:** 34 Ofertas, 70 Tienda: ofertas y ficha, 87 Oferta a un precio

## Qué

Si el producto tiene una oferta de cantidad marcada «también en la tienda», la ficha muestra tarjetas para elegir cuánto llevar:

```
1 unidad                         $ 26.265
Llevás 3, pagás 2  · ahorrás $ 26.265   $ 52.530
```

Tocar una tarjeta deja esa cantidad en el carrito. Es **además** de lo que ya hay: la etiqueta de la oferta sigue en la ficha y en la tarjeta del catálogo (la vista previa del producto no cambia). Más y menos siguen funcionando.

## Reglas

- Sale de las ofertas que ya existen, sin carga nueva del dueño:
  - Llevás N, pagás M → tarjeta de N unidades.
  - Precio por unidad desde N → tarjeta de N unidades.
  - Exactamente N → tarjeta de N unidades.
  - Descuento % y oferta a un precio corren desde 1: no arman tarjeta propia.
- Siempre va «1 unidad» primero. Si no hay otra tarjeta, no se muestra el bloque.
- El importe y el ahorro de cada tarjeta los calcula el servidor con el mismo cálculo de la tienda (`AplicableEnTienda`); el navegador no calcula precios.
- La tarjeta se deshabilita si el stock rígido no alcanza para esa cantidad.
- La tarjeta de la cantidad que ya está en el carrito queda marcada.
- Indumentaria: hay que elegir el talle antes; la cantidad es de ese talle.
- Combos de varios productos no arman tarjeta.

## Criterios de aceptación

- [x] La ficha muestra «1 unidad» y la tarjeta de la oferta de cantidad, con importe y ahorro.
- [x] Tocarla deja esa cantidad en el carrito y la marca.
- [x] La etiqueta de oferta sigue en la ficha y en el catálogo.
- [x] Sin stock suficiente la tarjeta se deshabilita.
- [x] Sin oferta de cantidad no hay bloque.
- [x] Test xUnit: tarjetas por tipo de oferta, importe y ahorro, sin oferta, stock rígido.

## Fuera de v1

- Packs armados a mano por el dueño, distintos de las ofertas.
- Marcar un pack como «Recomendado».
