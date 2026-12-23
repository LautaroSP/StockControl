import { Component, Input, ChangeDetectionStrategy } from '@angular/core';
import { BarraAvisoTiendaDto } from './servicios/api.service';

@Component({
    selector: 'sc-barra-aviso-tienda',
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    @if (barra) {
      <p class="tienda-barra-aviso" role="note" [style.background]="barra.color || 'var(--acento, var(--forest-mid))'" [style.color]="barra.textoClaro ? '#ffffff' : '#1b241f'">{{ barra.mensaje }}</p>
    }
  `
})
export class BarraAvisoTiendaComponent {
  @Input() barra: BarraAvisoTiendaDto | null = null;
}
