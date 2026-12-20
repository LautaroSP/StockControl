import { Component, DestroyRef, OnInit, effect, untracked, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiService, ArrepentimientoTiendaDto, EstadoPedidoTienda, MetodoPagoDto, PedidoPanelDto, PedidoPanelListaDto, ResolverArrepentimientoDto } from '../servicios/api.service';
import { AvisosService } from '../servicios/avisos.service';
import { DialogoService } from '../servicios/dialogo.service';
import { SesionService } from '../servicios/sesion.service';
import { PreferenciasAvisosComponent } from './preferencias-avisos.component';
import { IconoComponent } from '../icono.component';

const ESTADOS: Record<EstadoPedidoTienda, { texto: string; clase: string }> = {
  nuevo: { texto: 'Nuevo', clase: 'badge badge-aviso' },
  preparando: { texto: 'Preparando', clase: 'badge' },
  listo: { texto: 'Listo para retirar', clase: 'badge' },
  entregado: { texto: 'Entregado', clase: 'badge' },
  cancelado: { texto: 'Cancelado', clase: 'badge badge-vencido' }
};

@Component({
    selector: 'sc-panel-pedidos',
    imports: [FormsModule, PreferenciasAvisosComponent, IconoComponent],
    template: `
    <div class="topbar">
      <h1>Pedidos de la tienda</h1>
      <select [(ngModel)]="filtro" (ngModelChange)="cargar(1)" aria-label="Estado">
        <option value="activos">Abiertos</option>
        <option value="nuevo">Nuevos</option>
        <option value="preparando">Preparando</option>
        <option value="listo">Listos</option>
        <option value="entregado">Entregados</option>
        <option value="cancelado">Cancelados</option>
        <option value="todos">Todos</option>
      </select>
    </div>
    @if (error) { <p class="error">{{ error }}</p> }
    @if (mensaje) { <p class="ok">{{ mensaje }}</p> }
    <sc-preferencias-avisos />

    @if (detalle; as d) {
      <section class="panel pad detalle-pedido">
        <div class="row">
          <h2 class="grow">Pedido N° {{ d.numero }} <span [class]="estado(d.estado).clase">{{ d.modalidad === 'envio' && d.estado === 'listo' ? 'Listo para enviar' : estado(d.estado).texto }}</span></h2>
          <button class="btn" type="button" (click)="cerrar()">Cerrar</button>
        </div>
        <p class="meta">
          Hecho el {{ fecha(d.creado) }}
          @if (d.entregado) { · entregado el {{ fecha(d.entregado) }}, la venta entró en la caja }
          @if (d.cancelado) { · cancelado el {{ fecha(d.cancelado) }} }
        </p>
        <p>
          <strong>{{ d.nombre }}</strong> · {{ d.telefonoVisible }} ·
          <a [href]="'mailto:' + d.email">{{ d.email }}</a>
        </p>
        @if (d.modalidad === 'envio') {
          <p><strong>Envío a {{ d.direccionEnvio }}.</strong>
            @if (d.distanciaKm !== null) { {{ d.distanciaKm }} km {{ origen(d.origenDistancia) }}. }
            Envío {{ dinero(d.envio) }}.
          </p>
        } @else {
          <p><strong>Retiro en el local.</strong></p>
        }
        <div class="tabla-scroll">
          <table class="data">
            <thead><tr><th>Producto</th><th class="num">Cant</th><th class="num">Precio</th><th class="num">Subt</th></tr></thead>
            <tbody>
              @for (l of d.lineas; track l.id) {
                <tr>
                  <td>{{ l.nombre }}@if (l.talle) { <span class="meta">· {{ l.talle }}</span> } <span class="meta">{{ l.codigo }}</span></td>
                  <td class="num">{{ l.cantidad }}</td>
                  <td class="num">{{ dinero(l.precioUnitario) }}</td>
                  <td class="num">{{ dinero(l.subTotal) }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        @switch (d.estadoPago) {
          @case ('pagado') {
            <p>
              <strong>Total {{ dinero(d.total) }} · {{ esTransferencia(d) ? 'transferencia confirmada' : 'pagado con Mercado Pago' }}</strong>
              @if (d.gestion > 0) {
                <span class="meta">· gestión {{ dinero(d.gestion) }} {{ d.gestionACargoComprador ? 'a cargo del comprador' : 'incluida' }},
                  {{ esTransferencia(d) ? 'se suma al próximo abono' : 'la separa Mercado Pago' }}</span>
              }
            </p>
          }
          @case ('pendiente') {
            <p><strong>Total {{ dinero(d.total) }}</strong>
              @if (d.estado === 'cancelado') {
                <span class="meta">· {{ esTransferencia(d) ? 'la transferencia no se confirmó a tiempo' : 'no se pagó a tiempo' }}</span>
              } @else if (esTransferencia(d)) {
                <span class="meta">· a confirmar transferencia. Confirmala cuando veas la plata en la cuenta; no lo prepares todavía.
                  @if (d.vencePago) { Vence el {{ fecha(d.vencePago) }}. }</span>
              } @else {
                <span class="meta">· esperando el pago de Mercado Pago. No lo prepares todavía.</span>
              }
            </p>
          }
          @case ('reembolsado') {
            <p><strong>Total {{ dinero(d.total) }}</strong>
              <span class="meta">· {{ esTransferencia(d) ? 'el local devolvió la transferencia' : 'el pago se devolvió por Mercado Pago' }}</span>
            </p>
          }
          @default {
            <p><strong>Total {{ dinero(d.total) }}</strong>
              <span class="meta">· {{ d.modalidad === 'envio' ? 'se envía a la dirección, paga al recibir' : 'retira en el local, paga al retirar' }}</span>
            </p>
          }
        }
        @if (tramite; as t) {
          <div class="aviso-abono">
            <p>
              <strong>Arrepentimiento {{ t.codigo }}</strong>
              · {{ diasTramite(t) }}
            </p>
            <div class="row">
              <button class="btn btn-primary" type="button" [disabled]="trabajando" (click)="reintegrarTramite(t)">Reintegrar</button>
              <button class="btn btn-danger" type="button" [disabled]="trabajando" (click)="rechazarTramite(t)">Rechazar</button>
            </div>
          </div>
        }
        <div class="row acciones-pedido">
          @if (d.esperaPago && esTransferencia(d) && d.estado === 'nuevo' && puedeConfirmar()) {
            <button class="btn btn-primary" type="button" [disabled]="trabajando" (click)="confirmarTransferencia(d)">Confirmar transferencia</button>
          }
          @if (d.siguientes.includes('preparando')) {
            <button class="btn" type="button" [disabled]="trabajando" (click)="avanzar(d, 'preparando')">Preparando</button>
          }
          @if (d.siguientes.includes('listo')) {
            <button class="btn" type="button" [disabled]="trabajando" (click)="marcarListo(d)">{{ d.modalidad === 'envio' ? 'Listo para enviar' : 'Listo para retirar' }}</button>
          }
          @if (d.siguientes.includes('entregado')) {
            @if (d.estadoPago === 'pagado' && !esTransferencia(d)) {
              <button class="btn btn-primary" type="button" [disabled]="trabajando" (click)="entregar(d)">Entregar</button>
            } @else {
              <select [(ngModel)]="idMedio" aria-label="Medio de pago">
                @for (m of medios; track m.id) { <option [ngValue]="m.id">{{ m.descripcion }}</option> }
              </select>
              <button class="btn btn-primary" type="button" [disabled]="trabajando || !idMedio" (click)="entregar(d)">
                {{ d.estadoPago === 'pagado' ? 'Entregar' : 'Entregar y cobrar' }}
              </button>
            }
          }
          @if (d.siguientes.includes('cancelado')) {
            @if (d.estadoPago === 'pagado' && esTransferencia(d)) {
              @if (puedeConfirmar()) {
                <button class="btn btn-danger" type="button" [disabled]="trabajando" (click)="devolverTransferencia(d)">Cancelar (ya devolví la transferencia)</button>
              }
            } @else if (d.estadoPago === 'pagado') {
              <button class="btn btn-danger" type="button" [disabled]="trabajando" (click)="reembolsar(d)">Cancelar y devolver el pago</button>
            } @else {
              <button class="btn btn-danger" type="button" [disabled]="trabajando" (click)="cancelar(d)">Cancelar</button>
            }
          }
          @if (d.telefono) {
            <a class="btn" [href]="whatsApp(d)" target="_blank" rel="noopener noreferrer"><sc-icono nombre="whatsapp" /> Escribir al comprador</a>
          }
          @if (d.estado !== 'entregado' && d.estado !== 'cancelado') {
            <label class="field aviso-tiempo">
              Listo en
              <input type="number" min="1" max="999" step="1" [(ngModel)]="minutosAviso" aria-label="Minutos estimados" />
              min
            </label>
            <button class="btn" type="button" [disabled]="trabajando" (click)="avisarTiempo(d)">
              <sc-icono nombre="whatsapp" /> Avisar en {{ minutosAviso || 'X' }} min
            </button>
          }
        </div>
      </section>
    }

    <section class="panel tabla-scroll">
      <table class="data">
        <thead><tr><th>N°</th><th>Fecha</th><th>Comprador</th><th class="num">Productos</th><th class="num">Total</th><th>Estado</th><th></th></tr></thead>
        <tbody>
          @for (p of pedidos; track p.id) {
            <tr class="clickable" [class.selected]="detalle?.id === p.id" (click)="abrir(p.id)">
              <td class="num">{{ p.numero }}</td>
              <td>{{ fecha(p.creado) }}</td>
              <td>{{ p.nombre }}</td>
              <td class="num">{{ p.productos }}</td>
              <td class="num">{{ dinero(p.total) }}</td>
              <td>
                <span [class]="estado(p.estado).clase">{{ p.modalidad === 'envio' && p.estado === 'listo' ? 'Listo para enviar' : estado(p.estado).texto }}</span>
                @if (p.modalidad === 'envio') { <span class="badge">Envío</span> }
                @if (p.estadoPago === 'pendiente' && p.estado === 'nuevo') {
                  <span class="badge badge-vencido">{{ p.medioPago === 'transferencia' ? 'A confirmar transferencia' : 'Esperando pago' }}</span>
                }
                @if (p.estadoPago === 'pagado') { <span class="badge">Pagado</span> }
              </td>
              <td class="num"><button class="btn" type="button">Ver</button></td>
            </tr>
          } @empty {
            <tr><td colspan="7" class="meta">No hay pedidos.</td></tr>
          }
        </tbody>
      </table>
      <div class="row pad">
        <span class="meta grow">{{ total }} {{ total === 1 ? 'pedido' : 'pedidos' }}</span>
        @if (total > tamano) {
          <button class="btn" type="button" [disabled]="pagina === 1" (click)="cargar(pagina - 1)">Anterior</button>
          <span class="meta">Página {{ pagina }}</span>
          <button class="btn" type="button" [disabled]="pagina * tamano >= total" (click)="cargar(pagina + 1)">Siguiente</button>
        }
      </div>
    </section>
  `,
    changeDetection: ChangeDetectionStrategy.Eager,
    styles: `
    .detalle-pedido { margin-bottom: 16px; }
    .detalle-pedido h2 { margin: 0; font-size: 18px; }
    .detalle-pedido h2 span { margin-left: 8px; vertical-align: middle; }
    .acciones-pedido { flex-wrap: wrap; align-items: center; }
    .aviso-tiempo { display: inline-flex; align-items: center; gap: 6px; margin: 0; font-size: 14px; }
    .aviso-tiempo input { width: 72px; }
  `
})
export class PanelPedidosComponent implements OnInit {
  pedidos: PedidoPanelListaDto[] = [];
  total = 0;
  pagina = 1;
  tamano = 50;
  filtro = 'activos';
  detalle: PedidoPanelDto | null = null;
  tramite: ArrepentimientoTiendaDto | null = null;
  medios: MetodoPagoDto[] = [];
  idMedio = 0;
  /** Default del local. Precarga el campo del aviso si es mayor a 0. */
  minutosPreparacion = 0;
  minutosAviso: number | null = null;
  trabajando = false;
  error = '';
  mensaje = '';

