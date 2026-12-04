# Plan 88 · Defensa del consumidor

Tarjeta: `backlog/88-defensa-consumidor.md`. Depende de 48 Legales, 86 Planes del abono, 37, 38 y 51 (tienda, pagos y gestión). Solo plan: no hay código en este cambio.

## Resumen

Hoy el arrepentimiento es una fila en `Arrepentimientos` con código, estado fijo `pendiente` y sin nada atado: ni pago, ni pedido, ni mail. El admin lo lee en una lista; el local, en el resumen de la tienda. Nadie lo cierra.

Las piezas para cerrarlo ya existen:

- Mail: `EnviarCorreo` (Resend) en `Program.cs`.
- Reembolso de la tienda: `PagosPedidoTienda.CancelarConReembolso` con `ClienteMercadoPagoLocal.ReembolsarPago`.
- Deuda de gestión: `ServicioGestionTienda.Anular`.
- Volver el vencimiento atrás: `ServicioAbono.AnularPagoAdmin` hace lo mismo para un pago del admin (`VenceAnterior`).
- Aviso al local: `ServicioAvisos` (campanita y push).
- CUIT validado: `Cuit` y `ConfiguracionFiscal`.
- Reaceptar términos: `ServicioTerminos.Version` y `ServicioTerminosTienda.Version`.

Hoy `PUT /admin/planes/{id}` pisa `PrecioMes` y `PrecioDespues` y el próximo cobro ya sale con el importe nuevo: no queda registro, no hay aviso y el débito sigue con el importe viejo. Los cortes no se registran.

Esta tarjeta hace siete cosas, en este orden:

1. Trámite de arrepentimiento con plazo, estados y mails (dominio común a abono y tienda).
2. Arrepentimiento del abono: pago asociado y reintegro por Mercado Pago de la plataforma.
3. Arrepentimiento de la tienda: atado al pedido, aviso al local, reintegro con la gestión.
4. Información antes de comprar: CUIT, gestión visible, aviso de transferencia y de datos.
5. Cambio de precio diferido al próximo cobro, con popup y confirmación de lectura.
6. Cortes del servicio con descuento escalonado en el próximo abono.
7. Textos versión 2 y constancia de pago del abono.

Cada bloque cierra con build y tests. Se puede mergear por bloque.

## Decisiones

