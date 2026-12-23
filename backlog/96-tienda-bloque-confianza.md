# Tienda: bloque de confianza en la ficha

- **Roles:** comprador
- **Tipo:** catálogo público
- **Depende de:** 38 Mercado Pago, 39 Transferencia, 40 Envío por km, 92 Políticas de devolución

## Qué

Debajo del botón Agregar de la ficha, unas líneas cortas con lo que el comprador quiere saber antes de comprar, armadas con datos que el local ya tiene:

- **Pagás con:** Mercado Pago · Transferencia · Al retirar / al recibir.
- **Entrega:** Retiro en el local · Envío (gratis desde $ X, si está configurado).
- **Cambios y devoluciones:** link a la página de la 92, si hay texto.

## Reglas

- Sin campos nuevos: todo sale de la configuración de la tienda.
- Cada línea aparece solo si aplica (sin transferencia configurada, no figura).
- No promete nada que el local no configuró (sin «garantía» inventada).
- Mismo estilo de íconos que la barra (31). Respeta paleta y modo oscuro.

## Criterios de aceptación

- [ ] La ficha muestra medios de pago, entrega y devoluciones según la configuración.
- [ ] Una línea sin dato no aparece.
- [ ] El link de devoluciones abre `/tienda/{alias}/devoluciones`.
- [ ] Test xUnit del armado: medios según configuración, envío gratis desde, sin políticas.

## Fuera de v1

- Texto de garantía propio del local.
- Cuotas de Mercado Pago.
