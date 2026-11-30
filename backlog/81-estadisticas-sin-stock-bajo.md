# Estadísticas: sacar stock bajo

- **Roles:** dueño
- **Tipo:** UI — Estadísticas
- **Depende de:** 17 Estadísticas

## Qué

El bloque «Stock bajo actual» sale de Estadísticas. En el escritorio y en el celular.

## Reglas

- La pantalla ya no muestra ese título, el conteo «en alerta» ni la tabla de productos bajo el umbral.
- Sigue el filtro Stock bajo en Productos y el umbral en Configuración del local.
- El resto de Estadísticas (rendimiento, ventas del día, grupos) no se toca.

## Criterios de aceptación

- [x] Estadísticas no muestra «Stock bajo actual», ni en ancho completo ni en el celular.
- [x] Productos sigue pudiendo filtrar por stock bajo.
- [x] Sin test de dominio: se deja de mostrar un bloque, no hay regla nueva.
