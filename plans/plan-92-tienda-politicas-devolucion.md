# Plan 92 · Tienda: políticas de devolución del vendedor

Tarjeta sugerida: `backlog/92-tienda-politicas-devolucion.md` (aún no creada). Depende de 29 Tienda, 48 Legales, 88 Defensa del consumidor. Solo plan: no hay código en este cambio.

Convive con la 89 (términos al pedir): no mezcla el tilde de “vende el local” ni sube versiones de términos.

## Resumen

Dos temas de la charla:

1. **Título SEO de la ficha** — ya está. Al abrir un producto el comprador ve `Nombre · Tienda` en el tab, con meta description. Sitemap y HTML para Googlebot salieron en la 91. **Sin trabajo nuevo.**
2. **Políticas de devolución del vendedor** — opcional y recomendada. El local escribe su texto; si hay texto, el pie de la tienda muestra un link. Quien vende (y responde por ese texto) es el local, no TiendaCaja. No reemplaza el botón de arrepentimiento ni Defensa del consumidor.

## Decisiones

| Tema | Decisión |
|---|---|
| SEO título ficha | Fuera: ya `documento.title = producto · tienda` + meta + OG (91). |
| Formato del contenido | **Texto propio** en el local (textarea). No URL externa en v1: la mayoría no tiene sitio. |
| Vacío | Sin link en el pie. No hay página, o 404 si alguien inventa la ruta. |
| Quién configura | Dueño y socio, en Tienda › Configuración (mismo PUT). Empleado no. |
| Obligatorio | No. Hint: “Opcional, recomendado”. Publicar la tienda no lo exige. |
| Dónde se ve | Pie de la tienda (`sc-pie-tienda`), junto a términos / arrepentimiento / defensa. Solo si hay texto. |
| Ruta pública | `/tienda/{alias}/devoluciones`. Lazy. |
| Disclaimer en la página | Arriba o abajo: “Estas políticas las define el local. Quien vende es este local, no TiendaCaja.” |
| Relación con arrepentimiento | No se toca. El plazo legal y el trámite de la 88 siguen. El texto del vendedor es comercial (cambios, plazos propios, condiciones). |
| Aceptación al pedir | No. No pide tilde nuevo ni guarda versión en el pedido (eso es la 89). |
| Moderación / revisión | Ninguna. El local es responsable del contenido. |
| HTML / Markdown | Texto plano. Saltos de línea se respetan (`white-space` / párrafos). Sin HTML del usuario. |
| Largo | Tope razonable (p. ej. 4.000 caracteres). Vacío o solo espacios = sin políticas. |

## Migración

`PoliticasDevolucionTienda`:

- Columna `PoliticasDevolucion` en `Locales` (`text` o `varchar` con el tope).
- Default vacío / null.
- Actualizar snapshot EF y `AppDbContext`.

## Dominio

`ServicioPoliticasDevolucion` (o métodos en `ServicioTienda` si queda chico):

- `LargoMaximo` (constante).
- `Asignar(Local, string? texto)` — trim; vacío → string vacío; exceso → `ErrorNegocio`.
- `Tiene(Local)` / normalizar para el DTO público: solo exponer si hay texto.

Sin entidad aparte. Sin versiones. Sin historial.

## API

- `GET` / `PUT /configuracion/tienda`: leer y guardar `politicasDevolucion`.
- Catálogo público `GET /tienda/{alias}`: incluir algo mínimo para el pie, p. ej. `tienePoliticasDevolucion: bool`, **o** el texto completo si ya se usa en la misma vista. Preferencia: **bool en el catálogo** (el pie solo necesita saber si mostrar el link) y **GET dedicado o el mismo alias con el texto** en la página de devoluciones.
- Opción simple (recomendada): el GET público de tienda ya trae el texto (o null/vacío). La página de devoluciones reusa `api.tienda(alias)` y muestra el bloque. Un request más chico no justifica otro endpoint en v1.
- Validación: DataAnnotations `MaxLength` en `TiendaPedido` + regla de dominio.
- Rate limit de tienda pública: el mismo de siempre.

Contratos: `TiendaPedido`, DTO de configuración, DTO público de tienda.

## Angular

**Configuración** (`config-tienda.component.ts`)  
Sección “Políticas de devolución” (textarea). Hint: opcional, recomendado; el comprador las ve en el pie; son del local, no de TiendaCaja.

**Pie** (`pie-tienda.component.ts`)  
Si hay políticas: link `Políticas de devolución` → `/tienda/{alias}/devoluciones`.

**Página** (`devoluciones-tienda.component.ts` o nombre en español alineado)  
- Carga la tienda por alias.
- Si no hay texto → 404 / “no hay políticas publicadas” + link a la tienda.
- Si hay: nombre del local, disclaimer, texto con saltos de línea, link volver.
- Título del tab: `Políticas de devolución · {tienda}`.

**Rutas**  
`tienda/:alias/devoluciones` lazy, pública.

**API client**  
Campo en los DTOs existentes.

## Pasos

1. Alta de tarjeta `92` + fila en `History` (estado **no**) y plan referenciado en el log, cuando se apruebe este plan.
2. Dominio + tests (`Asignar` vacío, tope, trim).
3. Migración `PoliticasDevolucionTienda` + snapshot.
4. API config + DTO público.
5. Angular: config, pie, página, ruta.
6. Prueba en el navegador: vacío (sin link), con texto (link + página), disclaimer visible.
7. Cierre: criterios, History, una línea en el manual (Tienda › Configuración).

## Tests

`ServicioPoliticasDevolucionTests` (o el nombre del servicio):

- `Asignar_vacio_deja_sin_politicas`
- `Asignar_recorta_espacios`
- `Asignar_rechaza_si_pasa_el_tope`
- `Asignar_guarda_texto`

No hace falta test de “el pie muestra el link”: es UI.

## Fuera de este plan

- Cambiar el título SEO de la ficha (ya está).
- JSON-LD Product, landings por keyword, Search Console (quedaron fuera de la 91).
- Obligar políticas para activar la tienda.
- URL externa en lugar del texto.
- Editor enriquecido / HTML del vendedor.
- Tilde o versión en el pedido (89).
- Reemplazar o acortar el arrepentimiento / términos legales de TiendaCaja.
- Revisión legal profesional del texto modelo (si más adelante se ofrece un borrador, es otro cambio).

## Texto sugerido (solo hint de config, no plantilla obligatoria)

En Configuración, debajo del textarea, una línea de ayuda del estilo:  
“Ejemplos: plazos de cambio, si aceptás devolución sin falla, quién paga el envío del retorno. El botón de arrepentimiento legal sigue aparte.”

No pegar un modelo legal largo en v1.
