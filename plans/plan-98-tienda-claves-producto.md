# Plan 98 · Tienda: claves del producto

Tarjeta: `backlog/98-tienda-claves-producto.md`. Depende de 50 Tienda: panel, 70 Tienda: ofertas y ficha. Solo plan: no hay código en este cambio.

## Resumen

Hasta 3 frases cortas por producto que la ficha muestra con un tilde, entre el precio y el botón Agregar. Se cargan en una pantalla nueva del grupo Tienda, **Tienda › Claves de productos**, armada como Imágenes de productos (36): buscador, lista de publicados y un apartado por producto. El alta y la edición del producto no cambian.

```
✔ Frío 24 h y caliente 12 h
✔ Tapa hermética: no gotea
✔ Entra en el portavasos del auto
```

## Decisiones

| Tema | Decisión |
|---|---|
| Dónde se guarda | Una columna en `Productos`: `ClavesTienda` (`varchar(200)`, default `''`), con las claves separadas por salto de línea. Sin tabla nueva: el producto ya tiene el filtro por local y la política de RLS. |
| Reglas | Hasta 3 claves, cada una de 1 a 60 caracteres, texto plano. Se recortan espacios; las vacías se descartan; los saltos de línea dentro de una clave pasan a espacio. Más de 3 o una de más de 60: `ErrorNegocio`. |
| Quién carga | Dueño y socio (`PuedeConfigurarLocal`). El empleado no. |
| Qué productos | Solo publicados: la pantalla lista publicados y el `PUT` rechaza uno no publicado. Si después se oculta, las claves quedan guardadas y vuelven al publicarlo. |
| Endpoints del panel | `GET` y `PUT /productos/{id}/claves`, como `/productos/{id}/imagenes`. No se suma al `PUT` del producto: el alta no las toca. |
| Pública | Solo la ficha (`GET /tienda/{alias}/productos/{id}`) trae `claves`. El listado del catálogo no las manda: no se muestran ahí y no engordan la respuesta. |
| Ficha | Después del precio, la etiqueta de oferta y el stock; antes de los talles, los packs (95) y Agregar. La descripción (70) sigue más abajo, como está. Sin claves no se muestra nada. |
| Pantalla | En la barra, grupo Tienda, debajo de Imágenes de productos: «Claves de productos». También un botón en Tienda online (resumen), al lado de Imágenes. Ruta `/mi-tienda/claves`, lazy, con `tiendaGuard`. |
| Edición | Tres inputs con `maxlength="60"`, contador y vista previa con los tildes. Guardar por producto. Un indicador «3 claves» / «Sin claves» en la fila. |

## Migración

`ClavesProducto`:

- `Productos.ClavesTienda` `varchar(200)` not null default `''`.
- `AppDbContext` con `HasMaxLength` y `HasDefaultValue("")`; snapshot a mano.

## Dominio

`ServicioClavesProducto` (estático, un trabajo):

- `Maximo = 3`, `LargoMaximo = 60`, `LargoColumna = 200`.
- `Asignar(Producto producto, IEnumerable<string?>? claves)` — limpia, descarta vacías, valida tope y largo (todo antes de tocar el producto), guarda unidas por `\n`. Exige `producto.Publicado`.
- `Leer(Producto producto)` → `IReadOnlyList<string>` (separa por `\n`, sin vacías).

`Producto.cs`: `ClavesTienda` (`""`).

`ProductoTienda`: suma `IReadOnlyList<string>? Claves = null`. La ficha la completa con `with { Claves = ServicioClavesProducto.Leer(producto) }`.

## API

- Contrato `ClavesProductoPedido { [MaxLength(3)] List<string?> Claves }`.
- `GET /productos/{id}/claves` → `{ claves }`. 404 si no es del local.
- `PUT /productos/{id}/claves` → guarda; `ErrorNegocio` → 400. Rate limit `api`, `RequireAuthorization`, permiso `PuedeConfigurarLocal`.
- `GET /tienda/{alias}/productos/{id}`: suma `claves`.

## Angular

- **API client** (`api.service.ts`): `clavesProducto(id)`, `guardarClavesProducto(id, claves)`, `claves?: string[]` en `ProductoTiendaDto`.
- **Pantalla nueva** `claves-tienda.component.ts` (`sc-claves-tienda`): copia la estructura de Imágenes de productos (topbar, hint, buscador con espera de 350 ms, lista de publicados con nombre y código). Al abrir un producto: tres inputs, contador `N / 60`, vista previa con tildes, botones Guardar y Cerrar. Mensaje «Claves guardadas» o el error del servidor.
- **Rutas** (`app.routes.ts`): `mi-tienda/claves` lazy con `tiendaGuard`.
- **Barra** (`shell.component.ts`): link «Claves de productos» con ícono `check`, debajo de Imágenes.
- **Tienda online** (`tienda-resumen.component.ts`): botón «Claves de productos».
- **Ficha** (`ficha-producto-tienda.component.ts`): `<ul class="tienda-claves">` con `sc-icono nombre="check"` por clave.
- **CSS**: `.tienda-claves` sin viñetas, gap chico, tilde del acento (`var(--acento, var(--forest-mid))`), texto de la ficha.

## Tests

`ServicioClavesProductoTests`:

- `Asignar_guarda_hasta_tres_claves`
- `Asignar_descarta_vacias_y_recorta_espacios`
- `Asignar_pasa_saltos_de_linea_a_espacio`
- `Asignar_rechaza_mas_de_tres`
- `Asignar_rechaza_clave_de_mas_de_60_y_no_cambia_nada`
- `Asignar_rechaza_producto_no_publicado`
- `Asignar_vacio_deja_sin_claves`
- `Leer_devuelve_las_claves_en_orden`

## Pasos

1. Dominio: `Producto.ClavesTienda`, `ServicioClavesProducto`, `Claves` en `ProductoTienda` + tests.
2. Migración `ClavesProducto` + snapshot.
3. API: `GET`/`PUT /productos/{id}/claves`, `claves` en la ficha pública.
4. Angular: pantalla, ruta, barra, botón en el resumen, claves en la ficha, CSS.
5. Prueba en el navegador: cargar 3, cargar 1, vaciar, pasarse de 60 (el input corta; el servidor rechaza), producto oculto (no aparece y conserva), ficha con y sin claves, modo oscuro y 360 px.
6. Cierre: criterios, History (estado y Log), una línea en `Manual-de-usuario.md` (Tienda › Claves de productos).

## Fuera de este plan

- Íconos propios por clave.
- Claves sugeridas automáticamente.
- Mostrar las claves en el catálogo.
- Cargar claves desde el alta del producto o por Excel.
