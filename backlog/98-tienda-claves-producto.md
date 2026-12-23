# Tienda: claves del producto

- **Roles:** dueño y socio (cargan) · comprador (las ve)
- **Tipo:** panel de la tienda + catálogo público
- **Depende de:** 50 Tienda: panel, 70 Tienda: ofertas y ficha

## Qué

Hasta 3 frases cortas por producto que se ven en la ficha con un tilde, entre el precio y el botón Agregar:

```
✔ Frío 24 h y caliente 12 h
✔ Tapa hermética: no gotea
✔ Entra en el portavasos del auto
```

Se cargan en una pantalla aparte del grupo Tienda, **Tienda › Claves de productos**, igual que Imágenes de productos (36): buscador, listado de publicados y las 3 líneas al lado. **No** van en el alta ni en la edición del producto.

## Reglas

- Hasta 3 por producto, cada una de 1 a 60 caracteres, texto plano. Vacías no se guardan.
- Solo productos publicados aparecen en la pantalla; si se oculta, las claves se guardan igual.
- La ficha las muestra solo si hay alguna. La descripción (70) sigue debajo, como está.
- El catálogo no las muestra.
- Dueño y socio. El empleado no.

## Criterios de aceptación

- [x] Tienda › Claves de productos lista los publicados con buscador y guarda hasta 3 claves.
- [x] La ficha muestra las claves con tilde; sin claves, nada.
- [x] El alta y la edición del producto no cambian.
- [x] El servidor rechaza más de 3 o más de 60 caracteres.
- [x] Test xUnit: tope de 3, tope de 60, vacías, trim. Requiere migración `ClavesProducto`.

## Fuera de v1

- Íconos propios por clave.
- Claves sugeridas automáticamente.