  constructor(
    private readonly api: ApiService,
    private readonly avisos: AvisosService,
    private readonly sesion: SesionService,
    private readonly dialogo: DialogoService,
    private readonly ruta: ActivatedRoute,
    private readonly destruir: DestroyRef
  ) {
    effect(() => {
      this.avisos.ultimo();
      untracked(() => this.cargar(this.pagina));
    });
  }

  ngOnInit(): void {
    this.api.mediosPago().subscribe({
      next: (r) => {
        this.medios = r.filter((m) => m.activo && (!m.integracion || m.integracion === 'manual'));
        this.idMedio = this.medios[0]?.id ?? 0;
      }
    });
    this.ruta.queryParamMap.pipe(takeUntilDestroyed(this.destruir)).subscribe((q) => {
      const id = Number(q.get('id'));
      if (id > 0) this.abrir(id);
    });
  }

  cargar(pagina: number): void {
    this.api.pedidosPanel(this.filtro, pagina).subscribe({
      next: (r) => {
        this.pedidos = r.items;
        this.total = r.total;
        this.pagina = r.pagina;
        this.tamano = r.tamano;
        this.minutosPreparacion = r.minutosPreparacion ?? 0;
        if (this.detalle && this.minutosAviso == null && this.minutosPreparacion > 0) {
          this.minutosAviso = this.minutosPreparacion;
        }
      },
      error: (e) => (this.error = e.status === 403 ? 'No tenés permiso para ver los pedidos de la tienda.' : 'No se pudieron cargar los pedidos.')
    });
  }

