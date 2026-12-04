# Plan 87 · Oferta a un precio

Tarjeta: `backlog/87-oferta-a-precio.md`. Depende de 34 Ofertas y 17 Estadísticas. Solo plan: no hay código en este cambio.

## Resumen

Hoy `Oferta` tiene cuatro tipos: descuento, llevaPaga, precioDesde y precioExacto. Los dos de precio exigen una cantidad de 2 a 1000. Falta el caso simple: el producto a un precio desde la primera unidad.

La ganancia ya se calcula como `SubTotal − Costo × Cantidad` (`ServicioEstadisticas.GananciaDeDetalle`), y la línea guarda el costo del momento. Con el precio de oferta como lo cobrado, la ganancia negativa sale sola. No hay que tocar esa cuenta.

Esta tarjeta hace tres cosas:

1. Tipo de oferta nuevo `precio`, en el servidor y en la caja de Angular.
2. Aviso al guardar si el precio queda bajo el costo, con confirmación.
3. Sección «Vendidos a pérdida» en Estadísticas, oculta si está vacía.

## Decisiones

| Tema | Decisión |
|---|---|
| Nombre del tipo | `TipoOferta.Precio = "precio"`. Usa `PrecioUnidad`. `Lleva`, `Paga` y `Porcentaje` quedan en 0. |
| Validación | `PrecioUnidad > 0`. Mismas reglas de producto, fechas y solapamiento que hoy. |
| Precio mayor o igual a la lista | Se rechaza: «El precio de oferta tiene que ser menor al precio del producto.» Lo valida `ServicioOfertas.Validar` con el precio de lista actual. |
| Precio de la línea | `PrecioUnitarioConOferta` devuelve `PrecioUnidad` para cualquier cantidad. `CantidadCobrada` no cambia. |
| Descripción | `"a $X"` (ticket, listado y carrito). |
| Ganancia | Sin cambios: lo cobrado menos costo × cantidad. |
| Descuento de caja | Sin cambios. Va sobre el margen del precio de oferta; si está bajo el costo, el margen es 0 y no baja más. |
| Al costo | Sin cambios. Con `AnulaConAlCosto` la oferta se va y cobra el costo; sin él, cobra el costo (el porcentaje solo existe en descuento). |
| Aviso bajo el costo | El dominio expone `ServicioOfertas.BajoCosto(oferta, producto)`: tipo `precio`, costo > 0 y `PrecioUnidad < Costo`. El servidor decide, no el navegador. |
| Confirmación | `OfertaPedido.ConfirmaBajoCosto` (bool). Si `BajoCosto` y no confirmó, la API responde **409** con el texto del aviso y no guarda. El front pregunta con `DialogoService.confirmar` y reenvía con `true`. |
| Costo que sube después | No re-avisa ni apaga la oferta. |
| A pérdida | Línea del período con `Costo > 0` y `SubTotal − Costo × Cantidad < 0`. Cualquier venta, no solo esta oferta. Sin costo no entra. Al costo da 0: no entra. |
| Qué líneas | `venta.Detalles` del período, sin pagos de cuenta (`ServicioCuentas.EsPagoDeCuenta`) y sin genéricos. Lo fiado no entra hasta que se paga, como la ganancia. |
| Agrupado | Por código, igual que el top. Suma solo las líneas a pérdida: unidades, cobrado y pérdida. Orden por pérdida mayor. Tope 20, como `topN`. |
| Sector | Si tiene costo y da pérdida, entra; unidades se muestran «—» como en el top. |
| Oculta | El front no dibuja la sección con la lista vacía. |
| Escritorio | No se toca el WinForms. |

## Migraciones

Ninguna. `Ofertas.Tipo` es `varchar(20)` y `PrecioUnidad` ya existe.

## Archivos

**Dominio (`src/StockControl.Dominio/`)**
- `Oferta.cs`: constante `TipoOferta.Precio`.
- `ServicioOfertas.cs`: rama `Precio` en `ValidarTipo`, `PrecioUnitarioConOferta` y `Descripcion`; `BajoCosto(Oferta, Producto)`.
- `ServicioEstadisticas.cs`: `ItemVentaPerdida` (`Codigo`, `Nombre`, `Cantidad`, `Cobrado`, `Perdida`, `EsSector`); `ResumenEstadisticas.VendidosAPerdida`; cálculo en `Calcular`, en un método propio.

**API (`src/StockControl.Api/`)**
- `Contratos/Pedidos.cs`: `OfertaPedido.ConfirmaBajoCosto`.
- `Program.cs`: `GuardarOferta` devuelve también si falta confirmar; `POST` y `PUT /ofertas` responden 409 en ese caso. `/estadisticas` ya devuelve el resumen: solo suma la lista.

