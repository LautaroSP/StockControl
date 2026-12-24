import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { ApiService, TEXTO_GESTION_POR_DEFECTO } from './servicios/api.service';

@Component({
    selector: 'sc-preguntas',
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <div class="faq">
      <details class="panel">
        <summary>¿Cuánto cuesta?</summary>
        <p>{{ precio }}</p>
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
        <p>Es gratis: viene con el abono y no se cobra aparte. {{ textoGestion }}</p>
      </details>
      <details class="panel">
        <summary>¿Hay que instalar algo?</summary>
        <p>No. Se usa desde el navegador de la compu o del celular.</p>
      </details>
      <details class="panel">
        <summary>¿Sirve como punto de venta?</summary>
        <p>Sí. Es un sistema de caja en el navegador: lector de código, varios puestos, ticket, cobro con Mercado Pago (QR y Point) y cierre de caja al terminar el turno.</p>
      </details>
      <details class="panel">
        <summary>¿Cómo abro mi tienda online?</summary>
        <p>En Tienda › Configuración elegís un alias, publicás productos desde Productos y compartís el link o el QR. La tienda online viene con el abono; por cada pedido concretado hay una gestión.</p>
      </details>
      <details class="panel">
        <summary>¿Puedo dar de baja?</summary>
        <p>Sí, cuando quieras. El mes pagado sigue hasta su vencimiento y no se renueva.</p>
      </details>
    </div>
  `
})
export class PreguntasComponent implements OnInit {
  precio = 'Hay un plan mensual y uno anual, por local. Los primeros 7 días son gratis. Si hay una promo, se ve en el inicio y al pagar.';
  textoGestion = TEXTO_GESTION_POR_DEFECTO;

  constructor(private readonly api: ApiService) {}

  ngOnInit(): void {
    this.api.textoGestion().subscribe({ next: (r) => (this.textoGestion = r.texto) });
    this.api.planes().subscribe({
      next: (planes) => {
        if (!planes.length) return;
        const lineas = planes.map((p) => `${p.nombre}: $ ${Math.trunc(p.precioMes).toLocaleString('es-AR')} por mes. ${p.bajada}`);
        this.precio = `${lineas.join(' ')} Los primeros 7 días son gratis, en un local.`;
      }
    });
  }
}
