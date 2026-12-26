import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, CajaDetalleDto, CajaListaDto, GrupoUnificableDto, VentaDetalleDto, VentaListaDto } from '../servicios/api.service';
import { DialogoService } from '../servicios/dialogo.service';
import { SesionService } from '../servicios/sesion.service';
import { DetalleVentaComponent } from './detalle-venta.component';
import { mensajeError } from '../errores-api';

@Component({
    selector: 'sc-cajas',
    imports: [FormsModule, RouterLink, DetalleVentaComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <div class="topbar">
      <h1>Cajas cerradas</h1>
      <a class="btn" routerLink="/informes">Ir a Informes</a>
    </div>
    <section class="panel" style="margin-bottom:16px">
      <div class="toolbar filtros-cajas" style="padding:12px">
        <input type="text" inputmode="numeric" placeholder="dd/mm/aaaa" [(ngModel)]="desde" />
        <input type="text" inputmode="numeric" placeholder="dd/mm/aaaa" [(ngModel)]="hasta" />
        <select [(ngModel)]="quien">
          <option value="">Quién cerró: todos</option>
          @for (p of personas; track p) {
            <option [value]="p">{{ p }}</option>
          }
        </select>
        <select [(ngModel)]="medio">
          <option value="">Medio: todos</option>
          @for (m of medios; track m) {
            <option [value]="m">{{ m }}</option>
          }
        </select>
        <button class="btn btn-primary" type="button" (click)="buscar()">Buscar</button>
        <span class="meta">{{ total }} cierres</span>
      </div>
      @if (error) {
        <p class="error" style="padding:0 12px 12px">{{ error }}</p>
      }
      @if (unificables.length > 0) {
        <div style="padding:0 12px 12px">
          @for (g of unificables; track trackGrupo(g)) {
            <p class="meta" style="margin:0 0 8px">
              {{ g.idsCierre.length }} cierres · Caja {{ g.nroCaja }} · {{ g.nombreCierre }} · {{ g.dia }}
              <button class="btn btn-primary" type="button" style="margin-left:8px" (click)="unificar(g)">
                Unificar
              </button>
            </p>
          }
        </div>
      }
      @if (!cargando && total === 0 && !error) {
        <p class="meta" style="padding:0 12px 12px">No hay cajas con esos filtros.</p>
      }
      @if (total > 0) {
        <table class="data lista-cierres">
          <thead>
            <tr>
              <th>Puesto</th>
              <th>Fecha</th>
              <th>Quién</th>
              <th class="num">Tickets</th>
              <th class="num">Total</th>
            </tr>
          </thead>
          <tbody>
            @for (c of items; track c.idCierre) {
              <tr class="clickable" (click)="abrir(c.idCierre)">
                <td>{{ c.nroCaja }}</td>
                <td>{{ fechaHora(c.fecha) }}</td>
                <td>{{ c.nombreCierre }}</td>
                <td class="num">{{ c.cantidadVentas }}</td>
                <td class="num">{{ dinero(c.total) }}</td>
              </tr>
            }
          </tbody>
        </table>
        <div class="lista-cierres-movil">
          @for (c of items; track c.idCierre) {
            <button class="ficha-cierre" type="button" (click)="abrir(c.idCierre)">
              <span><span class="eti">Puesto</span>{{ c.nroCaja }}</span>
              <span><span class="eti">Fecha</span>{{ fechaHora(c.fecha) }}</span>
              <span><span class="eti">Quién</span>{{ c.nombreCierre }}</span>
              <span><span class="eti">Tickets</span>{{ c.cantidadVentas }}</span>
              <span><span class="eti">Total</span>{{ dinero(c.total) }}</span>
            </button>
          }
        </div>
      }
    </section>

    @if (detalle) {
      <section class="panel">
        <div class="toolbar" style="padding:12px 12px 0">
          <strong style="font-size:14px">
             Caja {{ detalle.nroCaja }} · {{ detalle.nombreCierre }} · {{ fechaHora(detalle.fecha) }}
          </strong>
          @if (detalle.apertura && totalFondo(detalle.apertura.lineas) > 0) {
            <label class="check" style="margin-left:auto">
              <input type="checkbox" [(ngModel)]="sumarInicio" /> Sumar inicio de caja
            </label>
          }
          <button class="btn" type="button" (click)="cerrarDetalle()">Cerrar detalle</button>
        </div>
        <table class="data">
          <thead>
            <tr>
              <th>{{ detalle.tipoDesglose === 'Usuario' ? 'Usuario' : 'Medio de pago' }}</th>
              <th class="num">Cant. ventas</th>
              <th class="num">Total</th>
            </tr>
          </thead>
          <tbody>
            @for (f of filasDetalle(); track f.metodoPago) {
              <tr>
                <td>{{ f.metodoPago }}</td>
                <td class="num">{{ f.cantidadVentas }}</td>
                <td class="num">{{ dinero(f.total) }}</td>
              </tr>
            }
          </tbody>
        </table>
        @if (detalle.apertura || (detalle.fondoCierre && detalle.fondoCierre.length > 0)) {
          <div class="split" style="padding:12px">
            @if (detalle.apertura; as ap) {
              <div class="panel pad">
                <strong style="font-size:14px">Inicio de caja</strong>
                <p class="meta" style="margin:4px 0 8px">{{ ap.nombreUsuario }} · {{ fechaHora(ap.fecha) }}</p>
                @if (ap.lineas.length === 0) {
                  <p class="meta">Sin monto inicial ($ 0,00)</p>
                } @else {
                  <table class="data">
                    <tbody>
                      @for (l of ap.lineas; track l.idMetodoPago) {
                        <tr>
                          <td>{{ l.descripcionMetodoPago }}</td>
                          <td class="num">{{ dinero(l.importe) }}</td>
                        </tr>
                      }
                      <tr>
                        <td><strong>Total inicial</strong></td>
                        <td class="num"><strong>{{ dinero(totalFondo(ap.lineas)) }}</strong></td>
                      </tr>
                    </tbody>
                  </table>
                }
              </div>
            }
            @if (detalle.fondoCierre && detalle.fondoCierre.length > 0) {
              <div class="panel pad">
                <strong style="font-size:14px">Quedó en caja al cerrar</strong>
                <table class="data" style="margin-top:8px">
                  <tbody>
                    @for (l of detalle.fondoCierre; track l.idMetodoPago) {
                      <tr>
                        <td>{{ l.descripcionMetodoPago }}</td>
                        <td class="num">{{ dinero(l.importe) }}</td>
                      </tr>
                    }
                    <tr>
                      <td><strong>Total que queda</strong></td>
                      <td class="num"><strong>{{ dinero(totalFondo(detalle.fondoCierre)) }}</strong></td>
                    </tr>
                  </tbody>
                </table>
              </div>
            }
          </div>
        }
        <div class="toolbar" style="padding:12px">
          <strong style="font-size:14px">Ventas de esta caja</strong>
        </div>
        @if (ventas.length === 0) {
          <p class="meta" style="padding:0 12px 12px">No hay ventas en este cierre.</p>
        } @else {
          <table class="data tabla-ventas-caja">
            <thead>
              <tr>
                <th>Hora</th>
                <th class="num">Total</th>
                <th>Método</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (v of ventas; track v.idInformeVenta) {
                <tr>
                  <td>{{ hora(v.fecha) }}</td>
                  <td class="num">{{ dinero(v.total) }}</td>
                  <td>{{ v.metodoPago }}@if (v.esTiendaOnline) { <span class="badge">Tienda online</span> }</td>
                  <td><button class="btn" type="button" (click)="verVenta(v.idInformeVenta)">Ver detalles</button></td>
                </tr>
              }
            </tbody>
          </table>
        }
        @if (ventasAnuladas.length > 0) {
          <div class="toolbar" style="padding:12px">
            <strong style="font-size:14px">Ventas anuladas</strong>
          </div>
          <table class="data tabla-ventas-caja">
            <thead>
              <tr>
                <th>Hora</th>
                <th class="num">Total</th>
                <th>Método</th>
                <th>Anuló</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (v of ventasAnuladas; track v.idInformeVenta) {
                <tr>
                  <td>{{ hora(v.fecha) }}</td>
                  <td class="num">{{ dinero(v.total) }}</td>
                  <td>{{ v.metodoPago }} <span class="badge">Venta anulada</span></td>
                  <td>{{ v.usuarioAnulacion || '—' }}</td>
                  <td><button class="btn" type="button" (click)="verVenta(v.idInformeVenta)">Ver detalles</button></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>
    }

    @if (venta) {
      <div class="modal-back show">
        <div class="modal modal-venta-caja">
          <h2 style="margin:0 0 8px;font-size:18px">Venta {{ hora(venta.fecha) }}</h2>
          <p class="meta">
            {{ venta.metodoPago }} · {{ dinero(venta.total) }}
            @if (venta.esTiendaOnline) { · <span class="badge">Tienda online</span> }
          </p>
          <sc-detalle-venta [venta]="venta" [verCosto]="sesion.esDueno()" />
          <div class="row cierre-modal" style="margin-top:12px">
            <button class="btn grow" type="button" (click)="venta = null">Cerrar</button>
          </div>
        </div>
      </div>
    }
  `
})
export class CajasComponent implements OnInit {
  desde = '';
  hasta = '';
  quien = '';
  medio = '';
  personas: string[] = [];
  medios: string[] = [];
  items: CajaListaDto[] = [];
  unificables: GrupoUnificableDto[] = [];
  total = 0;
  sumarInicio = false;
  detalle: CajaDetalleDto | null = null;
  ventas: VentaListaDto[] = [];
  ventasAnuladas: VentaListaDto[] = [];
  venta: VentaDetalleDto | null = null;
  error = '';
  cargando = false;

  constructor(private readonly api: ApiService, readonly sesion: SesionService, private readonly dialogo: DialogoService) {}

  ngOnInit(): void {
    const hoy = hoyYmd();
    this.desde = primerDiaMesYmd();
    this.hasta = hoy;
    this.api.filtrosCajas().subscribe({
      next: (r) => {
        this.personas = r.personas;
        this.medios = r.medios;
      }
    });
    this.buscar();
  }

  trackGrupo(g: GrupoUnificableDto): string {
    return `${g.nroCaja}-${g.nombreCierre}-${g.dia}-${g.idsCierre.join(',')}`;
  }

  dinero(n: number): string {
    return `$ ${Number(n).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
  }

  totalFondo(lineas: { importe: number }[]): number {
    return lineas.reduce((s, l) => s + Number(l.importe || 0), 0);
  }

  fechaCorta(iso: string): string {
    return new Date(iso).toLocaleDateString('es-AR');
  }

  fechaHora(iso: string): string {
    const d = new Date(iso);
    return `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}/${d.getFullYear()} ${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`;
  }

  filasDetalle(): { metodoPago: string; cantidadVentas: number; total: number }[] {
    if (!this.detalle) return [];
    const base = !this.medio
      ? this.detalle.filas
      : this.detalle.filas.filter(
          (f) => f.metodoPago.localeCompare(this.medio, undefined, { sensitivity: 'accent' }) === 0
        );
    const ap = this.detalle.apertura;
    if (!this.sumarInicio || !ap || ap.lineas.length === 0) return base;
    const inicioTotal = this.totalFondo(ap.lineas);
    if (inicioTotal <= 0) return base;

    const esPorMedio = this.detalle.tipoDesglose !== 'Usuario';
    const usadas = new Set<string>();
    const res: { metodoPago: string; cantidadVentas: number; total: number }[] = [];
    for (const f of base) {
      if (f.metodoPago === 'Total') {
        if (esPorMedio && !this.medio) {
          for (const l of ap.lineas) {
            const k = l.descripcionMetodoPago.toLowerCase();
            if (l.importe > 0 && !usadas.has(k)) {
              res.push({ metodoPago: l.descripcionMetodoPago, cantidadVentas: 0, total: l.importe });
            }
          }
        }
        res.push({ ...f, total: f.total + inicioTotal });
      } else {
        const extra = esPorMedio
          ? ap.lineas
              .filter((l) => l.descripcionMetodoPago.localeCompare(f.metodoPago, undefined, { sensitivity: 'accent' }) === 0)
              .reduce((s, l) => s + Number(l.importe || 0), 0)
          : 0;
        if (esPorMedio) usadas.add(f.metodoPago.toLowerCase());
        res.push({ ...f, total: f.total + extra });
      }
    }
    return res;
  }

  buscar(): void {
    this.cargando = true;
    this.error = '';
    const idAbierto = this.detalle?.idCierre;
    const desde = fechaIso(this.desde);
    const hasta = fechaIso(this.hasta);
    if (!desde || !hasta) {
      this.error = 'Las fechas deben tener formato dd/mm/aaaa.';
      this.cargando = false;
      return;
    }
    this.api
      .consultaCajas({
        desde,
        hasta,
        quien: this.quien || undefined,
        medio: this.medio || undefined
      })
      .subscribe({
        next: (r) => {
          this.items = r.items;
          this.total = r.total;
          this.unificables = r.unificables ?? [];
          this.cargando = false;
          if (idAbierto != null && !r.items.some((c) => c.idCierre === idAbierto)) {
            this.cerrarDetalle();
          }
        },
        error: () => {
          this.error = 'No se pudieron cargar las cajas.';
          this.items = [];
          this.total = 0;
          this.unificables = [];
          this.cerrarDetalle();
          this.cargando = false;
        }
      });
  }

  async unificar(g: GrupoUnificableDto): Promise<void> {
    const msg = `¿Unificar ${g.idsCierre.length} cierres de Caja ${g.nroCaja} (${g.nombreCierre}, ${g.dia})?`;
    if (!await this.dialogo.confirmar(msg)) return;
    this.api.unificarCajas(g.idsCierre).subscribe({
      next: (r) => {
        this.error = '';
        this.cerrarDetalle();
        this.buscar();
        this.abrir(r.idCierre);
      },
      error: (err) => (this.error = mensajeError(err, 'No se pudo unificar.'))
    });
  }

  abrir(idCierre: number): void {
    this.api.cierre(idCierre).subscribe({
      next: (d) => {
        this.detalle = d;
        this.venta = null;
        this.cargarVentas(idCierre);
      },
      error: () => (this.error = 'No se pudo abrir el detalle.')
    });
  }

  cargarVentas(idCierre: number): void {
    this.api.ventas({ idCierre, incluirAnuladas: true, tamano: 200 }).subscribe({
      next: (r) => {
        this.ventas = r.items.filter((v) => !v.anulada);
        this.ventasAnuladas = r.items.filter((v) => v.anulada);
      },
      error: () => {
        this.ventas = [];
        this.ventasAnuladas = [];
        this.error = 'No se pudieron cargar las ventas de la caja.';
      }
    });
  }

  verVenta(id: number): void {
    this.api.venta(id).subscribe({
      next: (d) => (this.venta = d),
      error: () => (this.error = 'No se pudo abrir la venta.')
    });
  }

  hora(iso?: string): string {
    if (!iso) return '';
    return new Date(iso).toLocaleTimeString('es-AR', { hour: '2-digit', minute: '2-digit' });
  }

  cerrarDetalle(): void {
    this.detalle = null;
    this.ventas = [];
    this.venta = null;
  }
}

function hoyYmd(): string {
  const d = new Date();
  return dmy(d.getFullYear(), d.getMonth() + 1, d.getDate());
}

function primerDiaMesYmd(): string {
  const d = new Date();
  return dmy(d.getFullYear(), d.getMonth() + 1, 1);
}

function dmy(y: number, m: number, day: number): string {
  return `${String(day).padStart(2, '0')}/${String(m).padStart(2, '0')}/${y}`;
}

function fechaIso(valor: string): string | null {
  const partes = valor.trim().split('/');
  if (partes.length !== 3) return null;
  const [dia, mes, anio] = partes.map(Number);
  const fecha = new Date(anio, mes - 1, dia);
  if (!dia || !mes || !anio || fecha.getFullYear() !== anio || fecha.getMonth() !== mes - 1 || fecha.getDate() !== dia) return null;
  return `${anio}-${String(mes).padStart(2, '0')}-${String(dia).padStart(2, '0')}`;
}
