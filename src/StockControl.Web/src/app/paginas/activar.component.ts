import { DatePipe } from '@angular/common';
import { Component, OnDestroy, OnInit, signal, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { toDataURL } from 'qrcode';
import { AbonoDto, ApiService, PagoAbonoDto } from '../servicios/api.service';
import { DialogoService } from '../servicios/dialogo.service';
import { SesionService } from '../servicios/sesion.service';
import { mensajeError } from '../errores-api';

const INTERVALO_MS = 3000;
const MAX_CONSULTAS = 40;

@Component({
    selector: 'sc-activar',
    imports: [DatePipe, FormsModule, RouterLink],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <div class="topbar">
      <div>
        <h1>Abono del local</h1>
        <p class="meta">{{ sesion.nombreLocal() }}</p>
      </div>
    </div>

    @if (abono(); as a) {
      <section class="panel pad" style="margin-bottom:14px">
        <p style="margin:0">
          <strong>{{ etiqueta(a) }}</strong>
          @if (a.vence) {
            · vence el {{ a.vence | date: 'dd/MM/yyyy HH:mm' }}
          }
        </p>
        @if (a.enGracia && a.limite) {
          <p class="error">No pudimos cobrar el débito. La caja se bloquea el {{ a.limite | date: 'dd/MM HH:mm' }}.</p>
        }
        @if (aviso()) {
          <p class="ok">{{ aviso() }}</p>
        }
        @if (consultando()) {
          <p class="meta">Esperando la confirmación de Mercado Pago…</p>
        }
      </section>

      <div class="activar-grid">
        <section class="panel pad">
          <h2>Pagar este mes</h2>
          @if (a.debito === 'activa') {
            <p>El débito automático cobra este mes. Cancelalo para pagar a mano.</p>
          } @else {
            <p class="meta">Con dinero en cuenta, QR, tarjeta o efectivo.</p>
            @if (a.opciones?.length) {
              <div class="planes-elegir">
                @for (o of a.opciones; track o.id) {
                  <label class="panel pad plan-opcion">
                    <input type="radio" name="plan" [value]="o.id" [(ngModel)]="idPlan" />
                    <strong>{{ o.nombre }}</strong>
                    <span>$ {{ pesos(o.precio) }}{{ o.porMes ? ' este mes' : '' }}</span>
                    <span class="meta">{{ o.bajada }}</span>
                  </label>
                }
              </div>
            }
            <button class="btn btn-primary" type="button" (click)="pagar()" [disabled]="ocupado()">Pagar con Mercado Pago</button>
            @if (qr()) {
              <div class="activar-qr">
                <img [src]="qr()" alt="QR para pagar con Mercado Pago" width="220" height="220" />
                <p class="meta">Escaneá con el celular o pagá desde esta compu.</p>
                <a class="btn btn-primary" [href]="urlPago()" target="_blank" rel="noopener">Abrir Mercado Pago</a>
              </div>
            }
          }
        </section>

        <section class="panel pad">
          <h2>Débito automático</h2>
          @switch (a.debito) {
            @case ('activa') {
              <p>Débito automático activo: se cobra solo cada mes con tu tarjeta.</p>
              <button class="btn" type="button" (click)="cancelarDebito()" [disabled]="ocupado()">Cancelar débito</button>
            }
            @case ('pendiente') {
              <p>Esperando que autorices en Mercado Pago.</p>
              <button class="btn" type="button" (click)="activarDebito()" [disabled]="ocupado()">Volver a abrir la autorización</button>
            }
            @default {
              @if (a.debito === 'pausada') {
                <p class="error">Mercado Pago pausó el débito: revisá la tarjeta o pagá este mes.</p>
              }
              <p class="meta">Autorizás una vez con tarjeta y Mercado Pago cobra $ {{ pesos(a.precioDebito) }} cada mes.</p>
              @if (a.precioIntroductorio) {
                <p class="meta">Ese importe es el de lanzamiento. Cuando se terminan esos meses, hay que autorizar de nuevo el precio de después.</p>
              }
              <label class="field">
                Mail de tu cuenta de Mercado Pago
                <input class="wide" type="email" name="mailPagador" [(ngModel)]="mailPagador" maxlength="200" />
              </label>
              <button class="btn btn-primary" type="button" (click)="activarDebito()" [disabled]="ocupado()">Activar débito automático</button>
            }
          }
        </section>
      </div>

      @if (a.ventasWhatsApp) {
        <section class="panel pad" style="margin-top:14px">
          <h2>Transferencia directa</h2>
          <p class="meta">
            También podés pagar el abono por transferencia bancaria directa. Escribinos por WhatsApp
            @if (telefonoVentas(a.ventasWhatsApp); as tel) { al <strong>{{ tel }}</strong> }
            para pedir los datos y acreditar el pago.
          </p>
          <a class="btn" [href]="a.ventasWhatsApp" target="_blank" rel="noopener noreferrer">Coordinar transferencia por WhatsApp</a>
        </section>
      }

      @if (a.gestionPendiente > 0) {
        <section class="panel pad" style="margin-top:14px">
          <h2>Gestión de la tienda</h2>
          <p>{{ a.gestionPedidos }} {{ a.gestionPedidos === 1 ? 'pedido' : 'pedidos' }} · $ {{ pesos(a.gestionPendiente) }}</p>
          <p class="meta">Es un pago aparte del mes y no cambia el vencimiento.
            @if (a.gestionLimite) {
              Si no la pagás antes del {{ a.gestionLimite | date: 'dd/MM' }} a las {{ a.gestionLimite | date: 'HH:mm' }}, se cierra la tienda online. La caja sigue abierta.
            }
          </p>
          <button class="btn btn-primary" type="button" (click)="pagarGestion()" [disabled]="ocupado()">Pagar gestión de {{ a.gestionPedidos }} {{ a.gestionPedidos === 1 ? 'pedido' : 'pedidos' }}</button>
          @if (qrGestion()) {
            <div class="activar-qr">
              <img [src]="qrGestion()" alt="QR para pagar la gestión con Mercado Pago" width="220" height="220" />
              <p class="meta">Escaneá con el celular o pagá desde esta compu.</p>
              <a class="btn btn-primary" [href]="urlGestion()" target="_blank" rel="noopener">Abrir Mercado Pago</a>
            </div>
          }
        </section>
      }

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }
      @if (a.descuentoPendiente; as d) {
        <section class="panel pad" style="margin-top:14px">
          <p>Tenés un descuento de {{ d.porcentaje }} % en el próximo abono por el corte del {{ d.inicio | date: 'dd/MM' }} al {{ d.fin | date: 'dd/MM' }}.</p>
          @if (d.descripcion) { <p class="meta">{{ d.descripcion }}</p> }
        </section>
      }
      @if (a.precioPactado != null) {
        <section class="panel pad" style="margin-top:14px">
          <p>Hasta el vencimiento pagás $ {{ pesos(a.precioPactado) }}; después, el precio nuevo.</p>
        </section>
      }
      <section class="panel pad" style="margin-top:14px">
        <h2>Pagos</h2>
        @if (pagos().length === 0) {
          <p class="meta">Todavía no hay pagos acreditados.</p>
        } @else {
          <ul>
            @for (p of pagos(); track p.id) {
              <li>
                {{ p.fechaAcreditacion | date: 'dd/MM/yyyy' }}
                · $ {{ pesos(p.importe) }}
                · descuento $ {{ pesos(p.descuento) }}
                · <a [routerLink]="['/abono/constancia', p.id]">Constancia</a>
              </li>
            }
          </ul>
        }
      </section>
      <section class="panel pad" style="margin-top:14px">
        <h2>Baja del abono</h2>
        @if (a.renueva) {
          <p>El mes ya pagado sigue hasta el vencimiento. Después este local no se renueva solo.</p>
          <button class="btn" type="button" (click)="darDeBaja()" [disabled]="ocupado()">Dar de baja</button>
        } @else {
          <p>Este local no se renueva. Un pago nuevo vuelve a activar el mes.</p>
        }
      </section>
      <p class="meta" style="margin-top:14px">
        ¿No tenés Mercado Pago?
        <a routerLink="/contacto">Contactá a ventas</a>
        · <a routerLink="/terminos">Términos</a>
        · <a routerLink="/arrepentimiento" [queryParams]="sesion.idLocal() ? { local: sesion.idLocal() } : {}">Arrepentimiento</a>
      </p>
    }
  `
})
export class ActivarComponent implements OnInit, OnDestroy {
  readonly abono = signal<AbonoDto | null>(null);
  readonly qr = signal('');
  readonly urlPago = signal('');
  readonly qrGestion = signal('');
  readonly urlGestion = signal('');
  readonly aviso = signal('');
  readonly error = signal('');
  readonly ocupado = signal(false);
  readonly consultando = signal(false);
  readonly pagos = signal<PagoAbonoDto[]>([]);
  mailPagador = '';
  idPlan = 0;
  private temporizador?: ReturnType<typeof setInterval>;

  constructor(
    private readonly api: ApiService,
    readonly sesion: SesionService,
    private readonly ruta: ActivatedRoute,
    private readonly dialogo: DialogoService
  ) {}

  ngOnInit(): void {
    const vuelta = this.ruta.snapshot.queryParamMap;
    const volvioDeMp = vuelta.get('status') === 'approved' || vuelta.has('preapproval_id');
    this.api.abonoActual().subscribe({
      next: (a) => {
        this.mostrar(a);
        this.mailPagador = a.email;
        if (volvioDeMp || a.pagoPendiente || a.pagoGestionPendiente || a.debito === 'pendiente') this.esperar(a);
      },
      error: () => this.error.set('No se pudo cargar el abono.')
    });
  }

  ngOnDestroy(): void {
    this.dejarDeEsperar();
  }

  pagar(): void {
    if (this.abono()?.debito === 'activa') return;
    this.iniciar(this.api.pagarAbono(this.idPlan), async (url) => {
      this.urlPago.set(url);
      this.qr.set(await toDataURL(url, { width: 220, margin: 2 }));
    });
  }

  pagarGestion(): void {
    this.error.set('');
    this.ocupado.set(true);
    this.api.pagarGestion().subscribe({
      next: async (r) => {
        this.ocupado.set(false);
        this.urlGestion.set(r.urlPago);
        this.qrGestion.set(await toDataURL(r.urlPago, { width: 220, margin: 2 }));
        const a = this.abono();
        if (a) this.esperar(a);
      },
      error: (err) => this.fallo(err)
    });
  }

  activarDebito(): void {
    if (!this.mailPagador.trim()) {
      this.error.set('Ingresá el mail de tu cuenta de Mercado Pago.');
      return;
    }
    this.iniciar(this.api.activarDebito(this.mailPagador.trim()), async (url) => {
      window.location.href = url;
    });
  }

  async darDeBaja(): Promise<void> {
    if (!await this.dialogo.confirmar('¿Dar de baja el abono? El mes ya pagado sigue hasta el vencimiento y no se renueva solo.')) return;
    this.ocupado.set(true);
    this.api.darDeBajaAbono().subscribe({
      next: () => {
        this.ocupado.set(false);
        this.aviso.set('El abono no se renueva.');
        this.recargar();
      },
      error: (err) => this.fallo(err)
    });
  }

  async cancelarDebito(): Promise<void> {
    if (!await this.dialogo.confirmar('¿Cancelar el débito automático? El mes ya pagado sigue vigente.')) return;
    this.ocupado.set(true);
    this.api.cancelarDebito().subscribe({
      next: () => {
        this.ocupado.set(false);
        this.aviso.set('Débito automático cancelado.');
        this.recargar();
      },
      error: (err) => this.fallo(err)
    });
  }

  etiqueta(a: AbonoDto): string {
    switch (a.estado) {
      case 'trial':
        return `Prueba · ${a.diasRestantes} días`;
      case 'por_vencer':
        return `Por vencer · ${a.diasRestantes} días`;
      case 'vencido':
        return 'Vencido: no se puede cobrar';
      default:
        return 'Al día';
    }
  }

  pesos(n: number): string {
    return Number(n).toLocaleString('es-AR', { maximumFractionDigits: 2 });
  }

  telefonoVentas(url: string): string {
    const m = /wa\.me\/(\d+)/.exec(url);
    return m ? `+${m[1]}` : '';
  }

  private iniciar(pedido: ReturnType<ApiService['pagarAbono']>, abrir: (url: string) => Promise<void>): void {
    this.error.set('');
    this.ocupado.set(true);
    pedido.subscribe({
      next: async (r) => {
        this.ocupado.set(false);
        await abrir(r.urlPago);
        const a = this.abono();
        if (a) this.esperar(a);
      },
      error: (err) => this.fallo(err)
    });
  }

  private esperar(inicial: AbonoDto): void {
    this.dejarDeEsperar();
    this.consultando.set(true);
    let consultas = 0;
    this.temporizador = setInterval(() => {
      if (++consultas > MAX_CONSULTAS) {
        this.dejarDeEsperar();
        return;
      }
      this.api.abonoActual().subscribe((a) => {
        if (a.vence !== inicial.vence) {
          this.aviso.set(`Pago acreditado. Vence el ${new Date(a.vence!).toLocaleString('es-AR')}.`);
        } else if (a.gestionPendiente < inicial.gestionPendiente) {
          this.aviso.set('Gestión acreditada.');
          this.qrGestion.set('');
          this.urlGestion.set('');
        } else if (a.debito === 'activa' && inicial.debito !== 'activa') {
          this.aviso.set('Débito automático activo.');
        } else {
          return;
        }
        this.mostrar(a);
        this.dejarDeEsperar();
      });
    }, INTERVALO_MS);
  }

  private dejarDeEsperar(): void {
    if (this.temporizador) clearInterval(this.temporizador);
    this.temporizador = undefined;
    this.consultando.set(false);
  }

  private recargar(): void {
    this.api.abonoActual().subscribe((a) => this.mostrar(a));
  }

  private mostrar(a: AbonoDto): void {
    this.abono.set(a);
    this.sesion.abono.set(a);
    const opciones = a.opciones ?? [];
    if (!opciones.some((o) => o.id === this.idPlan))
      this.idPlan = opciones.find((o) => o.tipo === 'mensual')?.id ?? opciones[0]?.id ?? 0;
    if (a.debito === 'activa') {
      this.qr.set('');
      this.urlPago.set('');
    }
    this.cargarPagos();
  }

  private cargarPagos(): void {
    this.api.pagosAbono().subscribe({
      next: (items) => this.pagos.set(items)
    });
  }

  private fallo(err: { error?: unknown }): void {
    this.ocupado.set(false);
    this.error.set(mensajeError(err, 'No se pudo conectar con Mercado Pago. Probá de nuevo.'));
  }
}