  cerrar(): void {
    this.detalle = null;
    this.tramite = null;
  }

  abrir(id: number): void {
    this.mensaje = '';
    this.error = '';
    this.tramite = null;
    this.minutosAviso = this.minutosPreparacion > 0 ? this.minutosPreparacion : null;
    this.api.pedidoPanel(id).subscribe({
      next: (d) => {
        this.detalle = d;
        if (this.esTransferencia(d)) this.idMedio = this.medios.find((m) => /transf/i.test(m.descripcion))?.id ?? this.idMedio;
        this.buscarTramite(d.id);
      },
      error: () => (this.error = 'No se pudo abrir el pedido.')
    });
  }

  /** Solo arma wa.me. No cambia el estado ni guarda los minutos. */
  avisarTiempo(d: PedidoPanelDto): void {
    this.error = '';
    this.mensaje = '';
    const minutos = Number(this.minutosAviso);
    if (!Number.isInteger(minutos) || minutos < 1 || minutos > 999) {
      this.error = 'Poné un tiempo de 1 a 999 minutos.';
      return;
    }
    if (!d.telefono) {
      this.error = 'El comprador no dejó WhatsApp.';
      return;
    }
    const texto = this.textoAvisoTiempo(d, minutos);
    window.open(`https://wa.me/${d.telefono}?text=${encodeURIComponent(texto)}`, '_blank', 'noopener,noreferrer');
    this.mensaje = `WhatsApp abierto: aviso de ${minutos} min al comprador.`;
  }

