import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService, TiendaPublicaDto } from '../servicios/api.service';
import { TemaComponent } from '../tema.component';
import { NoEncontradaComponent } from './no-encontrada.component';
import { PieTiendaComponent } from '../pie-tienda.component';

@Component({
    selector: 'sc-terminos-tienda',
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
          <h1>Términos de la tienda</h1>
          <p class="meta">Versión 2 · 3 de diciembre de 2026</p>
          <p>Quien vende es {{ t.nombre }}, no TiendaCaja.</p>
          @if (t.direccion) { <p>Dirección: {{ t.direccion }}</p> }
          @if (t.horario) { <p>Horario: {{ t.horario }}</p> }
          <p>Los precios son los publicados. El stock que se muestra es si hay o no hay, sin la cantidad. El pedido es retiro en el local, o envío si el local lo ofrece. El pago es el que el local tenga habilitado.</p>
          <p>El catálogo (nombres, precios y fotos) es del local. No se copia para armar otra tienda ni un listado.</p>
          <p>El comprador puede arrepentirse en 10 días corridos con el botón de esta tienda. La cosa se devuelve en el estado en que se recibió. Lo perecedero o ya consumido queda a cargo del local.</p>
          <p>Si el pago fue a Mercado Pago, el reintegro de lo que cobró el local lo hace el local desde esa cuenta. La gestión de TiendaCaja, si la pagó el comprador, la devuelve TiendaCaja. Si fue una transferencia, la devolución es a mano y la hace el local.</p>
          <p>El precio tachado de una oferta es responsabilidad del local. Tiene que ser un precio que se cobró antes.</p>
          <p class="meta"><a [routerLink]="['/tienda', alias]">Volver a la tienda</a></p>
        </article>
        <sc-pie-tienda [alias]="alias" [nombre]="t.nombre" [direccion]="t.direccion" [horario]="t.horario" [cuit]="t.cuit" [tienePoliticas]="!!t.politicasDevolucion" />
      </div>
    }
  `
})
export class TerminosTiendaComponent implements OnInit {
  tienda: TiendaPublicaDto | null = null;
  noEncontrada = false;
  alias = '';

  constructor(
    private readonly ruta: ActivatedRoute,
    private readonly api: ApiService
  ) {}

  ngOnInit(): void {
    this.alias = this.ruta.snapshot.paramMap.get('alias') ?? '';
    document.title = 'Términos de la tienda';
    this.api.tienda(this.alias).subscribe({
      next: (t) => { this.tienda = t; },
      error: () => { this.noEncontrada = true; }
    });
  }
}