| Tema | Decisión |
|---|---|
| Plazo | `ServicioArrepentimiento.DiasPlazo = 10`, días corridos. |
| Desde cuándo (abono) | `Abono.FechaAcreditacion` del pago asociado. Sin pago asociado no hay plazo calculado: el admin decide. |
| Desde cuándo (tienda) | `PedidoTienda.Entregado` si existe; si no, `Creado`. Para mercadería el plazo corre desde la entrega. |
| Dentro de plazo | `pedido.Creado <= inicio + 10 días`. Se calcula al pedir y se guarda (`DentroDePlazo`), para que no cambie al mirarlo después. |
| Estados | `pendiente` → `reintegrado` · `rechazado`. Solo desde pendiente. Rechazar exige motivo (5 a 500). Reintegrar admite nota opcional. |
| Motivo del comprador | `Mensaje` pasa a opcional en el texto (el dominio ya lo acepta vacío). La pantalla dice «No hace falta explicar el motivo». |
| Pago del abono | Al pedir, el dominio busca el último `Abono` aprobado de origen `mp` o `debito` de los locales cuyo dueño tiene ese mail, con `IdPagoMp`. Si el pedido trae `IdLocal` (botón desde Abono, con sesión), se usa ese local. Se guarda `IdAbono`. |
| Botón con sesión | En Abono, «Arrepentirme de este pago» abre `/arrepentimiento?local=…` con el mail del dueño precargado. El público sigue funcionando sin sesión. |
| Reintegro del abono | `ClienteMercadoPago.ReembolsarPago(idPago)` con el token de la plataforma. Después: `ServicioAbono.Reintegrar(local, abono)` (estado `reembolsado`, `Vence = VenceAnterior`, `EstadoAbono` anterior) y `DarDeBaja`. Si `local.Vence` ya no es el `VenceNuevo` de ese pago (hubo otro después), se rechaza en el dominio: se resuelve a mano. |
| Reintegro a mano | `reintegrar` con `aMano: true` no llama a Mercado Pago. Exige nota. Sirve para pagos del admin o fuera del canal. |
| Débito activo | Reintegrar también cancela la suscripción, igual que `/abono/baja`. |
| Pedido de la tienda | El formulario pide el número. `ServicioArrepentimiento.DeLaTienda` recibe el pedido ya buscado por `IdLocal` + `Numero`. Número inexistente: «No encontramos ese pedido en esta tienda.» Se exige que el mail coincida con el del pedido, para que un tercero no arrepienta pedidos ajenos. |
| Pedido cancelado | No se acepta: «Ese pedido ya está cancelado.» |
| Reintegro de la tienda | Lo marca dueño o socio. Pedido pagado por Mercado Pago y no entregado: usa `CancelarConReembolso` (devuelve todo, gestión incluida; Mercado Pago devuelve la comisión de la plataforma en el reembolso total). Entregado: reembolso total por el mismo endpoint de MP del local + `ServicioGestionTienda.Anular` si había deuda. Transferencia o efectivo: se marca a mano y la deuda de gestión se anula. |
| Stock al reintegrar | Pedido no entregado: libera la reserva (ya lo hace cancelar). Entregado: no vuelve stock solo; el local lo ajusta si recibe la mercadería. |
| Venta ya registrada | Si el pedido entregado generó venta, el reintegro no la anula: queda como hoy, el dueño la anula desde Informes si corresponde. Se muestra el aviso. |
| Aviso al local | Tipo nuevo `arrepentimiento` en `ServicioAvisos`, mismo circuito que pedido nuevo. Preferencia de push igual que pedidos. |
| Mails | Al pedir (comprador y admin o dueño del local) y en cada cambio de estado. Si Resend no está configurado o falla, el trámite se guarda igual y queda `MailEnviado = false` visible en el panel. El código se sigue mostrando en pantalla. |
| CUIT del local | Campo en Tienda › Configuración que escribe `ConfiguracionFiscal.Cuit` (crea la fila si no está, con `Activa = false` y sin punto de venta). Validación con `Cuit.EsValido`. No se toca la pantalla de Facturación oculta. `ConfiguracionFiscal.Validar` sigue pidiendo punto de venta solo para facturar. |
| Tienda sin CUIT | `ServicioTienda.Vista` devuelve cerrada con motivo `datos`. Publicar sin CUIT: «Cargá el CUIT del local para publicar la tienda.» Las tiendas ya activas sin CUIT quedan cerradas al desplegar, sin días de aviso: hoy son todas de prueba. El dueño ve el aviso en Tienda online. |
| CUIT público | `TiendaPublicaDto.Cuit`, formateado `20-12345678-9`. Solo el CUIT, sin domicilio fiscal. |
| Gestión visible | `TiendaPublicaDto.GestionComprador` (0 si la absorbe el local o está exento). Catálogo y ficha: línea «Cada pedido suma $ X de gestión de StockControl». |
| Aviso de transferencia | En el carrito, al elegir transferencia: «Si hay que devolver el pago, la devolución la hace el local a mano.» |
| Aviso de datos | En el carrito, arriba de Confirmar: «Tus datos se usan para este pedido. Los guarda StockControl por cuenta de {local}. Ver privacidad.» No es tilde: es informativo. |
| Enlace a Defensa del Consumidor | Pie público y pie de la tienda: «Defensa del consumidor», a la página oficial de reclamos de la Nación. La URL exacta se verifica al implementar (no se copia de memoria); la de la provincia la confirma el profesional. |
| Versión 2 | `ServicioTerminos.Version = "2"` y `ServicioTerminosTienda.Version = "2"`. Fecha visible en las páginas. Dueño y socio reaceptan al entrar (ya existe); la tienda online pide reaceptar al publicar o al entrar a Tienda online. |
| Identificación del titular | Queda «identificación 23-40133767-9», como hoy. Los términos de la tienda online siguen diciendo CUIT. |
| Textos que dependen del profesional | Jurisdicción y perecederos van como borrador en la tarjeta antes de tocar código. El código publica lo que quede en la tarjeta. |
| Cambio de precio: qué se registra | `PUT /admin/planes/{id}` compara `PrecioMes` y `PrecioDespues` con los de antes. Si alguno sube, guarda un `CambioPrecio` (plan, importes viejos y nuevos, fecha, admin). Una baja no se registra: rige en el próximo cobro y no lleva popup. |
| Cambio de precio: desde cuándo | Por local, `PrecioPactado` (plan, importe viejo, `HastaVence` = `local.Vence` en el momento de la suba). Se crea solo para locales al día con un período pagado de ese plan. Prueba, vencidos y pendientes pagan el precio que ven al pagar: no hay período pagado que respetar. |
| Cambio de precio: importe a cobrar | `ConsultaPlanes.Resolver` usa el importe pactado si el cobro paga un período que empieza antes de `HastaVence` (renovación desde el vencimiento: el cobro que paga el período en curso). Si el local paga por adelantado un mes que empieza en `HastaVence` o después, ya va el precio nuevo. Se borra el pactado al usarse o al pasar `HastaVence`. |
| Precio de lanzamiento | El paso de $ 15.000 a $ 20.000 de la 86 no crea `CambioPrecio`. |
| Año pago | Si el período vigente del local es un anual (el último `Abono` aprobado tiene `Meses = 12` y su `VenceNuevo` es `local.Vence`), no se crea `PrecioPactado` ni se muestra el popup, cambie el plan que cambie. El año no renueva: al vencer elige plan al precio del momento. El descuento por corte sí le llega. |
| Popup | `GET /locales/actual/avisos-precio` devuelve los cambios del plan del local que el usuario no leyó. El shell lo pide al entrar a un local (dueño y socio). Diálogo: «A partir del próximo mes, el abono de {plan} es $ X. Hoy pagás $ Y.» Con débito: «El débito automático va a cobrar $ X.» Enlace «Dar de baja» a Abono. Botón «Confirmar lectura» → `POST …/{id}/leido`. Guarda `LecturaCambioPrecio` (usuario, cambio, local, fecha). Sin confirmar, vuelve en el próximo ingreso; no bloquea la caja. |
| Débito con precio nuevo | `ClienteMercadoPago.ActualizarImporteSuscripcion(id, importe)` (PUT de la preapproval con `auto_recurring.transaction_amount`; verificar en la documentación de Mercado Pago al implementar). Lo corre un servicio en segundo plano una vez por día para los locales cuyo `HastaVence` es en los próximos 3 días. Si falla, reintenta al día siguiente y lo loguea. Si el cobro igual llega con el importe viejo, se acepta (`ValidarCobroDebito` ya acepta cualquier importe). |
| Débitos viejos de $ 14.999 | Una suba nueva también les llega, con el mismo aviso. La regla de la 86 era para el cambio a planes, no para futuras subas. |
| Corte: registro | Admin › pestaña Cortes: inicio, fin y descripción, con la clave maestra. Se puede corregir mientras no haya descuentos usados. Sin detección automática. |
| Corte: escala | `ServicioCortes.Porcentaje(duracion)`: más de 168 h → 100; más de 120 h → 75; más de 72 h → 50; más de 48 h → 25; si no, 0. Estrictamente mayor: 48 h justas no dan descuento. |
| Corte: a quién | Locales activos con `EstadoAbono` al día y `Vence > inicio` en el momento del inicio (no prueba). Un `DescuentoAbono` por local (corte, porcentaje, estado pendiente o usado, abono donde se usó). |
| Corte: importe | Descuento = porcentaje × importe de un mes del plan del local. Mensual: el importe del cobro. Anual: `PrecioMes` del anual. Promo: su precio del mes. Redondeo a peso. |
| Corte: pago a mano | `ConsultaPlanes.Resolver` resta el descuento pendiente más viejo. Al acreditarse, pasa a usado. 100 % en el mensual: se acredita el mes sin preferencia (`Abono.OrigenCompensacion`, importe 0). En el anual, 100 % resta un mes del total, no regala el año. |
| Corte: débito | El cobro de Mercado Pago llega entero. Al acreditarlo, si hay descuento pendiente, `ReembolsarPago(idPago, monto)` reintegra el porcentaje y marca usado. Si el reembolso falla, queda pendiente y el admin lo ve. |
| Corte: varios pendientes | Uno por cobro, del más viejo al más nuevo. |
| Corte: aviso | En Abono: «Tenés un descuento de 25 % en el próximo abono por el corte del dd/mm al dd/mm.» Sin popup. |
| Constancia del abono | No es factura. Página `/abono/constancia/{id}` con titular, identificación, local, plan, importe, fecha y id del pago de Mercado Pago. Impresión por diálogo del navegador, como el ticket. Lista de pagos aprobados en Abono (tope 24). La factura C queda fuera hasta confirmar la situación fiscal del titular. |
| Escritorio | No se toca el WinForms. |

