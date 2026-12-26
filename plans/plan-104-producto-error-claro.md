# Plan 104 · Producto: el error dice qué falta

Tarjeta: `backlog/104-producto-error-claro.md`. Depende de 11 Productos. Solo plan: no hay código en este cambio.

## Resumen

Si el alta o la edición tienen un dato vacío o mal, el aviso nombra el campo y aparece **debajo de ese campo**. Si faltan varios, cada uno muestra el suyo. El texto «Revisá los datos enviados.» no se usa cuando hay un campo.

Hoy `FiltroValidacion` corta en el primer error, lo manda como `text/plain` y, si el mensaje es de fábrica (`The …` o `El campo…`), lo reemplaza por el genérico. El modal de producto pinta ese único texto arriba de Guardar.

El filtro es de toda la API. El mismo cambio nombra el campo en login, usuarios y el resto. Cada pantalla que muestra el error de un formulario lo pone debajo del campo.

## Causa

`FiltroValidacion.Invocar` valida el cuerpo y escribe `Mensaje(errores[0])`. `Mensaje` descarta el texto de fábrica y no mira `MemberNames`. `ProductoPedido` tiene `[Required]` en código y nombre, sin `ErrorMessage`. El front trata `err.error` como string.

## Decisiones

| Tema | Decisión |
|---|---|
| Dónde nace el texto | `FiltroValidacion`. Un mensaje por error, con el campo. |
| Obligatorio | `Falta el {etiqueta}.` |
| Rango o largo | `El {etiqueta} no es válido.` |
| Mensaje propio | Se deja, si no empieza con `The ` ni `El campo`. |
| Varios errores | Se devuelven todos. Cada campo muestra el suyo. |
| Respuesta | JSON `{ errores: [ { campo, mensaje } ] }`, `Content-Type: application/json`. `campo` en camelCase (`nombre`, `codigo`, `precioPorKilo`) para cruzarlo con el formulario. Sin campo, `campo` vacío y el texto va al aviso general. |
| Clientes | Hoy el front espera un string. Un helper `mensajeError` y `erroresDe` leen el JSON o un string viejo (`BadRequest` de negocio sigue siendo texto). Ninguna pantalla queda en «No se pudo guardar.» por el cambio de formato. |
| Producto | Debajo de Código, Nombre, Stock, Costo, Precio, Precio por kilo, talles y Descripción. Código repetido y nombre en blanco del endpoint también van debajo de ese campo. |
| Resto de formularios | Login, registro, recuperar, usuarios, configuración, ofertas, grupos, combos, proveedores, admin, contacto y los de la tienda: el error de validación debajo del campo. El aviso general queda para lo que no tiene campo. |
| Espacios | POST de producto: `Falta el código.` / `Falta el nombre.` debajo de cada uno. PUT: nombre en blanco, debajo de Nombre. |
| Etiqueta | Diccionario corto. Si el miembro no está, se parte el nombre. |

## API

`FiltroValidacion` junta todos los `ValidationResult`, arma el JSON y responde 400. `PrimerError` deja de ser el único texto.

Los `Results.BadRequest("…")` de negocio siguen en `text/plain`. El helper los muestra como hoy, salvo en producto, donde el código repetido se asigna al campo Código.

## Angular

- Helper nuevo, por ejemplo `errores-api.ts`: `erroresDe(err)` y `mensajeError(err)`.
- `productos.component.ts`: mapa `erroresCampo`. Al guardar, se limpia. Cada error con campo se pinta en un `<p class="error">` debajo del input. El `<p class="error">` del modal queda solo si hay un error sin campo.
- El resto de pantallas que hoy hacen `typeof err.error === 'string'` pasan por el helper y, si el formulario tiene el campo, el texto va debajo.

CSS: el `<p class="error">` ya existe. Debajo del campo, sin margen que lo separe del input. Modo oscuro igual.

## Tests

`FiltroValidacionTests`:

- `Pedido_sin_nombre_dice_falta_el_nombre`
- `Pedido_sin_codigo_dice_falta_el_codigo`
- `Pedido_sin_codigo_y_sin_nombre_devuelve_los_dos`
- `Pedido_precio_por_kilo_fuera_de_rango_nombra_el_campo`
- `Talle_sin_nombre_dice_falta_el_talle`
- `Mensaje_custom_se_respeta`
- `Mensaje_ingles_de_fabrica_no_se_muestra`
- `Pedido_valido_no_devuelve_error`

## Pasos

1. Filtro: todos los errores, JSON, campo en camelCase.
2. Tests.
3. POST y PUT de producto: blancos con el campo.
4. Helper y modal de producto, error debajo de cada campo.
5. Resto de formularios: mismo helper y el error debajo del campo.
6. `dotnet test`, `ng build` y navegador: alta sin nombre, sin código, los dos vacíos, precio por kilo inválido, login sin usuario.
7. Cierre.

## Archivos

- `src/StockControl.Api/FiltroValidacion.cs`
- `src/StockControl.Tests/FiltroValidacionTests.cs`
- `src/StockControl.Api/Program.cs` (POST y PUT de producto)
- `src/StockControl.Web/src/app/errores-api.ts` (nuevo)
- Formularios que hoy leen el error como string: productos, login, registro, recuperar, usuarios, configuración, ofertas, grupos, combos, proveedores, admin, contacto, config de tienda, carrito de la tienda

No tocar WinForms.

## Riesgo

Cambiar `text/plain` por JSON rompe cualquier pantalla que siga leyendo solo el string. El helper va en el mismo cambio que el filtro. Un `BadRequest` de texto sigue andando.
