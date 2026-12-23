# Plan 96 · Tienda: bloque de confianza en la ficha

Tarjeta: `backlog/96-tienda-bloque-confianza.md`. Depende de 38 Mercado Pago, 39 Transferencia, 40 Envío por km, 92 Políticas de devolución. Solo plan: no hay código en este cambio.

## Resumen

Debajo de Agregar (y de los packs de la 95), en la ficha del producto, tres líneas cortas con lo que el comprador quiere saber antes de comprar. Todo sale de la configuración que el local ya tiene: no hay campos nuevos ni migración.

```
💳 Pagás con: Mercado Pago · Transferencia · Al retirar o recibir
🏪 Entrega: Retiro en el local · Envío gratis desde $ 30.000
✔ Cambios y devoluciones: ver políticas
```

## Decisiones

| Tema | Decisión |
|---|---|
| Medios de pago | Mercado Pago si el local conectó la cuenta del mostrador (`PagosPedidoTienda.AceptaMercadoPago`). Transferencia si `ServicioTransferenciaTienda.Acepta`. «Al retirar o al recibir» siempre, porque el carrito siempre ofrece pagar a coordinar. Mismo orden que el carrito. |
| Entrega | «Retiro en el local» siempre. Si `ServicioEnvioTienda.Ofrece`: «Envío gratis» (gratis siempre), «Envío gratis desde $ X» (si hay monto) o «Envío a domicilio». |
| Devoluciones | Solo si hay políticas (92): link a `/tienda/{alias}/devoluciones`. Sin políticas, la línea no aparece. |
| Quién arma | El **dominio** (`ServicioConfianzaTienda`) decide qué va. El front solo pone textos e íconos. Así se prueba en xUnit. |
| Cómo llega al front | `GET /tienda/{alias}` suma `confianza` (solo con la tienda en catálogo). La ficha ya pide la tienda: sin endpoint nuevo. |
| Promesas | Nada que el local no configuró: sin «garantía», sin «compra segura», sin cuotas. |
| Dónde se ve | Solo en la ficha. No en las tarjetas del catálogo ni en el carrito (el carrito ya pregunta pago y entrega). |
| Íconos | Los que ya existen en `sc-icono`: `medios` (pago), `tienda` (entrega), `check` (devoluciones). |
| Estilo | Texto chico, color de la ficha atenuado (`--tinta-ficha`), separado por una línea fina como la consulta. Respeta paleta y modo oscuro. |

## Dominio

`ServicioConfianzaTienda` (estático, un trabajo):

```csharp
public sealed record ConfianzaTienda(
    IReadOnlyList<string> Medios,      // "mercadopago", "transferencia", "coordinar"
    bool Envio,
    bool EnvioGratisSiempre,
    decimal? EnvioGratisDesde,
    bool TienePoliticas);

public static ConfianzaTienda Armar(Local local, bool aceptaMercadoPago);
```

- `Medios`: en orden, solo los que aplican; `coordinar` siempre al final.
- `Envio = ServicioEnvioTienda.Ofrece(local)`. Si no hay envío, `EnvioGratisSiempre = false` y `EnvioGratisDesde = null`.
- `EnvioGratisDesde` solo si es mayor que 0 y no es gratis siempre.
- `TienePoliticas = ServicioPoliticasDevolucion.Tiene(local)`.

## API

- `GET /tienda/{alias}`: suma `confianza = catalogo ? ServicioConfianzaTienda.Armar(local, await PagosPedidoTienda.AceptaMercadoPago(db, local.IdLocal)) : null`.

## Angular

- **API client** (`api.service.ts`): `ConfianzaTiendaDto` y `confianza: ConfianzaTiendaDto | null` en `TiendaPublicaDto`.
- **Componente nuevo** `confianza-tienda.component.ts` (`sc-confianza-tienda`), un solo trabajo: recibe `confianza` y `alias`, y pinta las líneas con ícono. Textos:
  - `mercadopago` → «Mercado Pago», `transferencia` → «Transferencia», `coordinar` → «Al retirar o al recibir».
  - Entrega: «Retiro en el local», más «Envío gratis» / «Envío gratis desde $ X» / «Envío a domicilio».
  - Devoluciones: «Cambios y devoluciones: ver políticas» con `routerLink`.
- **Ficha** (`ficha-producto-tienda.component.ts`): `<sc-confianza-tienda>` después del botón Agregar (o de más/menos) y antes de «¿Tenés dudas sobre este producto?».
- **CSS** en el componente: lista sin viñetas, `font-size: 13px`, ícono del acento, borde superior fino con `color-mix` sobre `--tinta-ficha`.

## Tests

`ServicioConfianzaTiendaTests`:

- `Armar_solo_coordinar_si_no_hay_mp_ni_transferencia`
- `Armar_suma_mercado_pago_y_transferencia_en_orden`
- `Armar_sin_envio_no_marca_gratis`
- `Armar_envio_gratis_siempre`
- `Armar_envio_gratis_desde_monto`
- `Armar_envio_sin_gratis`
- `Armar_marca_politicas_si_hay_texto`

## Pasos

1. Dominio: `ConfianzaTienda`, `ServicioConfianzaTienda` + tests.
2. API: `confianza` en `GET /tienda/{alias}`.
3. Angular: DTO, `sc-confianza-tienda`, ubicación en la ficha.
4. Prueba en el navegador: local solo con retiro y coordinar; con MP y transferencia; envío gratis siempre, desde monto y pago; con y sin políticas; modo oscuro y 360 px.
5. Cierre: criterios, History (estado, Siguiente → 98, Log), una línea en `Manual-de-usuario.md`.

## Fuera de este plan

- Texto de garantía propio del local.
- Cuotas de Mercado Pago.
- Mostrar el bloque en el catálogo o en el carrito.
- Sellos o logos de medios de pago.
