# Tienda: barra de aviso arriba

- **Roles:** dueño y socio (configuran) · comprador (la ve)
- **Tipo:** configuración de la tienda + catálogo público
- **Depende de:** 29 Tienda, 50 Tienda: panel, 54 Tienda: paleta

## Qué

Una franja angosta arriba de todo en la tienda, antes del banner (72), con un mensaje corto del local: «3 cuotas sin interés · Envío gratis desde $ 30.000», «Abrimos el domingo», etc.

En Tienda › Configuración el dueño escribe el mensaje y elige el color de fondo, con vista previa. El color del texto (blanco o negro) sale solo según el contraste.

## Reglas

- Mensaje de texto plano, una línea, tope 120 caracteres. Vacío o solo espacios = sin barra.
- Color de fondo en hex. Vacío = el acento de la tienda (54) o el de StockControl.
- Texto blanco o negro, el que tenga mejor contraste con el fondo (mismo criterio que la 54).
- Se ve en el catálogo, la ficha del producto y el carrito. No en la página del pedido.
- No es un link ni se puede cerrar. Sin HTML del usuario.
- En el celular, si no entra, el texto baja a dos líneas; no se corta.
- Dueño y socio. El empleado no.

## Criterios de aceptación

- [x] Tienda › Configuración guarda mensaje y color, con vista previa.
- [x] Sin mensaje no hay barra.
- [x] La barra va arriba de todo en catálogo, ficha y carrito.
- [x] El texto se lee en cualquier color de fondo (blanco o negro automático).
- [x] El servidor rechaza un mensaje de más de 120 o un color inválido.
- [x] Test xUnit: vacío, trim, tope, color inválido, tinta según contraste. Requiere migración `BarraAvisoTienda`.

## Fuera de v1

- Varios mensajes que rotan.
- Link en la barra, fechas de inicio y fin, botón para cerrarla.
