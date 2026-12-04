# Ayuda y términos al pedir

- **Roles:** dueño, socio y empleado (ayuda) · comprador de la tienda (acepta al pedir)
- **Tipo:** pantallas + dominio
- **Depende de:** 48 Legales, 37 Carrito y pedido
- **Convive con:** 88 Defensa del consumidor. No repite el arrepentimiento, el CUIT, el comprobante ni el aviso de datos.

## Qué

Dos huecos.

Quien ya entró no tiene a quién escribirle. El formulario de `/contacto` ya está (nombre, correo, mensaje, cebo, tope y captcha). En el pie de la barra, **Ayuda** abre esa pantalla.

El comprador confirma el pedido sin aceptar que quien vende es el local. `/tienda/{alias}/terminos` y el pie ya lo dicen, pero no hay tilde y el pedido no guarda la aceptación.

## Reglas

### Ayuda

- En el pie de la barra, para dueño, socio y empleado: Ayuda abre `/contacto`.
- No hay formulario nuevo ni endpoint nuevo.
- Volver de esa pantalla usa el historial y regresa al panel. Se sale de la barra: esa ruta no es hija del panel.

### Aceptación al pedir

- Tilde sin marcar, junto a confirmar, con enlace a los términos de esa tienda.
- Sin tilde no se manda el pedido. El servidor lo rechaza igual.
- El pedido guarda la versión de esos términos y la fecha.
- Esa versión es del texto del comprador. No es la versión del dueño (`ServicioTerminosTienda`): subirla no obliga a los locales a reaceptar para seguir publicados.

### Qué dice el texto

En los términos de la tienda, para el comprador:

- Quien vende es el local (nombre, y dirección y horario si los cargó). StockControl muestra la página.
- El producto, el precio, el stock, el envío, la factura y el reclamo de la compra son del local.
- Si el resumen muestra Gestión, ese importe es de StockControl, va aparte del precio del local, y un pedido cancelado no lo cobra.
- No se escribe que el comprador renuncia a reclamarle a StockControl, ni que StockControl no responde por nada. La Ley 24.240, artículo 37, deja sin efecto ese tipo de cláusula.
- El botón de arrepentimiento no se toca.
- El comprador no acepta los términos del abono ni los de la tienda online del dueño.

Si la 88 también toca ese texto, esta tarjeta suma el párrafo del vendedor y el tilde. La 88 sigue con el plazo de 10 días, el precio tachado y el aviso de datos.

## Criterios de aceptación

- [ ] Ayuda en el pie de la barra abre `/contacto` para dueño, socio y empleado.
- [ ] El carrito no confirma sin el tilde, que entra desmarcado.
- [ ] El servidor rechaza el pedido si no viene la aceptación.
- [ ] El pedido guarda versión y fecha. Cambiar el texto del comprador sube esa versión y no la del dueño.
- [ ] Los términos de la tienda dicen que vende el local, que StockControl muestra la página y, si figura, cobra la gestión aparte, y que un pedido cancelado no la cobra.
- [ ] El texto no incluye una renuncia a reclamar.
- [ ] Test xUnit: sin aceptación no hay pedido; con aceptación se guarda la versión. Requiere migración.

## Fuera

- Rehacer el formulario de contacto, o precargar nombre y mail de la sesión.
- Revisión de un profesional e inscripción en la AAIP: siguen en la 48.
- Arrepentimiento, CUIT del local, comprobante del abono y aviso de datos personales: los cubre la 88.