## Migraciones

Una: `DefensaConsumidor`.

- `Arrepentimientos`: `IdAbono int null`, `IdPedidoTienda int null`, `DentroDePlazo bool null`, `Motivo varchar(500)`, `Nota varchar(500)`, `Resuelto timestamptz null`, `ResueltoPor varchar(120)`, `MailEnviado bool`. Índice por `IdPedidoTienda`. `Estado` sigue en `varchar(20)`.
- `Abonos.Estado` y `Abonos.Origen` ya son texto: suman `reembolsado` y `compensacion` sin cambio de columna. `Abonos.Descuento decimal` (lo restado por un corte, 0 si no hubo).
- `CambiosPrecio`: `Id`, `IdPlan`, `PrecioMesAntes`, `PrecioMes`, `PrecioDespuesAntes`, `PrecioDespues`, `Fecha`. Sin `IdLocal`: es de la plataforma.
- `PreciosPactados`: `Id`, `IdLocal`, `IdCambio`, `IdPlan`, `Importe`, `HastaVence`. Con RLS por `IdLocal`.
- `LecturasCambioPrecio`: `IdCambio`, `IdUsuario`, `IdLocal`, `Fecha`. Clave única (`IdCambio`, `IdUsuario`, `IdLocal`).
- `CortesServicio`: `Id`, `Inicio`, `Fin`, `Descripcion varchar(200)`, `Creado`.
- `DescuentosAbono`: `Id`, `IdLocal`, `IdCorte`, `Porcentaje`, `Estado`, `IdAbono int null`, `Creado`, `Usado`. Con RLS por `IdLocal`. Único (`IdLocal`, `IdCorte`).
- RLS: `Arrepentimientos` con `IdLocal` ya tiene política; revisar que el update de dueño o socio la respete. Las tablas nuevas con `IdLocal` suman su política en la misma migración.

