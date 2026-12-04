# Plan 88 · Cierre (lo que falta)

Tarjeta: `backlog/88-defensa-consumidor.md`. Estado en History: **parcial**. El dominio, la API principal y buena parte del Angular ya están. Esto cierra lo pendiente.

## Resumen

No alcanza con aplicar la migración. Falta UI, un servicio en segundo plano y alinear el snapshot de EF.

## Qué ya está (no tocar)

- Dominio: arrepentimiento, reintegro de abono/tienda, CUIT, cambio de precio, cortes, constancia, términos v2.
- API: endpoints de arrepentimiento (pedir y resolver), avisos-precio, pagos/constancia, admin/cortes, PUT planes con pactado, descuento en débito vía webhook.
- Angular: formularios de arrepentimiento, admin resolver abono, CUIT en config, gestión en catálogo, carrito, pies, términos v2, `aviso-precio` en el shell.
- Migración escrita: `20261204010000_DefensaConsumidor.cs`.
- 1054 tests en verde.

## Pendiente

### 1. Snapshot EF + aplicar migración

- Actualizar `AppDbContextModelSnapshot.cs` para que incluya `CambiosPrecio`, `PreciosPactados`, `LecturasCambioPrecio`, `CortesServicio`, `DescuentosAbono` y las columnas nuevas de `Arrepentimientos` / `Abonos.Descuento`. Preferible con `dotnet ef migrations add` de control o editar a mano como el resto del repo.
- Aplicar `DefensaConsumidor` en la base local.

### 2. Tienda › Pedidos: resolver arrepentimiento

- En el detalle del pedido (`panel-pedidos.component.ts`): si hay trámite pendiente atado (`IdPedidoTienda`), mostrar código, días restantes, Reintegrar / Rechazar.
- Usar `resolverArrepentimientoTienda` (ya está en `api.service.ts`).
- `tienda-resumen.component.ts`: listar con estado y link al pedido; no solo nombre/mail.

### 3. Constancia del abono (Angular)

- Página lazy `/abono/constancia/:id` (`constancia-abono.component.ts`) con dueño/socio: titular, identificación, local, plan, importe, descuento, fecha, id MP. Imprimir con el diálogo del navegador.
- En `activar.component.ts`: lista de `pagosAbono()` (tope 24) con enlace «Constancia».
- Mostrar descuento pendiente por corte e importe pactado si el DTO de abono los trae (si la API todavía no los expone en `GET .../abono`, sumarlos ahí).

### 4. Admin › Cortes (Angular)

- Pestaña Cortes en `admin.component.ts`: listado (`GET /admin/cortes`), alta con inicio/fin/descripción + clave maestra (`POST /admin/cortes`).
- Mostrar porcentaje, pendientes y usados.
- Corregir corte (PUT) solo si el plan lo pide y la API ya lo tiene; si no hay PUT, queda fuera de este cierre (alta alcanza para operar).

### 5. ActualizadorDebitos

- `Pagos/ActualizadorDebitos.cs` (`BackgroundService`), una vez por día.
- Locales con `PrecioPactado` cuyo `HastaVence` está en los próximos 3 días y débito activo: `ClienteMercadoPago.ActualizarImporteSuscripcion` al precio nuevo del plan.
- Registrar en `Program.cs` con `AddHostedService`. Loguear fallos; reintentar al día siguiente.
- Verificar en la doc de MP el PUT de preapproval al implementar.

### 6. Cierre de tarjeta

- Tildar criterios en `88-defensa-consumidor.md`.
- History: parcial → sí; Log; Siguiente según orden.
- Una línea en `Manual-de-usuario.md` (Abono, Tienda › Pedidos, Configuración tienda, admin).

## Fuera de este cierre

- Factura C del abono (ARCA).
- Reembolso parcial por línea.
- Detección automática de cortes.
- Revisión profesional / AAIP (siguen en la 48).

## Orden sugerido

1. Snapshot + migración en local.
2. Panel de pedidos + resumen tienda.
3. Constancia + lista en Abono (+ DTO si falta descuento/pactado).
4. Admin Cortes.
5. ActualizadorDebitos.
6. Prueba en navegador y cierre History.

## Criterios de este cierre

- [x] Snapshot alineado (migración lista; aplicarla en la base al desplegar).
- [x] Dueño/socio resuelve arrepentimiento de tienda desde Pedidos.
- [x] Constancia imprimible desde Abono.
- [x] Admin carga un corte desde la UI.
- [x] El débito se actualiza solo antes del primer cobro con precio nuevo (o queda logueado el fallo).
- [x] Criterios de la 88 tildados; History en sí.