  private textoAvisoTiempo(d: PedidoPanelDto, minutos: number): string {
    const local = this.sesion.nombreLocal();
    const para = d.modalidad === 'envio' ? 'enviar' : 'retirar';
    return `Hola ${d.nombre}, tu pedido N° ${d.numero} de ${local} va a estar listo para ${para} en aprox. ${minutos} minutos.`;
  }

  diasTramite(t: ArrepentimientoTiendaDto): string {
    if (t.diasRestantes == null) return t.dentroDePlazo === false ? 'Fuera de plazo' : 'Pendiente';
    if (t.diasRestantes === 0) return 'Vence hoy';
    return t.diasRestantes === 1 ? 'Queda 1 día' : `Quedan ${t.diasRestantes} días`;
  }

  async reintegrarTramite(t: ArrepentimientoTiendaDto): Promise<void> {
    const nota = await this.dialogo.pedir('Nota del reintegro');
    if (nota === null) return;
    this.resolverTramite(t.codigo, { accion: 'reintegrar', nota: nota.trim() });
  }

  async rechazarTramite(t: ArrepentimientoTiendaDto): Promise<void> {
    const motivo = await this.dialogo.pedir('Motivo del rechazo');
    if (!motivo?.trim()) return;
    this.resolverTramite(t.codigo, { accion: 'rechazar', motivo: motivo.trim() });
  }

