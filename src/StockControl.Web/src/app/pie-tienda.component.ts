import { Component, Input, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
    selector: 'sc-pie-tienda',
    imports: [RouterLink],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <footer class="tienda-pie">
      <p>
        <strong>{{ nombre }}</strong>
        @if (direccion) { · {{ direccion }} }
        @if (cuit) { · CUIT/CUIL {{ cuit }} }
        @if (horario) { · {{ horario }} }
      </p>
      <p>Quien vende es este local, no StockControl.</p>
      <p>
        <a [routerLink]="['/tienda', alias, 'terminos']">Términos de la tienda</a>
        · <a [routerLink]="['/tienda', alias, 'arrepentimiento']">Botón de arrepentimiento</a>
        · <a href="https://www.argentina.gob.ar/economia/industria-y-comercio/defensadelconsumidor" target="_blank" rel="noopener">Defensa del consumidor</a>
        · <a routerLink="/preguntas">Preguntas frecuentes</a>
      </p>
    </footer>
  `
})
export class PieTiendaComponent {
  @Input({ required: true }) alias = '';
  @Input() nombre = '';
  @Input() direccion = '';
  @Input() horario = '';
  @Input() cuit?: string;
}
