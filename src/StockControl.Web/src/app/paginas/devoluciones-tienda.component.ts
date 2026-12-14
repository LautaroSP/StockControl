import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService, TiendaPublicaDto } from '../servicios/api.service';
import { TemaComponent } from '../tema.component';
import { NoEncontradaComponent } from './no-encontrada.component';
import { PieTiendaComponent } from '../pie-tienda.component';

@Component({
    selector: 'sc-devoluciones-tienda',
    imports: [RouterLink, TemaComponent, NoEncontradaComponent, PieTiendaComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <sc-tema />
    @if (noEncontrada) {
      <sc-no-encontrada />
    }
    @if (tienda; as t) {
      <div class="tienda">
        <article class="panel legal">
          <h1>Políticas de devolución</h1>
          <p class="meta">Estas políticas las define {{ t.nombre }}. Quien vende es este local, no TiendaCaja.</p>
          @if (texto) {
            <p class="politicas-texto">{{ texto }}</p>
          } @else {
            <p>Este local todavía no publicó políticas de devolución.</p>
          }
          <p class="meta"><a [routerLink]="['/tienda', alias]">Volver a la tienda</a></p>
        </article>
        <sc-pie-tienda
          [alias]="alias"
          [nombre]="t.nombre"
          [direccion]="t.direccion"
          [horario]="t.horario"
          [cuit]="t.cuit"
          [tienePoliticas]="!!texto" />
      </div>
    }
  `,
    styles: `
    .politicas-texto { white-space: pre-wrap; }
  `
})
export class DevolucionesTiendaComponent implements OnInit {
  tienda: TiendaPublicaDto | null = null;
  noEncontrada = false;
  alias = '';
  texto = '';

  constructor(
    private readonly ruta: ActivatedRoute,
    private readonly api: ApiService
  ) {}

  ngOnInit(): void {
    this.alias = this.ruta.snapshot.paramMap.get('alias') ?? '';
    document.title = 'Políticas de devolución';
    this.api.tienda(this.alias).subscribe({
      next: (t) => {
        this.tienda = t;
        this.texto = (t.politicasDevolucion ?? '').trim();
        document.title = `Políticas de devolución · ${t.nombre}`;
      },
      error: () => { this.noEncontrada = true; }
    });
  }
}