  esTransferencia(d: PedidoPanelDto): boolean {
    return d.medioPago === 'transferencia';
  }

  puedeConfirmar(): boolean {
    return this.sesion.puedeConfigurarLocal();
  }

  async confirmarTransferencia(d: PedidoPanelDto): Promise<void> {
    const texto = `¿Ya ves los ${this.dinero(d.total)} del pedido N° ${d.numero} en la cuenta? Al confirmar, el pedido queda pagado.`;
    if (!(await this.dialogo.confirmar(texto, 'Confirmar transferencia', 'Volver'))) return;
    this.ejecutar(this.api.confirmarTransferenciaPanel(d.id), `Pedido N° ${d.numero}: transferencia confirmada. Ya lo podés preparar.`);
  }

  async devolverTransferencia(d: PedidoPanelDto): Promise<void> {
    const texto = `¿Cancelar el pedido N° ${d.numero}? Devolvele antes los ${this.dinero(d.total)} al comprador: el sistema no mueve la plata.`;
    if (!(await this.dialogo.confirmar(texto, 'Ya la devolví, cancelar', 'Volver'))) return;
    this.ejecutar(this.api.devolverTransferenciaPanel(d.id), `Pedido N° ${d.numero} cancelado. Se libera el stock reservado.`);
  }

  avanzar(d: PedidoPanelDto, estado: EstadoPedidoTienda): void {
    this.ejecutar(this.api.avanzarPedidoPanel(d.id, estado), `Pedido N° ${d.numero}: ${this.estado(estado).texto.toLowerCase()}.`);
  }

  /** Marca listo y, si hay WhatsApp, ofrece avisar al comprador con wa.me. */
  async marcarListo(d: PedidoPanelDto): Promise<void> {
    const etiqueta = d.modalidad === 'envio' ? 'listo para enviar' : 'listo para retirar';
    if (!d.telefono) {
      this.ejecutar(this.api.avanzarPedidoPanel(d.id, 'listo'), `Pedido N° ${d.numero}: ${etiqueta}. El comprador no dejó WhatsApp.`);
      return;
    }
    const eleccion = await this.dialogo.elegir(
      `¿Marcar el pedido N° ${d.numero} como ${etiqueta}? Podés avisar a ${d.nombre} (${d.telefonoVisible}) por WhatsApp.`,
      'Listo y avisar',
      'Solo marcar listo',
      'Volver'
    );
    if (eleccion === null) return;
    this.ejecutar(
      this.api.avanzarPedidoPanel(d.id, 'listo'),
      `Pedido N° ${d.numero}: ${etiqueta}.`,
      eleccion === 'aceptar' ? (actualizado) => window.open(this.whatsApp(actualizado), '_blank', 'noopener,noreferrer') : undefined
    );
  }

  entregar(d: PedidoPanelDto): void {
    this.ejecutar(this.api.entregarPedidoPanel(d.id, this.idMedio), `Pedido N° ${d.numero} entregado. La venta entró en la caja.`);
  }

