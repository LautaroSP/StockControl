import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService, ArrepentimientoTiendaDto, EstadoTienda, VistaTienda } from '../servicios/api.service';
import { IconoComponent } from '../icono.component';
import { mensajeError } from '../errores-api';

interface Estado {
  texto: string;
  clase: string;
}

@Component({
    selector: 'sc-tienda-resumen',
    imports: [RouterLink, IconoComponent],
    template: `
    <div class="topbar">
      <h1>Tienda online</h1>
    </div>
    @if (error) { <p class="error">{{ error }}</p> }
    @if (cargada) {
      <section class="panel config-form">
        @if (!alias) {
          <div class="aviso-abono">
            Tu tienda todavía no tiene alias, así que no tiene link.
            <a class="btn btn-primary" routerLink="/mi-tienda/configuracion">Ir a Configuración</a>
          </div>
        } @else {
          @if (avisoCierre) {
            <div class="aviso-abono aviso-abono-vencido" role="alert">
              {{ avisoCierre }}
              <a class="btn btn-primary" routerLink="/activar">Pagar el abono</a>
            </div>
          }
          <h2><sc-icono nombre="tienda" /> Estado <span class="badge {{ estado().clase }}">{{ estado().texto }}</span></h2>
          @if (estadoTienda === 'inactiva') {
            <p class="hint">Apagada: el link no abre hasta que la actives en <a routerLink="/mi-tienda/configuracion">Configuración</a>.</p>
          }
          <div class="row resumen-link">
            <a class="grow" [href]="link()" target="_blank" rel="noopener">{{ link() }}</a>
            <button class="btn" type="button" (click)="copiar()">Copiar</button>
            <a class="btn btn-primary" [href]="link()" target="_blank" rel="noopener">Ver mi tienda</a>
            <a class="btn" routerLink="/mi-tienda/qr">QR de la tienda</a>
          </div>
          @if (mensaje) { <p class="meta">{{ mensaje }}</p> }
        }

        <h2><sc-icono nombre="productos" /> Productos</h2>
        <p>Publicados: <strong>{{ publicados }}</strong> · Con imagen: <strong>{{ conImagen }}</strong></p>
        <div class="row">
          <a class="btn" routerLink="/productos">Publicar en Productos</a>
          <a class="btn" routerLink="/mi-tienda/imagenes">Imágenes de productos</a>
          <a class="btn" routerLink="/mi-tienda/claves">Claves de productos</a>
        </div>
        @if (arrepentimientos.length > 0) {
          <h2>Arrepentimientos</h2>
          <ul>
            @for (a of arrepentimientos; track a.codigo) {
              <li>
                <strong>{{ a.codigo }}</strong> · {{ a.nombre }} · {{ estadoTramite(a.estado) }}
                @if (diasTramite(a); as dias) { · {{ dias }} }
                · <a routerLink="/mi-tienda/pedidos" [queryParams]="a.idPedidoTienda ? { id: a.idPedidoTienda } : null">Ver pedidos</a>
              </li>
            }
          </ul>
        }
      </section>
    }
  `,
    changeDetection: ChangeDetectionStrategy.Eager,
    styles: `
    .resumen-link { align-items: center; flex-wrap: wrap; }
    .resumen-link a.grow { overflow-wrap: anywhere; }
    h2 .badge { margin-left: 8px; vertical-align: middle; }
  `
})
export class TiendaResumenComponent implements OnInit {
  alias = '';
  estadoTienda: EstadoTienda = 'inactiva';
  vista: VistaTienda | null = null;
  motivoCierre: 'abono' | 'gestion' | null = null;
  avisoCierre: string | null = null;
  publicados = 0;
  conImagen = 0;
  cargada = false;
  error = '';
  mensaje = '';
  arrepentimientos: ArrepentimientoTiendaDto[] = [];

  constructor(private readonly api: ApiService) {}

  ngOnInit(): void {
    this.api.configuracionTienda().subscribe({
      next: (r) => {
        this.alias = r.alias;
        this.estadoTienda = r.estado;
        this.vista = r.vista;
        this.motivoCierre = r.motivoCierre;
        this.avisoCierre = r.avisoCierre;
        this.publicados = r.publicados;
        this.conImagen = r.conImagen;
        this.cargada = true;
        this.api.arrepentimientosTienda().subscribe({
          next: (items) => { this.arrepentimientos = items; }
        });
      },
      error: (e) => (this.error = mensajeError(e, 'No se pudo cargar la tienda.'))
    });
  }

  estado(): Estado {
    if (this.motivoCierre === 'gestion') return { texto: 'Cerrada por la gestión', clase: 'badge-vencido' };
    if (this.vista === 'cerrada') return { texto: 'Cerrada por el abono', clase: 'badge-vencido' };
    if (this.vista === 'pausada') return { texto: 'Pausada', clase: 'badge-aviso' };
    if (this.vista === 'catalogo') return { texto: 'Activa', clase: '' };
    return { texto: 'Apagada', clase: 'badge-aviso' };
  }

  estadoTramite(estado: string): string {
    if (estado === 'reintegrado') return 'Reintegrado';
    if (estado === 'rechazado') return 'Rechazado';
    return 'Pendiente';
  }

  diasTramite(a: ArrepentimientoTiendaDto): string {
    if (a.diasRestantes == null) return a.dentroDePlazo === false ? 'Fuera de plazo' : '';
    if (a.diasRestantes === 0) return 'Vence hoy';
    return a.diasRestantes === 1 ? 'Queda 1 día' : `Quedan ${a.diasRestantes} días`;
  }

  link(): string {
    return `${location.origin}/tienda/${this.alias}`;
  }

  copiar(): void {
    void navigator.clipboard?.writeText(this.link()).then(() => (this.mensaje = 'Link copiado.'));
  }
}