`ConfiguracionFiscal` ya existe. Sin columnas nuevas en `Locales`.

## Archivos

**Dominio (`src/StockControl.Dominio/`)**
- `Arrepentimiento.cs`: estados `Reintegrado` y `Rechazado`; campos nuevos.
- `ServicioArrepentimiento.cs`: `DiasPlazo`; `Nuevo(…, Abono? pago, ahora)` y `DeLaTienda(local, pedido, nombre, correo, mensaje, ahora)` con plazo calculado; `Reintegrar(tramite, nota, aMano, ahora, quien)`; `Rechazar(tramite, motivo, ahora, quien)`; `DiasRestantes(tramite, ahora)`; `PagoAsociado(IEnumerable<Abono>)`.
- `ServicioAbono.cs`: `Reintegrar(Local, Abono)` y el estado `Abono.Reembolsado`.
- `ServicioPedidosTienda.cs` o `ServicioPagoPedidoTienda.cs`: `ReintegrarPorArrepentimiento(pedido, ahora)` que decide reembolso MP, a mano y si anula gestión.
- `ServicioTienda.cs`: motivo de cierre `datos`; `ExigirCuitAlPublicar`.
- `ServicioAvisos.cs`: tipo `arrepentimiento` con título y texto.
- `ServicioTerminos.cs` y `ServicioTerminosTienda.cs`: versión 2.
- `ServicioConstanciaAbono.cs` (nuevo, un trabajo): arma la constancia desde `Abono`, `Local` y el plan.
- `CambioPrecio.cs`, `PrecioPactado.cs`, `LecturaCambioPrecio.cs` (nuevos, entidades).
- `ServicioCambioPrecio.cs` (nuevo): `Detectar(planAntes, planDespues, ahora)` devuelve el cambio solo si sube; `Pactar(cambio, locales, ahora)`; `ImporteParaCobro(pactado, inicioPeriodo, importeLista)`; `Pendientes(cambios, lecturas, idUsuario, idLocal)`; `Texto(cambio, plan, pactado)`.
- `CorteServicio.cs`, `DescuentoAbono.cs` (nuevos, entidades).
- `ServicioCortes.cs` (nuevo): `Porcentaje(TimeSpan)`, `Validar(inicio, fin)`, `Afectados(locales, inicio)`, `Repartir(corte, locales)`, `Importe(descuento, plan)`, `Siguiente(descuentos)`, `Usar(descuento, abono, ahora)`.
- `ServicioPlanes.cs`: `Importe` recibe el pactado y el descuento, o un método aparte que los combina, sin romper los tests de la 86.
- `ServicioAbono.cs`: `Abono.OrigenCompensacion` y acreditar un mes sin cobro.

