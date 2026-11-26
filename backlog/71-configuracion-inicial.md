# Configuración inicial del local

- **Roles:** dueño (lo ve la primera vez) · socio puede guardar y deja el paso hecho
- **Tipo:** config (el primer ingreso)
- **Depende de:** 20 Configuración del local, 01 Roles y permisos

## Qué

La primera vez que el dueño entra a un local, cae en Configuración del local. Guardar esa pantalla deja el paso hecho y abre la caja. Un local que ya operaba no vuelve a pedirlo.

## Reglas

- La marca es del local, no del usuario. Cada sucursal nueva pide el paso una vez.
- Nace en falso: registro, alta del admin y contratar otro local.
- Los locales que ya están en la base quedan marcados al migrar.
- Solo se redirige al dueño. El socio y el empleado entran a la caja. Si el socio guarda antes, el dueño ya no ve el paso.
- Con un solo local operable y la marca en falso, el login entra solo. Con varios, elige y el que falta abre Configuración.
- Local vencido: primero Abono. Después, si todavía no guardó, el resto de las pantallas lo devuelve a Configuración.
- El primer guardado del dueño vuelve a la caja. Los siguientes se quedan en la pantalla.
- El empleado puede vender con los valores por defecto mientras el dueño no guardó.

## Criterios de aceptación

- [x] Un local nuevo está pendiente. Marcarlo lo deja guardado y no vuelve atrás.
- [x] Registro, alta y contratar nacen pendientes.
- [x] `GET /locales` y `POST /locales/{id}/entrar` dicen si ya se guardó.
- [x] `PUT /configuracion/local` marca el local al guardar.
- [x] El dueño con la marca en falso entra a `/configuracion` y, si abre otra pantalla, vuelve ahí. Al guardar la primera vez va a la caja.
- [x] Test del dominio: pendiente, marcar, marcar de nuevo, y los tres nacimientos.

## Fuera

- WinForms.
- Bloquear la caja del empleado hasta que el dueño guarde.
