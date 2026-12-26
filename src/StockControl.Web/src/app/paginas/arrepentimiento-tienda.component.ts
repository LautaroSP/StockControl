import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService, TiendaPublicaDto } from '../servicios/api.service';
import { TemaComponent } from '../tema.component';
import { NoEncontradaComponent } from './no-encontrada.component';
import { PieTiendaComponent } from '../pie-tienda.component';
import { mensajeError } from '../errores-api';

@Component({
    selector: 'sc-arrepentimiento-tienda',
    imports: [FormsModule, RouterLink, TemaComponent, NoEncontradaComponent, PieTiendaComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <sc-tema />
    @if (noEncontrada) {
      <sc-no-encontrada />
    }
    @if (tienda; as t) {
      <div class="tienda">
        <article class="panel legal">
          <h1>Arrepentimiento</h1>
          <p>El vendedor es {{ t.nombre }}. Tenés 10 días corridos desde la compra o, si ya se entregó, desde la entrega.</p>
          <p>Lo que cobró el local lo devuelve el local. Si pagaste gestión a TiendaCaja, esa parte la devuelve TiendaCaja.</p>
          @if (codigo) {
            <p>Tu trámite es <strong>{{ codigo }}</strong>. Guardalo.</p>
          } @else {
            <form (ngSubmit)="enviar()">
              <label class="field">Nombre <input class="wide" type="text" name="nombre" maxlength="120" [(ngModel)]="nombre" /></label>
              <label class="field">Mail <input class="wide" type="email" name="correo" maxlength="200" [(ngModel)]="correo" /></label>
              <label class="field">Número de pedido <input class="wide" type="number" name="numeroPedido" min="1" required [(ngModel)]="numeroPedido" /></label>
              <label class="field">Mensaje <span class="meta">No hace falta explicar el motivo.</span>
                <textarea class="wide" name="mensaje" rows="4" maxlength="2000" [(ngModel)]="mensaje"></textarea>
              </label>
              <input class="campo-oculto" type="text" name="sitio" [(ngModel)]="sitio" tabindex="-1" autocomplete="off" aria-hidden="true" />
              @if (error) { <p class="error">{{ error }}</p> }
              <button class="btn btn-primary" type="submit" [disabled]="enviando">{{ enviando ? 'Enviando...' : 'Pedir el arrepentimiento' }}</button>
            </form>
          }
          <p class="meta"><a [routerLink]="['/tienda', alias]">Volver a la tienda</a></p>
        </article>
        <sc-pie-tienda [alias]="alias" [nombre]="t.nombre" [direccion]="t.direccion" [horario]="t.horario" [cuit]="t.cuit" [tienePoliticas]="!!t.politicasDevolucion" />
      </div>
    }
  `
})
export class ArrepentimientoTiendaComponent implements OnInit {
  tienda: TiendaPublicaDto | null = null;
  noEncontrada = false;
  alias = '';
  nombre = '';
  correo = '';
  numeroPedido: number | null = null;
  mensaje = '';
  sitio = '';
  codigo = '';
  error = '';
  enviando = false;

  constructor(
    private readonly ruta: ActivatedRoute,
    private readonly api: ApiService
  ) {}

  ngOnInit(): void {
    this.alias = this.ruta.snapshot.paramMap.get('alias') ?? '';
    document.title = 'Arrepentimiento de la tienda';
    this.api.tienda(this.alias).subscribe({
      next: (t) => { this.tienda = t; },
      error: () => { this.noEncontrada = true; }
    });
  }

  enviar(): void {
    if (this.numeroPedido == null || this.numeroPedido < 1) {
      this.error = 'Indicá el número de pedido.';
      return;
    }
    this.error = '';
    this.enviando = true;
    this.api.pedirArrepentimientoTienda(this.alias, {
      nombre: this.nombre,
      correo: this.correo,
      mensaje: this.mensaje,
      sitio: this.sitio,
      numeroPedido: this.numeroPedido
    }).subscribe({
      next: (r) => {
        this.enviando = false;
        this.codigo = r.codigo;
      },
      error: (err) => {
        this.enviando = false;
        this.error = mensajeError(err, 'No se pudo enviar el pedido.');
      }
    });
  }
}
