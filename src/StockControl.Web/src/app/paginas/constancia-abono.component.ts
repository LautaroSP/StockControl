import { DatePipe } from '@angular/common';
import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService, ConstanciaAbonoDto } from '../servicios/api.service';
import { mensajeError } from '../errores-api';

@Component({
    selector: 'sc-constancia-abono',
    imports: [DatePipe, RouterLink],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <div class="topbar">
      <div>
        <h1>Constancia de pago</h1>
        <p class="meta"><a routerLink="/activar">Volver al abono</a></p>
      </div>
      <button class="btn" type="button" (click)="imprimir()">Imprimir</button>
    </div>
    @if (error) { <p class="error">{{ error }}</p> }
    @if (dato; as item) {
      <section class="legal panel constancia-print">
        <h1>Constancia de pago</h1>
        <p>Comprobante del abono de TiendaCaja.</p>
        <p><strong>Titular</strong> {{ item.titular }}</p>
        <p><strong>Identificación</strong> {{ item.identificacion }}</p>
        <p><strong>Local</strong> {{ item.nombreLocal }}</p>
        <p><strong>Plan</strong> {{ item.plan }}</p>
        <p><strong>Importe</strong> $ {{ pesos(item.importe) }}</p>
        <p><strong>Descuento</strong> $ {{ pesos(item.descuento) }}</p>
        <p><strong>Fecha</strong> {{ item.fecha ? (item.fecha | date: 'dd/MM/yyyy HH:mm') : '—' }}</p>
        <p><strong>Pago Mercado Pago</strong> {{ item.idPagoMp || '—' }}</p>
      </section>
    }
  `,
    styles: `
    .constancia-print { margin-top: 8px; }
    .constancia-print h1 { margin: 0 0 8px; font-size: 22px; }
    .constancia-print p { margin: 8px 0; }
  `
})
export class ConstanciaAbonoComponent implements OnInit {
  dato: ConstanciaAbonoDto | null = null;
  error = '';

  constructor(
    private readonly api: ApiService,
    private readonly ruta: ActivatedRoute
  ) {}

  ngOnInit(): void {
    const id = Number(this.ruta.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || id <= 0) {
      this.error = 'No encontramos esa constancia.';
      return;
    }
    this.api.constanciaAbono(id).subscribe({
      next: (c) => (this.dato = c),
      error: (e) => (this.error = mensajeError(e, 'No se pudo cargar la constancia.'))
    });
  }

  imprimir(): void {
    window.print();
  }

  pesos(n: number): string {
    return Number(n).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }
}
