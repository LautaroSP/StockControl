# Plan 106 · Caja: imprimir ticket vuelve al default

Tarjeta: `backlog/106-caja-imprimir-vuelve-default.md`. Depende de 18 Ticket y 08 Varios carritos. Solo plan: no hay código en este cambio.

## Resumen

El default «Imprimir ticket al cobrar» es del local (`imprimirTicketAlCobrar`, clave `ImprimirTicketAlCobrar`). En caja, cada pestaña tiene su `imprimirTicket`. `vacio()` nace con `imprimirDefault`. `vaciarActivo()` limpia líneas, descuento, al costo, espera y ofertas, y **no** toca el tilde. Cobrar un carrito fijo, cancelar, fiar, guardar en espera y el cobro sin conexión pasan por ese método. El próximo pedido del mismo F1–F4 sigue como lo dejó la venta anterior.

El tilde es por carrito, no un flag de pantalla. Cambiar de pestaña no resetea el de al lado.

## Decisiones

| Tema | Decisión |
|---|---|
| Dónde | Solo `vaciarActivo()`: `c.imprimirTicket = this.imprimirDefault`. |
| Extra | Al cobrar se cierra la pestaña. No hace falta resetearla. |
| Pestaña | `seleccionar` y F1–F4 no resetean. |
| Carrito nuevo | `vacio()` ya usa el default. |
| Espera | Cargar no escribe el tilde. Al terminar esa venta, `vaciarActivo` lo vuelve al default. Cancelar un cobro de Mercado Pago deja el carrito y el tilde. |
| Sacar la última línea | No es vaciar. El tilde queda hasta cancelar o cobrar. |
| Volver a caja | Los carritos guardados restauran cada tilde hasta que ese carrito se vacíe. |
| Dominio | No cambiar `ServicioCarritos`. Angular no lo usa. El test que deja `ImprimirTicket` igual se queda. |
| API | Sin cambio. |
| Sin test xUnit | Es estado de la pantalla. La prueba es en el navegador. |

## Cambio

Un archivo: `caja.component.ts`, en `vaciarActivo()`, junto a `sinOfertas = false`:

```ts
c.imprimirTicket = this.imprimirDefault;
```

`cobrar()` ya copia el tilde antes de vaciar, así que esa venta se imprime igual.

## Prueba en el navegador

1. Config destildada. Tildar en caja, cobrar: el carrito siguiente nace destildado. El ticket de esa venta sí sale.
2. Tildar y Cancelar: vuelve destildado.
3. Config tildada: cobrar o cancelar deja el siguiente tildado. Destildar una venta no deja destildado el siguiente.
4. F1 tildado, F2 sin tocar. Cobrar F1: F2 no cambia. Un extra cobrado se cierra.
5. Guardar en espera y cargar: al cobrar o cancelar, ese carrito vuelve al default.
6. Sin conexión, medio manual: el fijo vuelve al default.

## Archivos

- `src/StockControl.Web/src/app/paginas/caja.component.ts`

Al cerrar: la tarjeta y History. No API, no dominio, no WinForms.

## Fuera de este plan

- Recordar el último tilde entre ventas.
- Guardar el tilde en el pedido en espera.
- Impresión instantánea de la PC.
- `ServicioCarritos`.
