# Tienda: políticas de devolución del vendedor

- **Roles:** dueño y socio (configuran) · comprador (las lee)
- **Tipo:** configuración de la tienda + página pública
- **Depende de:** 29 Tienda, 48 Legales, 88 Defensa del consumidor
- **Convive con:** 89 Ayuda y términos al pedir. No mezcla el tilde ni versiones de términos.

## Qué

En Tienda › Configuración el local puede escribir políticas de devolución o cambio (texto plano). Es **opcional y recomendado**. Si hay texto, el pie de la tienda muestra un link a `/tienda/{alias}/devoluciones`.

Quien vende y responde por ese texto es el local, no TiendaCaja. No reemplaza el botón de arrepentimiento ni Defensa del consumidor.

El título SEO de la ficha (`producto · tienda`) ya está (91): sin trabajo en esta tarjeta.

## Reglas

- Texto propio en `Local` (no URL externa). Tope 4.000 caracteres. Vacío o solo espacios = sin políticas.
- Dueño y socio configuran. El empleado no.
- No es obligatorio para activar la tienda.
- Pie: link «Políticas de devolución» solo si hay texto.
- Página pública con disclaimer: las define el local; vende el local, no TiendaCaja.
- Texto plano (saltos de línea). Sin HTML del usuario.
- El arrepentimiento legal (88) no se toca.

## Criterios de aceptación

- [x] Tienda › Configuración guarda el texto; vacío deja sin políticas.
- [x] El pie muestra el link solo si hay texto.
- [x] `/tienda/{alias}/devoluciones` muestra el texto y el disclaimer; sin texto, no hay políticas publicadas.
- [x] El servidor rechaza si pasa el tope.
- [x] Test xUnit de asignar (vacío, trim, tope). Requiere migración `PoliticasDevolucionTienda`.

## Fuera de v1

- URL externa, editor enriquecido, HTML del vendedor.
- Obligar políticas para publicar.
- Tilde o versión en el pedido (89).
- Cambiar el título SEO de la ficha.
- Plantilla legal larga o revisión profesional.