  async reembolsar(d: PedidoPanelDto): Promise<void> {
    const texto = `¿Cancelar el pedido N° ${d.numero} y devolver ${this.dinero(d.total)} por Mercado Pago? La cuenta del local necesita saldo para la devolución.`;
    if (!(await this.dialogo.confirmar(texto, 'Cancelar y devolver', 'Volver'))) return;
    this.ejecutar(this.api.reembolsarPedidoPanel(d.id), `Pedido N° ${d.numero} cancelado. Mercado Pago devuelve el pago al comprador.`);
  }

  async cancelar(d: PedidoPanelDto): Promise<void> {
    if (!(await this.dialogo.confirmar(`¿Cancelar el pedido N° ${d.numero}? Se libera el stock reservado.`, 'Cancelar pedido', 'Volver'))) return;
    this.ejecutar(this.api.cancelarPedidoPanel(d.id), `Pedido N° ${d.numero} cancelado.`);
  }

  whatsApp(d: PedidoPanelDto): string {
    const local = this.sesion.nombreLocal();
    const texto = d.estado === 'listo'
      ? d.modalidad === 'envio'
        ? `Hola ${d.nombre}, tu pedido N° ${d.numero} de ${local} ya está listo. Te lo enviamos a ${d.direccionEnvio}.`
        : `Hola ${d.nombre}, tu pedido N° ${d.numero} de ${local} ya está listo para retirar.`
      : `Hola ${d.nombre}, te escribimos de ${local} por tu pedido N° ${d.numero}.`;
    return `https://wa.me/${d.telefono}?text=${encodeURIComponent(texto)}`;
  }

  origen(valor: string): string {
    return valor === 'recorrido' ? 'por recorrido' : 'en línea recta';
  }

  estado(estado: EstadoPedidoTienda): { texto: string; clase: string } {
    return ESTADOS[estado] ?? { texto: estado, clase: 'badge' };
  }

  fecha(f: string): string {
    return new Date(f).toLocaleString('es-AR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' });
  }

  dinero(n: number): string {
    return `$ ${Number(n).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
  }

  private buscarTramite(idPedido: number): void {
    this.api.arrepentimientosTienda().subscribe({
      next: (items) => {
        if (this.detalle?.id !== idPedido) return;
        this.tramite = items.find((a) => a.estado === 'pendiente' && a.idPedidoTienda === idPedido) ?? null;
      }
    });
  }

  private resolverTramite(codigo: string, body: ResolverArrepentimientoDto): void {
    const id = this.detalle?.id;
    this.trabajando = true;
    this.error = '';
    this.mensaje = '';
    this.api.resolverArrepentimientoTienda(codigo, body).subscribe({
      next: (r) => {
        this.trabajando = false;
        this.mensaje = r.estado === 'reintegrado' ? `Trámite ${codigo} reintegrado.` : `Trámite ${codigo} rechazado.`;
        this.tramite = null;
        if (id) {
          this.api.pedidoPanel(id).subscribe({
            next: (d) => {
              this.detalle = d;
              this.buscarTramite(d.id);
            }
          });
        }
        this.cargar(this.pagina);
      },
      error: (e) => {
        this.trabajando = false;
        this.error = typeof e.error === 'string' ? e.error : 'No se pudo resolver el arrepentimiento.';
      }
    });
  }

  private ejecutar(accion: ReturnType<ApiService['pedidoPanel']>, ok: string, despues?: (d: PedidoPanelDto) => void): void {
    this.trabajando = true;
    this.error = '';
    this.mensaje = '';
    accion.subscribe({
      next: (d) => {
        this.trabajando = false;
        this.detalle = d;
        this.mensaje = ok;
        this.cargar(this.pagina);
        despues?.(d);
      },
      error: (e) => {
        this.trabajando = false;
        this.error = typeof e.error === 'string' ? e.error : 'No se pudo cambiar el pedido.';
      }
    });
  }
}