**API (`src/StockControl.Api/`)**
- `Pagos/ClienteMercadoPago.cs`: `ReembolsarPago(string idPago, decimal? monto = null)` (sin monto, total) y `ActualizarImporteSuscripcion(string id, decimal importe)`.
- `Pagos/ConsultaPlanes.cs`: `Resolver` aplica el precio pactado y el descuento pendiente.
- `Pagos/AvisosMercadoPago.cs`: al acreditar un cobro del débito, reintegra el descuento pendiente.
- `Pagos/ActualizadorDebitos.cs` (nuevo, `BackgroundService`): una vez por día, actualiza el importe de las suscripciones con `HastaVence` cercano.
- Admin: `PUT /admin/planes/{id}` registra el cambio y pacta los locales en la misma transacción. `GET/POST/PUT /admin/cortes` (clave maestra); crear o corregir reparte los descuentos.
- Dueño y socio: `GET /locales/actual/avisos-precio`, `POST /locales/actual/avisos-precio/{id}/leido`. `AbonoDto` suma `descuentoPendiente` (porcentaje, corte) y el importe pactado si hay.
- `Contratos/Pedidos.cs`: `ArrepentimientoPedido.IdLocal` y `NumeroPedido`; `ResolverArrepentimientoPedido` (`Accion`, `Motivo`, `Nota`, `AMano`); `TiendaPedido.Cuit`.
- `Program.cs` (o un archivo `Legales/EndpointsArrepentimiento.cs` para no seguir creciendo `Program.cs`):
  - `POST /arrepentimiento` y `POST /tienda/{alias}/arrepentimiento` con pago o pedido asociado y mails.
  - `POST /admin/arrepentimientos/{codigo}/resolver` (admin, clave maestra como los otros pagos).
  - `POST /arrepentimientos-tienda/{codigo}/resolver` (dueño y socio).
  - Listados devuelven estado, plazo, días restantes, pago o pedido y `mailEnviado`.
  - `GET /locales/actual/abono/pagos` y `GET /locales/actual/abono/pagos/{id}/constancia`.
- `Tienda/…`: `GET /tienda/{alias}` suma `cuit` y `gestionComprador`; `PUT /configuracion/tienda` guarda el CUIT.
- Mails: `EnviarCorreo` a un archivo `Correo/` con plantillas de texto de arrepentimiento. Sin HTML.

**Angular (`src/StockControl.Web/src/app/`)**
- `servicios/api.service.ts`: DTOs nuevos y campos sumados.
- `paginas/arrepentimiento.component.ts`: plazo, motivo opcional, precarga con `?local=`.
- `paginas/arrepentimiento-tienda.component.ts`: número de pedido, plazo, motivo opcional.
- `paginas/admin.component.ts`: pestaña Arrepentimiento con pago, plazo, Reintegrar (MP o a mano) y Rechazar con motivo.
- `paginas/panel-pedidos.component.ts`: trámite en el detalle del pedido con días restantes y acciones. `tienda-resumen.component.ts` deja el contador y enlaza al pedido.
- `paginas/activar.component.ts`: «Arrepentirme de este pago» dentro de los 10 días; lista de pagos con «Constancia».
- `paginas/constancia-abono.component.ts` (nuevo): constancia imprimible.
- `aviso-precio.component.ts` (nuevo): diálogo del cambio de precio con «Confirmar lectura» y enlace a la baja. Lo monta el shell al entrar al local.
- `paginas/activar.component.ts`: descuento pendiente por corte e importe pactado.
- `paginas/admin.component.ts`: pestaña Cortes (alta, corrección, locales alcanzados, descuentos usados o pendientes, reembolsos fallidos).
- `paginas/config-tienda.component.ts`: campo CUIT.
- `paginas/tienda.component.ts`, `ficha-producto-tienda.component.ts`: línea de gestión.
- `paginas/carrito-tienda.component.ts`: aviso de transferencia y de datos.
- `pie-tienda.component.ts`: CUIT, «Botón de arrepentimiento», Defensa del consumidor.
- `pie-publico.component.ts` y pie de `landing.component.ts`: Defensa del consumidor.
- `paginas/terminos.component.ts`, `privacidad.component.ts`, `terminos-tienda.component.ts`, `terminos-tienda-online.component.ts`: versión 2.
- `app.routes.ts`: ruta lazy de la constancia con `duenoGuard`.

