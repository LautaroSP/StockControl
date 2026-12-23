# Plan 99 · Tienda: checkout por pasos

Tarjeta: `backlog/99-tienda-checkout-pasos.md`. Depende de 37 Carrito y pedido, 38 Mercado Pago, 39 Transferencia, 40 Envío por km. Solo plan: no hay código en este cambio.

## Resumen

El carrito (`carrito-tienda.component.ts`) hoy es un formulario largo: datos, entrega, pago y confirmar, todo junto, con el resumen a la derecha (arriba en ≤980 px). Pasa a tres pasos con una línea de progreso, igual en el celular y en escritorio:

```
(1) Tus datos ─── (2) Entrega ─── (3) Pago
```

Es presentación: el pedido se crea con el mismo `POST`, mismas reglas y mismo servidor. Sin migración, sin endpoint nuevo, sin cambio en el dominio.

## Decisiones

| Tema | Decisión |
|---|---|
| Dónde vive | En el mismo componente del carrito. Un campo `paso: 1 \| 2 \| 3` y un `@switch`. Sin rutas por paso: volver con el botón del navegador sale del carrito, como hoy. |
| Progreso | Componente chico nuevo `pasos-checkout.component.ts` (`sc-pasos-checkout`): tres círculos numerados con nombre y línea entre ellos. Hecho = tilde y clickeable; actual = acento; siguiente = gris y no clickeable. `<ol>` con `aria-current="step"`. En 360 px los nombres se achican a una línea («Datos · Entrega · Pago»). |
| Paso 1 · Tus datos | Nombre, teléfono, mail y el honeypot (sigue escondido en el paso 1). Siguiente valida: nombre de 2 a 200, teléfono con 10 a 13 dígitos (el servidor normaliza y decide), mail con el mismo formato que el servidor (`algo@algo.algo`). El error sale debajo del campo, no arriba de todo. |
| Recordar datos | Casilla «Recordar mis datos en este dispositivo», tildada por defecto. Al pasar el paso 1 se guardan nombre, teléfono y mail en `localStorage` (`sc-comprador`, uno para todas las tiendas: es el mismo comprador en el mismo navegador). Destildada: se borra. Al abrir el carrito se precargan. Servicio chico `comprador-tienda.service.ts` (leer, guardar, olvidar), como el del carrito. |
| Paso 2 · Entrega | Lo de hoy: retiro o envío, dirección, buscador, mapa, distancia y motivo si no llega. Sin envíos: solo el bloque «Retiro en el local» con dirección y horario, y Siguiente. Siguiente valida envío: dirección de 4+ caracteres, punto marcado y envío disponible. |
| Paso 3 · Pago | Medios de pago (MP, transferencia, coordinar) con sus textos, «Sumalo a tu pedido» (97), una línea **Total $ X**, error, aviso de privacidad y el botón «Pagar $ X» / «Confirmar pedido». Debajo, «Pago seguro con Mercado Pago» solo si el medio es MP. Arriba del paso, un recuadro chico con lo elegido: «Juan · 11 2345-6789 · Envío a Av. Siempre Viva 742» con «Cambiar» que vuelve al paso que corresponde. |
| Sumalo | Sale del resumen y pasa al paso 3, arriba del total, como pide la tarjeta. En los pasos 1 y 2 no se muestra (no distrae antes de tiempo). |
| Resumen | Escritorio: a la derecha, siempre abierto, como hoy (líneas, +/−, Sacar, subtotal, envío, gestión, total). Celular (≤980 px): arriba, plegado en un botón «Ver tu pedido (N) · $ total» que lo abre y lo cierra. Si una línea tiene problema de stock, se abre solo. |
| Validar por paso | Getters `paso1Listo`, `paso2Listo` y el `puedeConfirmar` de hoy (que sigue mirando todo). `Siguiente` con datos incompletos no avanza y marca los campos. Tocar un paso hecho del progreso vuelve; ir adelante solo con Siguiente. |
| Cambios que invalidan | Si en el paso 3 cambia el carrito y el envío deja de estar disponible, o si se cambia a envío sin punto, el progreso marca el paso 2 como pendiente y el botón final queda deshabilitado con el motivo. Pedido mínimo y stock se ven en el resumen como hoy y también deshabilitan el botón. |
| Errores del servidor | El error del `POST` sale en el paso 3. Si menciona teléfono, mail o nombre, se vuelve al paso 1 con el error en ese campo. Si menciona envío o dirección, al paso 2. |
| Foco | Al cambiar de paso, foco en el título del paso (`tabindex="-1"`) y scroll al inicio del formulario: en el celular el teclado no queda tapando. |
| Lo que no cambia | Pedido mínimo, envío por km, gestión, tope de stock, honeypot, `pedidoMinimoVisto`, redirección a MP o a la página del pedido, vaciar el carrito al crear. |

