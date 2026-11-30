# Tienda: banner y destacados

- **Roles:** dueño y socio (eligen) · comprador (los ve)
- **Tipo:** configuración de la tienda + catálogo público
- **Depende de:** 29 Tienda: URL pública y catálogo, 50 Tienda: panel

## Qué

Arriba de la tienda, un banner de punta a punta. Después siguen la ficha de datos y el mapa, el buscador, un carrusel de hasta 10 productos destacados y el catálogo.

El banner entra en 1080 × 360, sin agrandarse ni deformarse. Un PNG transparente (un logo) se ve al tamaño real. Una foto puede estirarse a todo el ancho.

## Reglas

- Un solo banner por local. JPG, PNG o WebP. El servidor lo guarda en WebP y conserva la transparencia.
- Cómo se muestra: estirado (llena el ancho y una banda de hasta 360 px de alto), centrado, izquierda o derecha. Esas tres quedan al tamaño real y solo se achican si la pantalla es más angosta.
- Sin banner, la tienda se ve como antes. El logo chico de la ficha no se mueve: lo usan el mapa y el link.
- Destacado: solo un producto publicado, hasta 10. Ocultarlo lo saca del carrusel.
- El carrusel muestra cada ficha a 220 px, con flechas a los costados, y avanza solo. Si entran todos, no se mueve. Se frena al pasar el mouse o si el sistema pide menos movimiento.
- Dueño y socio. El empleado no lo configura.

## Criterios de aceptación

- [x] En Tienda › Configuración se sube, se quita y se elige cómo se muestra el banner, con vista previa.
- [x] En la tienda el banner va arriba de todo, de punta a punta.
- [x] Estirado llena el ancho. Centrado, izquierda y derecha quedan al tamaño real.
- [x] En Productos, la columna Destacado marca hasta 10 publicados.
- [x] El carrusel va entre el buscador y el catálogo, con flechas, y las fichas no se estiran.
- [x] Test del dominio: medidas del banner, ajustes, tope de 10 y ocultar saca el destacado.