## Pasos

1. **Textos primero.** Escribir el borrador versión 2 en la tarjeta (términos, tienda, tienda online, privacidad) con los puntos que dependen del profesional marcados. El dueño lo aprueba antes de codear el bloque 5.
2. **Dominio del trámite.** Estados, plazo, motivo, días restantes. Tests.
3. **Migración `DefensaConsumidor`.** Aplicar en local. Revisar RLS.
4. **Abono.** Pago asociado, `ReembolsarPago`, `ServicioAbono.Reintegrar`, endpoints, admin, botón en Abono, mails. Probar con un pago de prueba de Mercado Pago (sandbox) y con uno a mano.
5. **Tienda.** Número de pedido y mail, reintegro por caso (MP sin entregar, MP entregado, transferencia, efectivo), anulación de gestión, aviso al local, panel de pedidos, mails.
6. **Antes de comprar.** CUIT en configuración y vista cerrada sin CUIT, gestión en catálogo y ficha, avisos del carrito, pies.
7. **Cambio de precio.** Dominio y tests, registro en `PUT /admin/planes`, precio pactado en `Resolver`, popup y lectura, actualizador del débito. Probar: suba con un local al día (paga el viejo en la renovación, el nuevo en la siguiente), con uno en prueba (paga el nuevo), con débito (la suscripción pasa al nuevo).
8. **Cortes.** Dominio y tests de la escala, pestaña del admin, descuento en el pago a mano, reintegro parcial en el débito, aviso en Abono. Probar con un pago de prueba de Mercado Pago (sandbox).
9. **Textos versión 2.** Páginas, versiones y reaceptación. Los términos publican la escala de cortes y el aviso de cambio de precio.
10. **Constancia del abono.** Lista y página imprimible. Muestra el descuento por corte si hubo.
11. **Prueba en el navegador.** Recorrido completo de abono y tienda, popup del precio, descuento por corte. Escritorio y 360 px, claro y oscuro. Mails en Resend de prueba.
12. **Cierre.** Tildar criterios, History, `Manual-de-usuario.md` (Abono, Tienda › Pedidos, Tienda › Configuración, admin).

## Tests

xUnit en `src/StockControl.Tests/`. Extender `ServicioLegalesTests.cs` y `ServicioTerminosTiendaTests.cs`; sumar `ServicioArrepentimientoTests.cs` si el archivo de legales crece demasiado. Un test, un comportamiento:

