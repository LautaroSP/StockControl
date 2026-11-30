import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
    selector: 'sc-preguntas',
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <div class="faq">
      <details class="panel">
        <summary>¿Cuánto cuesta?</summary>
        <p>$ 14.999 por mes por local. Los primeros 7 días son gratis.</p>
      </details>
      <details class="panel">
        <summary>¿Cómo funciona la prueba?</summary>
        <p>Te registrás y usás un local durante 7 días. Después pagás el mes o dejás el débito automático con Mercado Pago. Si el abono vence, ese local no puede cobrar hasta renovarlo.</p>
      </details>
      <details class="panel">
        <summary>¿Los empleados se pagan aparte?</summary>
        <p>No. Sumás los empleados que necesites sin costo. Cobran en la caja y no cambian precios, salvo que se lo habilites.</p>
      </details>
      <details class="panel">
        <summary>¿Puedo tener más de un local?</summary>
        <p>Sí. Los ves todos desde la misma cuenta. Cada local es un abono aparte, y la prueba es solo para el primero.</p>
      </details>
      <details class="panel">
        <summary>¿Cómo cobro con Mercado Pago?</summary>
        <p>Conectás la cuenta de Mercado Pago del local una vez. En la caja generás un QR para la venta, cobrás con el Point o usás un QR impreso. El dinero va a la cuenta del local.</p>
      </details>
      <details class="panel">
        <summary>¿La tienda online tiene costo?</summary>
        <p>Es gratis: viene con el abono y no se cobra aparte. Por cada pedido concretado hay una gestión de $ 500. El dueño elige si la paga él o el comprador. Un pedido cancelado no la paga.</p>
      </details>
      <details class="panel">
        <summary>¿Hay que instalar algo?</summary>
        <p>No. Se usa desde el navegador de la compu o del celular.</p>
      </details>
      <details class="panel">
        <summary>¿Puedo dar de baja?</summary>
        <p>Sí, cuando quieras. El mes pagado sigue hasta su vencimiento y no se renueva.</p>
      </details>
    </div>
  `
})
export class PreguntasComponent {}
