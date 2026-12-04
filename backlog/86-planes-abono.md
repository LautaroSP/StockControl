# Planes del abono

- **Roles:** admin (arma los precios) · dueño (elige al pagar)
- **Tipo:** negocio

## Qué

El inicio muestra una tarjeta por plan. Hay dos de base: el mes y el año. Si el admin publica una promo, aparece otra tarjeta y también se puede elegir al pagar.

- **Mensual:** $ 15.000 los primeros 3 meses de ese local, después $ 20.000. Mes a mes o débito automático. Al terminar los 3 meses a $ 15.000, el débito de ese importe se cancela y hay que autorizar el de $ 20.000.
- **Anual:** $ 15.000 por mes, $ 180.000 de una vez, cubre 12 meses y no se renueva solo.
- **Promo:** la carga el admin (nombre, precio por mes, meses y precio de después). Mientras está publicada se ve en el inicio y en el pago. Cuando el local ya usó esos meses, deja de ofrecerse para ese local.

## Reglas

- Los 7 días de prueba no cuentan entre los meses de la promo.
- Los meses ya pagados antes de este cambio cuentan para el mensual: un local que ya abonó no entra en los 3 meses de $ 15.000.
- El débito que ya estaba autorizado en $ 14.999 sigue en ese importe.
- Otro local es otro abono, sin prueba, y elige su plan al pagar.

## Criterios de aceptación

- [x] La barra del inicio deja Contacto, Entrar y Registrate.
- [x] El bloque de precio muestra una tarjeta por plan activo: mensual, anual y cada promo.
- [x] Al pagar el abono, o al contratar otro local, se elige entre esos planes.
- [x] El admin cambia los importes y puede agregar una promo. El mensual no se apaga.
- [x] El año suma 12 meses y no renueva. El mes a $ 15.000 dura 3 cobros y después pasa a $ 20.000.
- [x] Tests xUnit del dominio. Requiere migración `PlanesAbono`.
