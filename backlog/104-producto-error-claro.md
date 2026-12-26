# Producto: el error dice qué falta

- **Roles:** dueño
- **Tipo:** arreglo
- **Depende de:** 11 Productos

## Qué

Al crear o editar un producto, si falta un dato o está mal, el aviso nombra el campo y aparece debajo de ese campo. Hoy, cuando la validación no trae un texto propio, responde «Revisá los datos enviados.» y no aclara qué falta.

## Reglas

- Nombre, código y el resto de campos obligatorios dicen cuál falló, debajo del campo.
- Si faltan varios, cada campo muestra el suyo.
- Un código repetido o un valor fuera de rango también se nombra, debajo del campo.
- El mensaje en inglés por defecto de DataAnnotations no se muestra.
- El mismo aviso por campo vale en el resto de formularios de la API.

## Criterios de aceptación

- [x] Alta sin nombre: debajo de Nombre dice que falta el nombre.
- [x] Alta sin código: debajo de Código dice que falta el código.
- [x] Alta sin código y sin nombre: cada campo muestra su aviso.
- [x] El texto «Revisá los datos enviados.» no aparece en el alta de producto.
- [x] Otro formulario (login sin usuario) muestra el aviso debajo del campo.
- [x] Test del mensaje: campo vacío o inválido devuelve el nombre del campo; dos campos vacíos devuelven los dos.

## Fuera de v1

- Validar en el navegador antes de mandar. El aviso sale cuando responde el servidor.
