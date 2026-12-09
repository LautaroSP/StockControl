# Tienda: tiempo de preparación

- **Roles:** dueño y socio (configuran) · dueño, socio y empleado con pedidos (avisan) · comprador (lo ve en el carrito)
- **Tipo:** configuración de la tienda + panel + WhatsApp `wa.me`
- **Depende de:** 41 Tienda: panel de pedidos y avisos, 50 Tienda: panel, 37 Carrito y pedido

## Qué

En Tienda › Configuración el dueño fija un tiempo estimado default de preparación (en minutos). Si es 0, el comprador no ve nada y el panel no precarga. Si es mayor a 0, el carrito lo muestra **antes de pedir**, aclarando que es aproximado (puede ser menos o más).

En Tienda › Pedidos, un botón aparte **Avisar en X min** abre WhatsApp al comprador con el mensaje armado (retiro o envío según el pedido). No cambia el estado del pedido. El número del aviso no se guarda: solo arma el texto.

## Reglas

- Entero de 0 a 999 minutos. Arranca en 0.
- Dueño y socio configuran. El empleado no.
- `0` = no se muestra al comprador y no precarga el campo del panel. Igual se puede tipear un número a mano y avisar.
- `> 0` = el catálogo / carrito lo muestran antes de confirmar el pedido, con texto de que es aproximado.
- El aviso del panel no fuerza Preparando ni Listo.
- Sin teléfono del comprador, o con X en 0 / vacío, no abre WhatsApp.
- El texto distingue modalidad:
  - retiro: listo para retirar en aprox. X minutos
  - envío: listo para enviar en aprox. X minutos
- El aviso de **Listo** (“ya está listo…”) de la 41 no se toca: es otro momento.
- WhatsApp sigue siendo `wa.me` (el usuario aprieta Enviar). API de Meta: fuera.

## Criterios de aceptación

- [x] Tienda › Configuración guarda los minutos; 0 los deja sin estimado.
- [x] El carrito muestra el estimado aproximado solo si es mayor a 0, antes de pedir.
- [x] El panel tiene campo X (precargado solo si el default > 0) y botón «Avisar en X min» que no cambia el estado.
- [x] El mensaje de WhatsApp usa retiro o envío según el pedido; sin teléfono no abre.
- [x] El valor del aviso no se persiste en el pedido.
- [x] Test del dominio: asignar 0 y fuera de rango; texto retiro vs envío; 0 no arma mensaje / > 0 sí.
- [x] Requiere migración `TiempoPreparacion`.

## Fuera de v1

- Envío automático con la API de Meta.
- Contador o hora exacta en el pedido.
- Un tiempo distinto por modalidad (retiro vs envío) en la configuración.