## Angular

- **`pasos-checkout.component.ts`** (nuevo): `@Input() actual`, `@Input() hechos: boolean[]`, `@Output() ir`. Solo dibuja y emite.
- **`comprador-tienda.service.ts`** (nuevo): `leer()`, `guardar(datos)`, `olvidar()`. Tolerante a JSON roto (lo ignora).
- **`carrito-tienda.component.ts`**:
  - `paso`, `recordar`, `resumenAbierto`, `errores` por campo.
  - `siguiente()`, `irA(n)`, `paso1Listo`, `paso2Listo`, `enfocarPaso()`.
  - Template partido en tres bloques dentro del mismo `<form>` (el `ngSubmit` sigue siendo `confirmar()`; en los pasos 1 y 2 Enter = Siguiente).
  - Sumalo movido del `<aside>` al paso 3.
  - Botón plegable del resumen para el celular.
- **CSS** (`styles.css`): `.checkout-pasos` (círculos, línea, estado hecho/actual con `--acento`), `.checkout-elegido` (recuadro con Cambiar), `.carrito-resumen-toggle` (visible solo ≤980 px), `.carrito-resumen[cerrado]` oculta el cuerpo solo en celular. Todo con variables: modo oscuro y paleta de la tienda funcionan igual.

## API y dominio

Nada. El contrato `CrearPedidoTiendaPedido` y `ServicioPedidosTienda` quedan igual.

## Tests

La tarjeta dice «sin test de dominio»: no hay regla nueva. Las reglas de pedido (mínimo, envío, stock, honeypot, teléfono, mail) ya tienen sus tests y no se tocan. Se corre la suite entera para confirmar que no se rompió nada.

## Pasos

1. `comprador-tienda.service.ts` y `pasos-checkout.component.ts`.
2. Carrito: estado de pasos, validación por paso, template en tres bloques, Sumalo al paso 3, recuadro de lo elegido.
3. Resumen plegable en el celular.
4. CSS.
5. `dotnet test` (nada debería cambiar) y `ng build`.
6. Prueba en el navegador, celular (360 px) y escritorio:
   - Retiro y coordinar.
   - Envío con mapa y Mercado Pago.
   - Transferencia.
   - Tienda sin envíos.
   - Siguiente con datos que faltan.
   - Volver tocando el progreso.
   - Datos recordados en un segundo pedido, y olvidados al destildar.
   - Sacar productos en el paso 3 hasta quedar bajo el mínimo.
   - Teléfono rechazado por el servidor, que vuelve al paso 1.
   - Honeypot.
   - Modo oscuro y paleta propia.
7. Cierre: criterios, History (estado y Log), una línea en `Manual-de-usuario.md`.

## Fuera de este plan

- Cuenta del comprador.
- Pago con tarjeta fuera de Mercado Pago.
- Un paso por ruta (`/carrito/datos`, `/carrito/entrega`…).
- Guardar la dirección de envío para el próximo pedido.