**Angular (`src/StockControl.Web/src/app/`)**
- `servicios/api.service.ts`: `'precio'` en `TipoOferta`, `confirmaBajoCosto` en `OfertaPedidoDto`, `ItemVentaPerdidaDto` y `vendidosAPerdida` en `ResumenEstadisticasDto`.
- `servicios/oferta-caja.ts`: `precioUnitarioConOferta` con `'precio'` (la caja y la caja sin conexión cotizan igual que el servidor).
- `paginas/ofertas.component.ts`: opción «Este producto a $» con solo el campo de precio; en el 409, `dialogo.confirmar` y reenvío.
- `paginas/estadisticas.component.ts`: sección «Vendidos a pérdida» con `@if (resumen.vendidosAPerdida.length)`. Colores por variables (modo oscuro).

## Pasos

1. **Dominio.** Tipo `precio`, validación, precio, descripción y `BajoCosto`. Tests.
2. **API de ofertas.** `ConfirmaBajoCosto` y 409. Probar crear y editar con y sin confirmar.
3. **Caja Angular.** `oferta-caja.ts` y el select de Ofertas. El total de la caja tiene que coincidir con el que guarda el servidor.
4. **Estadísticas.** Cálculo en el dominio, tests, sección en el front.
5. **Prueba en el navegador.** Oferta bajo el costo: aviso, confirmar, cobrar 1 y 3 unidades, ticket, tienda si está marcada, Estadísticas con y sin pérdida. Escritorio y 360 px, claro y oscuro.
6. **Cierre.** Tildar criterios, History y una línea en `Manual-de-usuario.md` (Ofertas y Estadísticas).

## Tests

xUnit en `src/StockControl.Tests/`. Extender `ServicioOfertasTests.cs` y el archivo de tests de `ServicioEstadisticas`. Un test, un comportamiento:

- `Oferta_a_precio_rechaza_precio_cero`
- `Oferta_a_precio_deja_en_cero_lleva_paga_y_porcentaje`
- `Oferta_a_precio_cobra_ese_precio_desde_la_primera_unidad`
- `Oferta_a_precio_no_cambia_precio_ni_costo_del_producto`
- `Oferta_a_precio_describe_a_pesos`
- `BajoCosto_es_verdadero_con_precio_menor_al_costo`
- `BajoCosto_es_falso_con_precio_igual_al_costo`
- `BajoCosto_es_falso_sin_costo_cargado`
- `BajoCosto_es_falso_en_otros_tipos`
- `Cobrar_con_oferta_a_precio_bajo_costo_guarda_costo_y_subtotal` (`ServicioCobro`)
- `Cobrar_con_oferta_a_precio_bajo_costo_y_descuento_de_caja_no_baja_mas`
- `Cobrar_al_costo_anula_la_oferta_a_precio_si_esta_marcada`
- `Tienda_aplica_oferta_a_precio_marcada_en_tienda`
- `Estadisticas_lista_linea_vendida_bajo_el_costo`
- `Estadisticas_no_lista_linea_sin_costo`
- `Estadisticas_no_lista_venta_al_costo`
- `Estadisticas_suma_solo_las_unidades_a_perdida_del_producto`
- `Estadisticas_ordena_vendidos_a_perdida_por_perdida_mayor`
- `Estadisticas_sin_perdida_devuelve_lista_vacia`
- `Estadisticas_a_perdida_ignora_pagos_de_cuenta_y_genericos`
- `Oferta_a_precio_rechaza_precio_igual_o_mayor_a_la_lista`

## Criterios

Los de la tarjeta, más:

- [ ] La caja (incluida sin conexión) y el servidor dan el mismo total con la oferta a precio.
- [ ] El 409 no guarda nada; confirmar guarda una sola vez.
- [ ] Sin migración y sin secretos en el diff.

## Fuera de alcance

- Re-avisar o apagar la oferta si el costo sube después.
- Aviso de pérdida en la caja al cobrar.
- Aviso bajo costo en «desde N» y «exactamente N».
- Pérdida por combos o descuento manual como sección aparte (entran si la línea da negativa, sin distinguir la causa).
- WinForms.

## History

Al cerrar, en `backlog/History.md`:

1. Fila `#orden` 88 (tarjeta 87): **no** → **sí**.
2. **Siguiente** vuelve a la 57.
3. Log: `2026-MM-DD · 87 Oferta a un precio · sí · …`.
4. Tildar criterios en `backlog/87-oferta-a-precio.md`.