- `Arrepentimiento_del_abono_dentro_de_los_10_dias_queda_en_plazo`
- `Arrepentimiento_del_abono_al_dia_11_queda_fuera_de_plazo`
- `Arrepentimiento_sin_pago_asociado_no_calcula_plazo`
- `Arrepentimiento_acepta_mensaje_vacio`
- `PagoAsociado_toma_el_ultimo_aprobado_de_mercado_pago`
- `PagoAsociado_ignora_pagos_del_admin_y_de_gestion`
- `Reintegrar_pasa_de_pendiente_a_reintegrado`
- `Rechazar_sin_motivo_falla`
- `Resolver_un_tramite_ya_resuelto_falla`
- `Reintegrar_a_mano_sin_nota_falla`
- `Reintegrar_abono_vuelve_al_vencimiento_anterior_y_no_renueva`
- `Reintegrar_abono_con_otro_pago_posterior_falla`
- `Arrepentimiento_de_tienda_con_pedido_de_otro_local_falla`
- `Arrepentimiento_de_tienda_con_mail_distinto_al_del_pedido_falla`
- `Arrepentimiento_de_tienda_con_pedido_cancelado_falla`
- `Plazo_de_tienda_corre_desde_la_entrega`
- `Plazo_de_tienda_sin_entregar_corre_desde_la_creacion`
- `Reintegro_de_tienda_por_transferencia_anula_la_deuda_de_gestion`
- `Reintegro_de_tienda_por_efectivo_anula_la_deuda_de_gestion`
- `Reintegro_de_tienda_pagado_y_sin_entregar_cancela_con_reembolso`
- `Reintegro_de_tienda_sin_gestion_no_toca_deudas`
- `Tienda_sin_cuit_queda_cerrada_por_datos`
- `Publicar_tienda_sin_cuit_falla`
- `Cuit_invalido_no_se_guarda_en_la_tienda`
- `Aviso_de_arrepentimiento_va_a_los_usuarios_con_permiso_de_pedidos`
- `Terminos_version_1_obligan_a_reaceptar`
- `Terminos_de_tienda_version_1_obligan_a_reaceptar_al_publicar`
- `Constancia_de_abono_lleva_plan_importe_fecha_e_id_de_pago`
- `Constancia_de_abono_de_otro_local_falla`
- `Cambio_de_precio_se_registra_solo_si_sube`
- `Cambio_de_precio_no_se_registra_por_el_paso_del_precio_de_lanzamiento`
- `Suba_pacta_el_precio_viejo_hasta_el_vencimiento_del_local_al_dia`
- `Suba_no_pacta_locales_en_prueba_ni_vencidos`
- `Renovacion_del_periodo_en_curso_cobra_el_precio_pactado`
- `Cobro_de_un_periodo_que_empieza_en_el_vencimiento_pactado_cobra_el_precio_nuevo`
- `Aviso_de_precio_queda_pendiente_hasta_confirmar_lectura`
- `Lectura_de_un_usuario_no_cuenta_para_otro`
- `Aviso_de_precio_no_se_muestra_a_empleados`
- `Suba_no_pacta_ni_avisa_al_local_con_el_anio_pago`
- `Corte_de_48_horas_justas_no_da_descuento`
- `Corte_de_48_horas_y_un_minuto_da_25`
- `Corte_de_72_horas_y_un_minuto_da_50`
- `Corte_de_5_dias_y_un_minuto_da_75`
- `Corte_de_7_dias_y_un_minuto_es_gratis`
- `Corte_alcanza_solo_locales_al_dia_al_empezar`
- `Corte_no_alcanza_locales_en_prueba`
- `Descuento_del_mensual_es_sobre_el_importe_del_cobro`
- `Descuento_del_anual_es_sobre_un_mes`
- `Descuento_gratis_en_el_mensual_acredita_el_mes_sin_cobro`
- `Dos_descuentos_pendientes_se_usan_de_a_uno`
- `Corte_con_fin_antes_del_inicio_falla`

## Criterios

Los de la tarjeta, más:

- [ ] Si Resend falla, el trámite se guarda y el panel muestra que el mail no salió.
- [ ] Guardar un plan sin subir el precio no crea cambio ni popup.
- [ ] Un descuento por corte no se usa dos veces aunque el webhook del débito llegue repetido.
- [ ] Reintegrar dos veces el mismo trámite no hace dos reembolsos (estado en la misma transacción que el llamado a Mercado Pago, como `CancelarConReembolso`).
- [ ] Un JWT de un local no lee ni resuelve trámites de otro local.
- [ ] Rate limit `contacto` en los dos formularios públicos; honeypot sigue.
- [ ] Una migración, sin secretos en el diff.

## Fuera de alcance

- Factura C del abono con ARCA. Depende de confirmar si el titular está inscripto y de cerrar la 67.
- Reembolso parcial de un pedido (una línea sí, otra no).
- Detectar cortes solo (monitoreo). El admin los carga.
- Popup por bajas de precio o por el paso del precio de lanzamiento.
- Devolver stock solo al reintegrar un pedido entregado.
- Anular sola la venta del pedido entregado.
- Libro de quejas, revisión del profesional e inscripción en la AAIP (siguen en la 48).
- WinForms.

## History

Al cerrar, en `backlog/History.md`:

1. Fila `#orden` 89 (tarjeta 88): **no** → **sí**.
2. **Siguiente**: la que corresponda según el orden.
3. Log: `2026-MM-DD · 88 Defensa del consumidor · sí · …`.
4. Tildar criterios en `backlog/88-defensa-consumidor.md`.
