import { Component, EventEmitter, Input, Output, ChangeDetectionStrategy } from '@angular/core';
import { IconoComponent } from './icono.component';

interface PasoCheckout {
  numero: 1 | 2 | 3;
  etiqueta: string;
  corta: string;
}

const PASOS: PasoCheckout[] = [
  { numero: 1, etiqueta: 'Tus datos', corta: 'Datos' },
  { numero: 2, etiqueta: 'Entrega', corta: 'Entrega' },
  { numero: 3, etiqueta: 'Pago', corta: 'Pago' }
];

@Component({
  selector: 'sc-pasos-checkout',
  imports: [IconoComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <nav aria-label="Pasos del pedido">
      <ol class="checkout-pasos">
        @for (p of pasos; track p.numero) {
          <li class="checkout-paso"
              [class.activo]="actual === p.numero"
              [class.hecho]="estaHecho(p.numero)"
              [attr.aria-current]="actual === p.numero ? 'step' : null">
            @if (puedeVolver(p.numero)) {
              <button type="button" class="checkout-paso-btn" (click)="ir.emit(p.numero)">
                <span class="checkout-paso-num" aria-hidden="true">
                  @if (estaHecho(p.numero)) { <sc-icono nombre="check" /> } @else { {{ p.numero }} }
                </span>
                <span class="checkout-paso-larga">{{ p.etiqueta }}</span>
                <span class="checkout-paso-corta">{{ p.corta }}</span>
              </button>
            } @else {
              <span class="checkout-paso-btn">
                <span class="checkout-paso-num" aria-hidden="true">
                  @if (estaHecho(p.numero)) { <sc-icono nombre="check" /> } @else { {{ p.numero }} }
                </span>
                <span class="checkout-paso-larga">{{ p.etiqueta }}</span>
                <span class="checkout-paso-corta">{{ p.corta }}</span>
              </span>
            }
          </li>
        }
      </ol>
    </nav>
  `
})
export class PasosCheckoutComponent {
  readonly pasos = PASOS;
  @Input() actual: 1 | 2 | 3 = 1;
  @Input() hechos: boolean[] = [false, false, false];
  @Output() ir = new EventEmitter<1 | 2 | 3>();

  estaHecho(numero: 1 | 2 | 3): boolean {
    return numero < this.actual && !!this.hechos[numero - 1];
  }

  puedeVolver(numero: 1 | 2 | 3): boolean {
    return numero < this.actual;
  }
}
