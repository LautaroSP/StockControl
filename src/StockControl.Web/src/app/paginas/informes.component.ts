import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import {
  ApiService,
  CajaDetalleDto,
  TicketDto,
  VentaDetalleDto,
  VentaListaDto
} from '../servicios/api.service';
import { ColaVentasService } from '../servicios/cola-ventas.service';
import { DialogoService } from '../servicios/dialogo.service';
import { SesionService } from '../servicios/sesion.service';
import { DetalleVentaComponent } from './detalle-venta.component';
import { TicketComponent } from './ticket.component';

@Component({
    selector: 'sc-informes',
    imports: [FormsModule, TicketComponent, DetalleVentaComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <div class="topbar">
      <h1>Informes</h1>
      <div class="row">
        <select [(ngModel)]="desglose">
          <option value="medio">Desglose: medio</option>
          <option value="usuario">Desglose: usuario</option>
        </select>
        <button class="btn btn-primary" type="button" [disabled]="cola.bloqueaCierre()" (click)="cerrarHoy()">Cerrar caja de hoy</button>
        <input type="text" inputmode="numeric" placeholder="dd/mm/aaaa" [(ngModel)]="fechaAnterior" />
        <button class="btn" type="button" [disabled]="cola.bloqueaCierre()" (click)="cerrarAnterior()">Cerrar caja anterior</button>
      </div>
    </div>
    @if (cola.bloqueaCierre()) {
      <p class="error">{{ cola.textoBloqueo() }}</p>
    }
    <div class="kpis">
      <div class="panel kpi">
        <div class="n">{{ dinero(pendientes.total) }}</div>
        <div class="l">Ventas de hoy (sin cerrar) · Caja {{ sesion.nroCaja() }}</div>
      </div>
      <div class="panel kpi">
        <div class="n">{{ pendientes.tickets }}</div>
        <div class="l">Tickets abiertos</div>
      </div>
      <div class="panel kpi">
        <div class="n">{{ sesion.nombre() }}</div>
        <div class="l">{{ sesion.esDueno() ? 'Dueño' : 'Puede cerrar (empleado)' }}</div>
      </div>
    </div>
    @if (error) {
      <p class="error">{{ error }}</p>
    }
    @if (cierre) {
      <section class="panel tabla-scroll" style="margin-bottom:16px">
        <div class="toolbar" style="padding:12px 12px 0">
          <strong style="font-size:14px">Caja {{ cierre.nroCaja }} · cierre {{ cierre.idCierre }} · cerró {{ cierre.nombreCierre }}</strong>
          @if (totalInicioCierre() > 0) {
            <label class="check" style="margin-left:auto">
              <input type="checkbox" [(ngModel)]="sumarInicioCierre" /> Sumar inicio de caja
            </label>
          }
        </div>
        <table class="data">
          <thead>
            <tr>
              <th>Puesto</th>
              <th>{{ cierre.tipoDesglose === 'Usuario' ? 'Usuario' : 'Medio de pago' }}</th>
              <th class="num">Cant. ventas</th>
              <th class="num">Total</th>
            </tr>
          </thead>
          <tbody>
            @for (f of filasCierre(); track f.metodoPago) {
              <tr>
                <td>{{ cierre.nroCaja }}</td>
                <td>{{ f.metodoPago }}</td>
                <td class="num">{{ f.cantidadVentas }}</td>
                <td class="num">{{ dinero(f.total) }}</td>
              </tr>
            }
          </tbody>
        </table>
      </section>
    }
    <section class="panel tabla-scroll" style="margin-bottom:16px">
      <div class="toolbar" style="padding:12px">
        <button type="button" class="colapsar" [attr.aria-expanded]="ventasAbiertas" (click)="ventasAbiertas = !ventasAbiertas">
          <span class="flecha" [class.abierta]="ventasAbiertas">▸</span>
          Ventas
        </button>
        <input type="text" inputmode="numeric" placeholder="dd/mm/aaaa" [(ngModel)]="fecha" (ngModelChange)="cargarVentas()" />
        <select [(ngModel)]="puesto" (ngModelChange)="cargarVentas()">
          <option [ngValue]="0">Todos los puestos</option>
          @for (n of puestos; track n) {
            <option [ngValue]="n">Puesto {{ n }}</option>
          }
        </select>
        <select [(ngModel)]="medio" (ngModelChange)="cargarVentas()">
          <option value="">Todos los medios</option>
          @for (m of mediosFiltro; track m) {
            <option [value]="m">{{ m }}</option>
          }
        </select>
        <label class="check"><input type="checkbox" [(ngModel)]="soloRevisar" (ngModelChange)="cargarVentas()" /> Para revisar</label>
        <span class="meta">{{ totalVentas }} tickets · {{ dinero(sumaVentas) }}</span>
      </div>
      @if (ventasAbiertas) {
        <table class="data">
          <thead>
            <tr>
              <th>Hora</th>
              <th>Puesto</th>
              <th class="num">Total</th>
              <th>Método</th>
              <th>Notas</th>
            </tr>
          </thead>
          <tbody>
            @for (v of ventas; track v.idInformeVenta) {
              <tr class="clickable" (click)="abrir(v.idInformeVenta)">
                <td>{{ hora(v.fecha) }}</td>
                <td>{{ v.nroCaja ? 'Caja ' + v.nroCaja : '—' }}</td>
                <td class="num">{{ dinero(v.total) }}</td>
                <td>{{ v.metodoPago }}</td>
                <td>{{ notas(v) }}</td>
              </tr>
            }
          </tbody>
        </table>
      }
    </section>
    @if (detalle) {
      <div class="modal-back show">
        <div class="modal modal-venta">
          <h2 style="margin:0 0 8px;font-size:18px">Venta {{ hora(detalle.fecha) }}</h2>
           <p class="meta">
             {{ detalle.metodoPago }} · {{ dinero(detalle.total) }}
             @if (detalle.nroCaja) { · Caja {{ detalle.nroCaja }} }
             @if (detalle.esTiendaOnline) { · <span class="badge">Tienda online</span> }
           </p>
           @if (detalle.pagos.length > 0) {
             <p class="meta">{{ pagosTexto(detalle) }}</p>
           }
           @if (detalle.notaRevision) {
             <p class="error">{{ detalle.notaRevision }}</p>
             @if (sesion.puedeConfigurarLocal()) {
               <button class="btn" type="button" (click)="marcarRevisada()">Marcar como revisada</button>
             }
           }
          <sc-detalle-venta [venta]="detalle" [verCosto]="sesion.esDueno()" />
          <div class="row" style="margin-top:12px">
            <button class="btn" type="button" (click)="imprimir()">Reimprimir</button>
            <button class="btn" type="button" (click)="copiar()">Copiar al carrito</button>
            @if (sesion.esDueno()) {
              <button class="btn btn-danger" type="button" [disabled]="!!detalle.idCierre" (click)="anular()">
                Anular
              </button>
            }
            <button class="btn grow" type="button" (click)="detalle = null">Cerrar</button>
          </div>
        </div>
      </div>
    }

    @if (modalCierre) {
      <div class="modal-back show">
        <div class="modal">
          <h2 style="margin:0 0 6px;font-size:18px">Registrar cierre de caja</h2>
          <p class="meta" style="margin:0 0 12px">Indicá cuánta plata queda en caja por medio de pago (podés dejar $ 0). No cambia la ganancia del día.</p>
          @for (bloque of modalCierre.bloques; track bloque.nroCaja) {
            <div class="panel pad" style="margin-bottom:10px">
              <strong style="display:block;margin-bottom:8px">Caja {{ bloque.nroCaja }}</strong>
              @for (l of bloque.lineas; track $index) {
                <div class="row" style="margin-bottom:6px">
                  <select class="grow" [(ngModel)]="l.idMetodoPago">
                    @for (m of mediosPago; track m.id) {
                      <option [ngValue]="m.id">{{ m.descripcion }}</option>
                    }
                  </select>
                  <input style="width:130px;text-align:right" type="text" inputmode="decimal" [ngModel]="l.texto" (ngModelChange)="cambiarImporteCierre(l, $event)" (focus)="seleccionarInput($event)" placeholder="0" />
                  @if (bloque.lineas.length > 1) {
                    <button class="btn" type="button" (click)="quitarLineaCierre(bloque, $index)">×</button>
                  }
                </div>
              }
              <button class="btn" type="button" (click)="agregarLineaCierre(bloque)">+ Agregar medio</button>
            </div>
          }
          @if (errorCierre) {
            <p class="error">{{ errorCierre }}</p>
          }
          <div class="row" style="margin-top:10px">
            <button class="btn btn-primary grow" type="button" [disabled]="cerrandoCaja" (click)="confirmarCierre()">Confirmar cierre</button>
            <button class="btn" type="button" (click)="modalCierre = null">Cancelar</button>
          </div>
        </div>
      </div>
    }

    @if (ticket) {
      <sc-ticket [ticket]="ticket" [nombreLocal]="nombreTicket" [formato]="formatoTicket" />
    }
  `
})
export class InformesComponent implements OnInit {
  fecha = hoyYmd();
  fechaAnterior = hoyYmd();
  medio = '';
  puesto = 0;
  soloRevisar = false;
  puestos: number[] = [];
  desglose: 'medio' | 'usuario' = 'medio';
  ventas: VentaListaDto[] = [];
  totalVentas = 0;
  sumaVentas = 0;
  pendientes = { tickets: 0, total: 0 };
  detalle: VentaDetalleDto | null = null;
  ticket: TicketDto | null = null;
  cierre: CajaDetalleDto | null = null;
  sumarInicioCierre = false;
  error = '';
  ventasAbiertas = true;
  formatoTicket = 'POS-80';
  nombreTicket = '';
  mediosPago: { id: number; descripcion: string }[] = [];
  mediosFiltro: string[] = [];
  modalCierre: { fecha?: string; todas: boolean; bloques: { nroCaja: number; lineas: { idMetodoPago: number; importe: number; texto: string }[] }[] } | null = null;
  cerrandoCaja = false;
  errorCierre = '';

  constructor(
    private readonly api: ApiService,
    private readonly router: Router,
    readonly sesion: SesionService,
    private readonly dialogo: DialogoService,
    readonly cola: ColaVentasService
  ) {}

  ngOnInit(): void {
    this.puesto = this.sesion.nroCaja() || 0;
    this.nombreTicket = this.sesion.nombreLocal();
    this.api.configuracionTicket().subscribe({
      next: (c) => {
        this.formatoTicket = c.formatoTicket || 'POS-80';
        this.nombreTicket = c.nombreLocal || this.nombreTicket;
      }
    });
    this.api.puestos().subscribe({
      next: (r) => {
        this.puestos = Array.from({ length: r.cantidad }, (_, i) => i + 1);
      }
    });
    this.api.mediosPago().subscribe({
      next: (ms) => {
        this.mediosFiltro = ms.map((m) => m.descripcion);
        this.mediosPago = ms.filter((m) => m.activo).map((m) => ({ id: m.id, descripcion: m.descripcion }));
      }
    });
    this.cargarVentas();
    this.cargarPendientes();
  }

  dinero(n: number): string {
    return `$ ${Number(n).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
  }

  hora(iso?: string): string {
    if (!iso) return '';
    return new Date(iso).toLocaleTimeString('es-AR', { hour: '2-digit', minute: '2-digit' });
  }

  notas(v: VentaListaDto): string {
    const bits: string[] = [];
    if (v.esTiendaOnline) bits.push('Tienda online');
    if (v.descuento > 0) bits.push(`Desc. ${v.descuento}%`);
    if ((v.precioCosto || '').toUpperCase() === 'SI') bits.push('Al costo');
    if (v.stockEnConflicto) bits.push('Revisar stock');
    if (v.idCierre) bits.push('Cerrada');
    return bits.join(' · ');
  }

  pagosTexto(v: VentaDetalleDto): string {
    return v.pagos.map((p) => `${p.descripcionMetodoPago}: ${this.dinero(p.importe)}`).join(' · ');
  }

  cargarVentas(): void {
    const dia = fechaIso(this.fecha);
    if (!dia) return;
    this.api.ventas({
      desde: dia,
      hasta: dia,
      medio: this.medio || undefined,
      nroCaja: this.puesto || undefined,
      soloRevisar: this.soloRevisar
    }).subscribe({
      next: (r) => {
        this.ventas = r.items;
        this.totalVentas = r.total;
        this.sumaVentas = r.suma;
        this.error = '';
      },
      error: () => (this.error = 'No se pudieron cargar las ventas.')
    });
  }

  cargarPendientes(): void {
    this.api.cajas().subscribe({
      next: (r) => {
        this.pendientes = r.pendientesHoy;
      },
      error: () => (this.error = 'No se pudieron cargar las cajas.')
    });
  }

  abrir(id: number): void {
    this.api.venta(id).subscribe({
      next: (d) => (this.detalle = d),
      error: () => (this.error = 'No se pudo abrir la venta.')
    });
  }

  marcarRevisada(): void {
    if (!this.detalle) return;
    this.api.marcarVentaRevisada(this.detalle.idInformeVenta).subscribe({
      next: () => {
        this.detalle = null;
        this.cargarVentas();
      },
      error: () => (this.error = 'No se pudo marcar la venta como revisada.')
    });
  }

  async anular(): Promise<void> {
    if (!this.detalle || !this.sesion.esDueno()) return;
    if (!await this.dialogo.confirmar('¿Anular esta venta y devolver stock?')) return;
    this.api.anularVenta(this.detalle.idInformeVenta).subscribe({
      next: () => {
        this.detalle = null;
        this.cargarVentas();
        this.cargarPendientes();
      },
      error: (err) => (this.error = typeof err.error === 'string' ? err.error : 'No se pudo anular.')
    });
  }

  copiar(): void {
    if (!this.detalle) return;
    this.sesion.dejarCarritoPendiente(
      this.detalle.items.map((i) => ({
        idProducto: i.idProducto ?? 0,
        codigo: i.codigo,
        nombre: i.nombre,
        cantidad: i.cantidad,
        precioUnitario: i.precio,
        costo: i.costo ?? 0,
        sector: false,
        generico: i.codigo.toUpperCase().startsWith('GENERIC-')
      }))
    );
    this.detalle = null;
    void this.router.navigateByUrl('/caja');
  }

  imprimir(): void {
    if (!this.detalle?.ticket) return;
    this.ticket = this.detalle.ticket;
    setTimeout(() => {
      try {
        window.print();
      } catch {
        this.error = 'La venta está guardada. No se pudo abrir el diálogo de impresión.';
      }
      this.ticket = null;
    }, 50);
  }

  cerrarHoy(): void {
    this.cerrar(undefined);
  }

  cerrarAnterior(): void {
    const dia = fechaIso(this.fechaAnterior);
    if (!dia) {
      this.error = 'La fecha debe tener formato dd/mm/aaaa.';
      return;
    }
    this.cerrar(dia);
  }

  private cerrar(fecha?: string): void {
    if (this.cola.bloqueaCierre()) {
      this.error = this.cola.textoBloqueo();
      return;
    }
    const cerrar = (todas: boolean, confirmado = false) => this.ejecutarCierre(fecha, todas, confirmado);
    if (!this.sesion.esDueno()) {
      cerrar(false);
      return;
    }
    this.api.cajasAbiertas(fecha).subscribe({
      next: (abiertas) => {
        const otras = abiertas.filter((c) => c.nroCaja !== this.sesion.nroCaja() && c.tickets > 0);
        if (otras.length > 0) {
          const puestos = otras.map((c) => `Caja ${c.nroCaja}`).join(', ');
          void this.dialogo.confirmar(`Hay cajas sin cerrar además de su puesto (${puestos}). ¿Desea cerrarlas?`).then((ok) => {
            if (ok) cerrar(true, true);
            else cerrar(false);
          });
          return;
        }
        cerrar(false);
      },
      error: () => (this.error = 'No se pudieron consultar las cajas abiertas.')
    });
  }

  private async ejecutarCierre(fecha: string | undefined, todas: boolean, _confirmado: boolean): Promise<void> {
    this.errorCierre = '';
    const abrirModal = (puestos: number[]) => {
      const primero = this.mediosPago[0]?.id ?? 0;
      const bloques = puestos.map((nro) => ({
        nroCaja: nro,
        lineas: primero ? [{ idMetodoPago: primero, importe: 0, texto: '0' }] : []
      }));
      this.modalCierre = { fecha, todas, bloques };
    };
    const cargarYMostrar = (puestos: number[]) => {
      if (this.mediosPago.length > 0) {
        abrirModal(puestos);
        return;
      }
      this.api.mediosPago().subscribe({
        next: (ms) => {
          this.mediosPago = ms.filter((m) => m.activo).map((m) => ({ id: m.id, descripcion: m.descripcion }));
          abrirModal(puestos);
        },
        error: () => (this.error = 'No se pudieron cargar los medios de pago.')
      });
    };
    if (todas) {
      this.api.cajasAbiertas(fecha).subscribe({
        next: (abiertas) => {
          const puestos = abiertas.filter((c) => c.tickets > 0).map((c) => c.nroCaja);
          cargarYMostrar(puestos.length > 0 ? puestos : [this.sesion.nroCaja() ?? 1]);
        },
        error: () => (this.error = 'No se pudieron consultar las cajas abiertas.')
      });
    } else {
      cargarYMostrar([this.sesion.nroCaja() ?? 1]);
    }
  }

  seleccionarInput(ev: FocusEvent): void {
    (ev.target as HTMLInputElement)?.select();
  }

  cambiarImporteCierre(l: { importe: number; texto: string }, valor: string): void {
    const limpio = (valor ?? '').replace(/[^0-9,]/g, '');
    const partes = limpio.split(',');
    const entDigits = (partes[0] ?? '').replace(/^0+(?=\d)/, '');
    const entFmt = entDigits.replace(/\B(?=(\d{3})+(?!\d))/g, '.');
    if (partes.length > 1) {
      const dec = partes.slice(1).join('').slice(0, 2);
      l.texto = `${entFmt || '0'},${dec}`;
      l.importe = Number(`${entDigits || '0'}.${dec}`) || 0;
    } else {
      l.texto = entFmt;
      l.importe = Number(entDigits || '0') || 0;
    }
  }

  agregarLineaCierre(bloque: { lineas: { idMetodoPago: number; importe: number; texto: string }[] }): void {
    const usados = new Set(bloque.lineas.map((l) => l.idMetodoPago));
    const libre = this.mediosPago.find((m) => !usados.has(m.id)) ?? this.mediosPago[0];
    if (!libre) return;
    bloque.lineas = [...bloque.lineas, { idMetodoPago: libre.id, importe: 0, texto: '0' }];
  }

  quitarLineaCierre(bloque: { lineas: { idMetodoPago: number; importe: number; texto: string }[] }, i: number): void {
    bloque.lineas = bloque.lineas.filter((_, idx) => idx !== i);
  }

  confirmarCierre(): void {
    if (!this.modalCierre || this.cerrandoCaja) return;
    const { fecha, todas, bloques } = this.modalCierre;
    const fondos = bloques.map((b) => ({
      nroCaja: b.nroCaja,
      lineas: b.lineas
        .filter((l) => l.idMetodoPago > 0)
        .map((l) => ({ idMetodoPago: Number(l.idMetodoPago), importe: Number(l.importe) || 0 }))
    }));
    this.cerrandoCaja = true;
    this.errorCierre = '';
    this.api.cerrarCaja(fecha, this.desglose, todas, fondos).subscribe({
      next: (r) => {
        this.cerrandoCaja = false;
        this.modalCierre = null;
        this.sumarInicioCierre = false;
        this.cierre = {
          idCierre: r.idCierre,
          nroCaja: r.nroCaja,
          fecha: new Date().toISOString(),
          nombreCierre: this.sesion.nombre(),
          tipoDesglose: this.desglose === 'usuario' ? 'Usuario' : 'Medio',
          filas: r.filas
        };
        this.api.cierre(r.idCierre).subscribe({
          next: (det) => {
            if (this.cierre?.idCierre === det.idCierre) this.cierre = det;
          }
        });
        this.cargarVentas();
        this.cargarPendientes();
        this.error = '';
      },
      error: (err) => {
        this.cerrandoCaja = false;
        this.errorCierre = typeof err.error === 'string' ? err.error : 'No se pudo cerrar la caja.';
      }
    });
  }

  totalInicioCierre(): number {
    const lineas = this.cierre?.apertura?.lineas ?? [];
    return lineas.reduce((s, l) => s + Number(l.importe || 0), 0);
  }

  filasCierre(): { metodoPago: string; cantidadVentas: number; total: number }[] {
    if (!this.cierre) return [];
    const base = this.cierre.filas;
    const ap = this.cierre.apertura;
    const inicioTotal = this.totalInicioCierre();
    if (!this.sumarInicioCierre || !ap || inicioTotal <= 0) return base;
    const esPorMedio = this.cierre.tipoDesglose !== 'Usuario';
    const usadas = new Set<string>();
    const res: { metodoPago: string; cantidadVentas: number; total: number }[] = [];
    for (const f of base) {
      if (f.metodoPago === 'Total') {
        if (esPorMedio) {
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
}

function hoyYmd(): string {
  const d = new Date();
  return `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}/${d.getFullYear()}`;
}

function fechaIso(valor: string): string | null {
  const partes = valor.trim().split('/');
  if (partes.length !== 3) return null;
  const [dia, mes, anio] = partes.map(Number);
  const fecha = new Date(anio, mes - 1, dia);
  if (!dia || !mes || !anio || fecha.getFullYear() !== anio || fecha.getMonth() !== mes - 1 || fecha.getDate() !== dia) return null;
  return `${anio}-${String(mes).padStart(2, '0')}-${String(dia).padStart(2, '0')}`;
}

function fechaVisible(iso: string): string {
  const [anio, mes, dia] = iso.split('-');
  return `${dia}/${mes}/${anio}`;
}
