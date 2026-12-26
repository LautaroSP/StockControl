# Caja: código que no existe, nuevo o genérico

- **Roles:** empleado, dueño, socio
- **Tipo:** mejora de caja
- **Depende de:** 07 Venta en caja, 11 Productos, 32 Teclado de la caja

## Qué

Al escanear un código que el local no tiene, la caja abre un popup con el código y dos opciones:

1. **Agregar nuevo producto**: abre el alta con el código ya cargado. Al guardar, el producto entra al carrito.
2. **Agregar como genérico**: pide nombre y precio, como el botón Genérico de hoy, y entra al carrito. No crea producto ni mueve stock.

También tiene **Cancelar**.

Hoy la web solo muestra «No hay producto …». El escritorio pregunta si se quiere crear, con Sí o No, sin la opción de genérico. Esta tarjeta es de la web; el escritorio no cambia. Cierra el hueco de la 07 (el alta desde la caja).

## Reglas

- Con el popup abierto, otro escaneo no hace nada: no agrega, no cambia el código que se muestra, no elige una opción ni queda en cola para después.
- El lector escribe y manda Enter. Ese Enter no puede apretar el botón que tenga el foco: el popup abre sin foco en ninguna opción y descarta lo que manda el lector.
- Se elige con clic o toque. Escape cancela.
- Tampoco entra un escaneo hecho mientras se busca el código anterior y termina en este popup.
- **Agregar nuevo producto** lo ve solo quien puede crear productos (`Permisos.PuedeCrearProducto`). El empleado ve Genérico y Cancelar.
- Sin conexión, Agregar nuevo producto sale deshabilitado con el aviso «Necesitás conexión». Genérico funciona.
- Cancelar el popup, el alta o el genérico deja el carrito como estaba y devuelve el foco al lector.
- El alta no pierde los carritos abiertos y el producto entra al carrito desde el que se escaneó. Si es sector pide el precio; si es indumentaria, el talle.
- El genérico guarda su código `GENERIC-…`, no el escaneado. Si se vuelve a escanear ese código, el popup aparece otra vez.

## Celular

- A 360 px el popup entra en el ancho, sin scroll horizontal. Los botones van uno abajo del otro, a lo ancho y de 44 px de alto como mínimo.
- Un código largo corta en varias líneas y no ensancha el popup.
- Con el teclado abierto, el nombre, el precio y los botones del genérico y del alta se alcanzan.
- Se lee bien en modo claro y oscuro.

## Criterios de aceptación

- [x] Escanear un código inexistente abre el popup con ese código y las dos opciones.
- [x] Agregar nuevo producto abre el alta con el código cargado; al guardar, queda en el carrito.
- [x] Agregar como genérico pide nombre y precio, y lo suma sin crear producto ni mover stock.
- [x] Con el popup abierto, escanear otro código (exista o no) no cambia nada ni elige una opción.
- [x] Dos escaneos seguidos muy rápidos, el primero inexistente, dejan un solo popup.
- [x] El empleado no ve Agregar nuevo producto y la API le rechaza el alta.
- [x] Sin conexión se puede agregar como genérico.
- [x] Cancelar o Escape vuelve al lector sin tocar el carrito.
- [x] Revisado en 360 px y en escritorio, en claro y oscuro.
- [x] Tests xUnit: el empleado no crea productos; el genérico no mueve stock (si ya existen, se citan).

## Fuera de v1

- La app de escritorio (WinForms).
- Recordar el código escaneado de un genérico para la próxima venta.
- El popup en el modo balanza.
