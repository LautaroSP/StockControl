import { Component, ElementRef, OnDestroy, OnInit, ViewChild, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Meta } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiService, CotizacionTiendaDto, LugarEncontradoDto, MedioPagoTienda, TiendaPublicaDto } from '../servicios/api.service';
import { CarritoTiendaService, MAXIMO_POR_PRODUCTO } from '../servicios/carrito-tienda.service';
import { CompradorTiendaService } from '../servicios/comprador-tienda.service';
import { MedicionTiendaService } from '../servicios/medicion-tienda.service';
import { MapaComponent, Ubicacion } from '../mapa.component';
import { TemaComponent } from '../tema.component';
import { TemaService } from '../servicios/tema.service';
import { colorSiClaro, tintaDe } from '../servicios/paleta';
import { NoEncontradaComponent } from './no-encontrada.component';
import { PieTiendaComponent } from '../pie-tienda.component';
import { BarraAvisoTiendaComponent } from '../barra-aviso-tienda.component';
import { PasosCheckoutComponent } from '../pasos-checkout.component';
import { mapaErrores, mensajeError } from '../errores-api';

const FORMATO_EMAIL = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;

@Component({
    selector: 'sc-carrito-tienda',
    imports: [FormsModule, RouterLink, TemaComponent, NoEncontradaComponent, MapaComponent, PieTiendaComponent, BarraAvisoTiendaComponent, PasosCheckoutComponent],
    template: `
    @if (noEncontrada) {
      <sc-no-encontrada />
    }
    @if (tienda; as t) {
      <div class="tienda" [class.tienda-marca]="!!propio(t.colorMarca)" [class.tienda-fondo]="!!propio(t.colorFondo)" [style.--acento]="propio(t.colorMarca)" [style.--fondo]="propio(t.colorFondo)" [style.--tinta]="propio(t.colorFondo) ? tinta(t) : null">
        <sc-barra-aviso-tienda [barra]="t.barra" />
        <header class="tienda-cabecera">
          <h1>{{ t.nombre }}</h1>
          @if (!tienda?.soloPaleta) { <sc-tema [fijo]="false" /> }
        </header>
        <a class="btn" [routerLink]="['/tienda', alias]">Volver a la tienda</a>

        @if (t.vista !== 'catalogo') {
          <section class="panel tienda-aviso">
            <h2>La tienda no está recibiendo pedidos en este momento.</h2>
          </section>
        } @else {
          <h2>Tu carrito</h2>
          @if (quitados) { <p class="error">Sacamos del carrito productos que ya no están en la tienda.</p> }
          @if (!cotizacion || cotizacion.lineas.length === 0) {
            <p class="meta">{{ cargando ? 'Cargando…' : 'El carrito está vacío.' }}</p>
          } @else {
            <div class="carrito-checkout">
              <form class="panel pad carrito-datos" (ngSubmit)="enviarFormulario()" novalidate>
                <sc-pasos-checkout [actual]="paso" [hechos]="[paso1Listo, paso2Listo, false]" (ir)="irA($event)" />

                @switch (paso) {
                  @case (1) {
                    <h2 #tituloPaso tabindex="-1">1. Tus datos</h2>
                    <div class="field">
                      <label for="carrito-nombre">Nombre</label>
                      <input id="carrito-nombre" name="nombre" autocomplete="name" required maxlength="80" [(ngModel)]="nombre" (ngModelChange)="errores.nombre = ''" />
                      @if (errores.nombre) { <p class="error">{{ errores.nombre }}</p> }
                    </div>
                    <div class="field">
                      <label for="carrito-telefono">Teléfono (con código de área)</label>
                      <input id="carrito-telefono" name="telefono" type="tel" autocomplete="tel" required maxlength="30" [(ngModel)]="telefono" (ngModelChange)="errores.telefono = ''" />
                      @if (errores.telefono) { <p class="error">{{ errores.telefono }}</p> }
                    </div>
                    <div class="field">
                      <label for="carrito-email">Mail</label>
                      <input id="carrito-email" name="email" type="email" autocomplete="email" required maxlength="200" [(ngModel)]="email" (ngModelChange)="errores.email = ''" />
                      @if (errores.email) { <p class="error">{{ errores.email }}</p> }
                    </div>
                    <div class="carrito-cebo" aria-hidden="true">
                      <label for="carrito-sitio">Sitio web</label>
                      <input id="carrito-sitio" name="sitio" tabindex="-1" autocomplete="off" [(ngModel)]="sitio" />
                    </div>
                    <label class="check checkout-recordar">
                      <input type="checkbox" name="recordar" [(ngModel)]="recordar" />
                      Recordar mis datos en este dispositivo
                    </label>
                    <div class="checkout-acciones">
                      <button class="btn btn-primary" type="submit">Siguiente</button>
                    </div>
                  }

                  @case (2) {
                    <h2 #tituloPaso tabindex="-1">2. Entrega</h2>
                    @if (t.haceEnvios) {
                      <fieldset class="carrito-medios">
                        <legend>¿Cómo lo recibís?</legend>
                        <label class="check"><input type="radio" name="entrega" value="retiro" [ngModel]="modalidad" (ngModelChange)="elegirEntrega($event)" /> Retiro en el local</label>
                        <label class="check"><input type="radio" name="entrega" value="envio" [ngModel]="modalidad" (ngModelChange)="elegirEntrega($event)" /> Envío</label>
                      </fieldset>
                    }
                    @if (modalidad === 'envio') {
                      <div class="field">
                        <label for="carrito-direccion">Dirección de entrega</label>
                        <input id="carrito-direccion" name="direccion" maxlength="200" [(ngModel)]="direccion" (ngModelChange)="errores.entrega = ''" />
                      </div>
                      <div class="row">
                        <input class="grow" type="search" maxlength="200" placeholder="Calle, número y localidad" aria-label="Buscar dirección"
                               name="busqueda" [(ngModel)]="busqueda" (keydown.enter)="$event.preventDefault(); buscar()" />
                        <button class="btn" type="button" [disabled]="buscando" (click)="buscar()">{{ buscando ? 'Buscando...' : 'Buscar' }}</button>
                      </div>
                      @if (lugares.length > 0) {
                        <ul class="lista-lugares">
                          @for (l of lugares; track $index) {
                            <li><button class="btn" type="button" (click)="elegir(l)">{{ l.nombre }}</button></li>
                          }
                        </ul>
                      }
                      @if (punto) {
                        <sc-mapa [latitud]="punto.latitud" [longitud]="punto.longitud" [editable]="true" etiqueta="Dirección de entrega" (movido)="marcar($event)" />
                        <p class="hint">Mové el marcador para ajustar. El envío se vuelve a calcular al soltarlo.</p>
                      } @else if (t.latitud !== null && t.longitud !== null) {
                        <button class="btn" type="button" (click)="marcar({ latitud: t.latitud, longitud: t.longitud })">Marcar en el mapa</button>
                      }
                      @if (!cotizacion.envio.disponible && punto) {
                        <p class="error">{{ cotizacion.envio.motivo }}</p>
                      }
                      @if (cotizacion.envio.disponible && cotizacion.envio.distanciaKm !== null) {
                        <p class="meta">{{ cotizacion.envio.distanciaKm }} km {{ origen(cotizacion.envio.origen) }}.</p>
                      }
                    } @else {
                      <p><strong>Retiro en el local.</strong>
                        @if (t.direccion) { {{ t.direccion }}. }
                        @if (t.horario) { Horario: {{ t.horario }}. }
                      </p>
                    }
                    @if (errores.entrega) { <p class="error">{{ errores.entrega }}</p> }
                    <div class="checkout-acciones">
                      <button class="btn" type="button" (click)="irA(1)">Volver</button>
                      <button class="btn btn-primary" type="submit">Siguiente</button>
                    </div>
                  }

                  @case (3) {
                    <h2 #tituloPaso tabindex="-1">3. Pago</h2>
                    <div class="checkout-elegido">
                      <div>
                        <span><strong>{{ nombre.trim() }}</strong> · {{ telefono.trim() }}</span>
                        <button type="button" class="link-btn" (click)="irA(1)">Cambiar</button>
                      </div>
                      <div>
                        <span>{{ modalidad === 'envio' ? 'Envío a ' + direccion.trim() : 'Retiro en el local' }}</span>
                        <button type="button" class="link-btn" (click)="irA(2)">Cambiar</button>
                      </div>
                    </div>

                    @if (cotizacion.mercadoPago || cotizacion.transferencia) {
                      <fieldset class="carrito-medios">
                        <legend>¿Cómo pagás?</legend>
                        @if (cotizacion.mercadoPago) {
                          <label class="check"><input type="radio" name="medio" value="mercadopago" [(ngModel)]="medioPago" /> Ahora con Mercado Pago</label>
                        }
                        @if (cotizacion.transferencia) {
                          <label class="check"><input type="radio" name="medio" value="transferencia" [(ngModel)]="medioPago" /> Transferencia bancaria</label>
                        }
                        <label class="check"><input type="radio" name="medio" value="coordinar" [(ngModel)]="medioPago" /> {{ modalidad === 'envio' ? 'Al recibir, a coordinar con el local' : 'Al retirar, a coordinar con el local' }}</label>
                      </fieldset>
                    }
                    @switch (medioPago) {
                      @case ('mercadopago') { <p class="meta">Te llevamos a Mercado Pago. Tenés 30 minutos para pagar; si no, el pedido se cancela solo.</p> }
                      @case ('transferencia') {
                        <p class="meta">Al confirmar ves el CBU o alias del local. El local confirma cuando le llega la transferencia.</p>
                        <p class="meta">Si hay que devolver el pago, la devolución la hace el local a mano.</p>
                      }
                      @default { <p class="meta">{{ modalidad === 'envio' ? 'El pago se coordina con el local y se paga al recibir.' : 'El pago se coordina con el local y se paga al retirar.' }}</p> }
                    }

                    @if (cotizacion.sugeridos?.length) {
                      <section class="tienda-sumalo" aria-label="Sumalo a tu pedido">
                        <h3>¡Sumalo a tu pedido!</h3>
                        <ul>
                          @for (s of cotizacion.sugeridos; track s.id) {
                            <li>
                              <a class="tienda-sumalo-foto" [routerLink]="['/tienda', alias, 'producto', s.id]" [attr.aria-label]="'Ver ' + s.nombre">
                                @if (s.imagenes[0]; as foto) {
                                  <img [src]="urlFoto(foto.id)" [alt]="s.nombre" width="56" height="67" loading="lazy" />
                                } @else {
                                  <span class="tienda-foto-vacia">Sin imagen</span>
                                }
                              </a>
                              <span class="tienda-sumalo-datos">
                                <a class="tienda-nombre" [routerLink]="['/tienda', alias, 'producto', s.id]">{{ s.nombre }}</a>
                                <span>
                                  @if (s.precioLista > s.precio) { <s class="precio-tachado">{{ precio(s.precioLista) }}</s> }
                                  {{ precio(s.precio) }}
                                </span>
                              </span>
                              @if (s.esIndumentaria) {
                                <a class="btn" [routerLink]="['/tienda', alias, 'producto', s.id]">Elegir talle</a>
                              } @else {
                                <button class="btn btn-primary" type="button" [disabled]="enviando" (click)="poner(s.id, 1)">+ Agregar</button>
                              }
                            </li>
                          }
                        </ul>
                      </section>
                    }

                    <div class="checkout-total-final">
                      <span>Total</span>
                      <strong>{{ precio(total) }}</strong>
                    </div>

                    @if (modalidad === 'envio' && !cotizacion.envio.disponible) {
                      <p class="error">{{ cotizacion.envio.motivo || 'El envío no está disponible para esa dirección.' }}</p>
                    }
                    @if (error) { <p class="error">{{ error }}</p> }
                    <p class="meta">Tus datos se usan para este pedido. Los guarda TiendaCaja por cuenta de {{ t.nombre }}. <a routerLink="/privacidad">Ver privacidad</a>.</p>
                    <div class="checkout-acciones">
                      <button class="btn" type="button" [disabled]="enviando" (click)="irA(2)">Volver</button>
                      <button class="btn btn-charge" type="submit" [disabled]="enviando || !puedeConfirmar">
                        {{ enviando ? 'Enviando…' : medioPago === 'mercadopago' ? 'Pagar ' + precio(total) : 'Confirmar pedido' }}
                      </button>
                    </div>
                    @if (medioPago === 'mercadopago') {
                      <p class="meta checkout-seguro">Pago seguro con Mercado Pago</p>
                    }
                  }
                }
              </form>

              <aside class="panel carrito-resumen" [class.cerrado]="!resumenAbierto" aria-label="Resumen del pedido">
                <button type="button" class="carrito-resumen-toggle" [attr.aria-expanded]="resumenAbierto" (click)="resumenAbierto = !resumenAbierto">
                  <span>{{ resumenAbierto ? 'Ocultar tu pedido' : 'Ver tu pedido' }} ({{ cantidadTotal }})</span>
                  <strong>{{ precio(total) }}</strong>
                </button>
                <div class="carrito-resumen-cuerpo">
                  <h2>Tu pedido</h2>
                  <ul class="carrito-lineas carrito-lineas-compactas">
                    @for (l of cotizacion.lineas; track l.idProducto + '-' + (l.idTalleProducto ?? 0)) {
                      <li>
                        <span class="carrito-nombre">{{ l.nombre }}@if (l.talle) { <span class="meta">· {{ l.talle }}</span> }</span>
                        <span class="row tienda-cantidad">
                          <button class="btn" type="button" [attr.aria-label]="'Restar ' + l.nombre" [disabled]="enviando" (click)="poner(l.idProducto, l.cantidad - 1, l.idTalleProducto)">−</button>
                          <span>{{ l.cantidad }}</span>
                          <button class="btn" type="button" [attr.aria-label]="'Sumar ' + l.nombre" [disabled]="enviando || l.cantidad >= maximo || l.maximo !== null" (click)="poner(l.idProducto, l.cantidad + 1, l.idTalleProducto)">+</button>
                        </span>
                        <span class="carrito-importe">
                          @if (l.ahorro > 0) { <s class="precio-tachado">{{ precio(l.precioLista * l.cantidad) }}</s> }
                          {{ precio(l.subTotal) }}
                        </span>
                        @if (l.ahorro > 0) { <span class="ahorro-oferta">{{ l.oferta }} · ahorrás {{ precio(l.ahorro) }}</span> }
                        <button class="btn btn-danger" type="button" [disabled]="enviando" (click)="poner(l.idProducto, 0, l.idTalleProducto)">Sacar</button>
                        @if (l.maximo !== null) {
                          <span class="error carrito-aviso">
                            {{ l.maximo === 0 ? 'No queda stock.' : 'Quedan ' + l.maximo + '.' }}
                            @if (l.maximo > 0) { <button class="btn" type="button" (click)="poner(l.idProducto, l.maximo, l.idTalleProducto)">Pedir {{ l.maximo }}</button> }
                          </span>
                        }
                      </li>
                    }
                  </ul>
                  <ul class="carrito-lineas carrito-totales">
                    <li class="carrito-total"><span>Subtotal</span><span>{{ precio(cotizacion.total) }}</span></li>
                    @if (pedidoMinimo > 0) {
                      <li class="carrito-total"><span>Pedido mínimo</span><span>{{ precio(pedidoMinimo) }}</span></li>
                    }
                    @if (faltaMinimo > 0) {
                      <li class="carrito-total"><span class="error">Faltan</span><span class="error">{{ precio(faltaMinimo) }}</span></li>
                    }
                    @if (minutosPreparacion > 0) {
                      <li class="carrito-total">
                        <span>Preparación aproximada</span>
                        <span>{{ minutosPreparacion }} min <span class="meta">(puede ser menos o más)</span></span>
                      </li>
                    }
                    @if (modalidad === 'envio' && cotizacion.envio.disponible) {
                      <li class="carrito-total">
                        <span>Envío <span class="meta">{{ origen(cotizacion.envio.origen) }}</span></span>
                        <span>{{ precio(cotizacion.envio.importe) }}</span>
                      </li>
                    }
                    @if (gestion > 0) {
                      <li class="carrito-total">
                        <span>
                          Gestión
                          <span class="ayuda-wrap">
                            <button type="button" class="ayuda" [attr.aria-expanded]="ayudaGestion" aria-describedby="ayuda-gestion-carrito" (click)="ayudaGestion = !ayudaGestion">?</button>
                            <span id="ayuda-gestion-carrito" class="ayuda-texto" [class.visible]="ayudaGestion" role="tooltip">
                              Cobro por el servicio de la plataforma de pedidos online (TiendaCaja). No es un cargo del local.
                            </span>
                          </span>
                        </span>
                        <span>{{ precio(gestion) }}</span>
                      </li>
                    }
                    <li class="carrito-total"><strong>Total</strong><strong>{{ precio(total) }}</strong></li>
                  </ul>
                </div>
              </aside>
            </div>
          }
        }
        <sc-pie-tienda [alias]="alias" [nombre]="t.nombre" [direccion]="t.direccion" [horario]="t.horario" [cuit]="t.cuit" [tienePoliticas]="!!t.politicasDevolucion" />
      </div>
    }
  `,
    changeDetection: ChangeDetectionStrategy.Eager,
    styles: `
    .lista-lugares { list-style: none; padding: 0; margin: 8px 0; display: grid; gap: 6px; }
    .lista-lugares .btn { text-align: left; width: 100%; }
    .ayuda-wrap { position: relative; display: inline-flex; vertical-align: middle; margin-left: 4px; }
    .ayuda {
      width: 20px; height: 20px; border-radius: 50%; border: 1px solid var(--line);
      background: var(--panel); color: var(--ink); font-weight: 700; line-height: 1; padding: 0; cursor: pointer; font-size: 12px;
    }
    .ayuda-texto {
      display: none; position: absolute; z-index: 2; left: 0; bottom: calc(100% + 6px); width: min(260px, 70vw);
      padding: 8px 10px; background: var(--panel); color: var(--ink); border: 1px solid var(--line);
      border-radius: 8px; font-size: 13px; font-weight: 400; line-height: 1.35;
    }
    .ayuda-wrap:hover .ayuda-texto,
    .ayuda-wrap:focus-within .ayuda-texto,
    .ayuda-texto.visible { display: block; }
  `
})
export class CarritoTiendaComponent implements OnInit, OnDestroy {
  @ViewChild('tituloPaso') tituloPaso?: ElementRef<HTMLElement>;

  tienda: TiendaPublicaDto | null = null;
  cotizacion: CotizacionTiendaDto | null = null;
  noEncontrada = false;
  cargando = false;
  enviando = false;
  quitados = false;
  ayudaGestion = false;
  resumenAbierto = false;
  paso: 1 | 2 | 3 = 1;
  recordar = true;
  error = '';
  errores = { nombre: '', telefono: '', email: '', entrega: '' };
  pedidoMinimo = 0;
  minutosPreparacion = 0;
  nombre = '';
  telefono = '';
  email = '';
  sitio = '';
  alias = '';
  modalidad: 'retiro' | 'envio' = 'retiro';
  direccion = '';
  busqueda = '';
  lugares: LugarEncontradoDto[] = [];
  punto: Ubicacion | null = null;
  buscando = false;
  readonly maximo = MAXIMO_POR_PRODUCTO;
  readonly tinta = tintaDe;

  propio(color: string | null): string | null {
    return colorSiClaro(this.tema.tema(), color, !!this.tienda?.soloPaleta);
  }
  private readonly tituloAnterior = document.title;
  private checkoutMedido = false;

  constructor(
    private readonly ruta: ActivatedRoute,
    private readonly router: Router,
    private readonly api: ApiService,
    private readonly carrito: CarritoTiendaService,
    private readonly comprador: CompradorTiendaService,
    private readonly medicion: MedicionTiendaService,
    private readonly meta: Meta,
    readonly tema: TemaService
  ) {}

  medioPago: MedioPagoTienda = 'coordinar';

  get paso1Listo(): boolean {
    const n = this.nombre.trim();
    const digitos = this.telefono.replace(/\D/g, '').length;
    const m = this.email.trim();
    return n.length >= 2 && n.length <= 200 && digitos >= 10 && digitos <= 13 && m.length <= 200 && FORMATO_EMAIL.test(m);
  }

  get paso2Listo(): boolean {
    if (this.modalidad === 'retiro') return true;
    return this.direccion.trim().length >= 4 && !!this.punto && !!this.cotizacion?.envio?.disponible;
  }

  get puedeConfirmar(): boolean {
    if (!this.cotizacion || this.cotizacion.lineas.length === 0 || this.cotizacion.lineas.some((l) => l.maximo !== null))
      return false;
    return this.paso1Listo && this.paso2Listo && this.faltaMinimo <= 0;
  }

  get cantidadTotal(): number {
    return this.cotizacion?.lineas.reduce((s, l) => s + l.cantidad, 0) ?? 0;
  }

  get envioImporte(): number {
    return this.modalidad === 'envio' && this.cotizacion?.envio?.disponible ? this.cotizacion.envio.importe : 0;
  }

  get gestion(): number {
    return this.cotizacion?.comprador?.gestion ?? 0;
  }

  get total(): number {
    return (this.cotizacion?.comprador?.total ?? this.cotizacion?.total ?? 0) + this.envioImporte;
  }

  get faltaMinimo(): number {
    if (this.pedidoMinimo <= 0 || !this.cotizacion) return 0;
    const falta = this.pedidoMinimo - this.cotizacion.total;
    return falta > 0 ? falta : 0;
  }

  ngOnInit(): void {
    this.alias = this.ruta.snapshot.paramMap.get('alias') ?? '';
    const guardado = this.comprador.leer();
    if (guardado) {
      this.nombre = guardado.nombre;
      this.telefono = guardado.telefono;
      this.email = guardado.email;
    }
    this.api.tienda(this.alias).subscribe({
      next: (t) => {
        this.tienda = t;
        this.medicion.configurar(t.metaPixelId, t.googleAnalyticsId);
        if (t.demo) this.meta.updateTag({ name: 'robots', content: 'noindex, nofollow' });
        this.pedidoMinimo = t.pedidoMinimo ?? 0;
        this.minutosPreparacion = t.minutosPreparacion ?? 0;
        document.title = `Carrito · ${t.nombre}`;
        if (t.vista === 'catalogo') this.cotizar();
      },
      error: (e) => {
        if (e.status === 404) this.noEncontrada = true;
        else this.error = e.status === 429 ? 'Demasiadas consultas. Esperá un minuto.' : 'No se pudo abrir la tienda.';
      }
    });
  }

  ngOnDestroy(): void {
    document.title = this.tituloAnterior;
  }

  enviarFormulario(): void {
    if (this.paso < 3) this.siguiente();
    else this.confirmar();
  }

  siguiente(): void {
    this.error = '';
    if (this.paso === 1) {
      if (!this.validarPaso1()) return;
      if (this.recordar) this.comprador.guardar({ nombre: this.nombre, telefono: this.telefono, email: this.email });
      else this.comprador.olvidar();
      this.paso = 2;
      this.enfocarPaso();
      return;
    }
    if (this.paso === 2) {
      if (!this.validarPaso2()) return;
      this.paso = 3;
      this.enfocarPaso();
    }
  }

  irA(destino: 1 | 2 | 3): void {
    if (destino >= this.paso) return;
    this.error = '';
    this.paso = destino;
    this.enfocarPaso();
  }

  poner(idProducto: number, cantidad: number, idTalleProducto?: number | null): void {
    this.carrito.poner(this.alias, idProducto, cantidad, idTalleProducto ?? null);
    this.cotizar();
  }

  confirmar(): void {
    if (!this.puedeConfirmar || this.enviando) return;
    this.enviando = true;
    this.error = '';
    this.api.crearPedidoTienda(this.alias, {
      nombre: this.nombre.trim(),
      telefono: this.telefono.trim(),
      email: this.email.trim(),
      items: this.carrito.items(this.alias),
      medioPago: this.medioPago,
      sitio: this.sitio,
      modalidad: this.modalidad,
      direccionEnvio: this.modalidad === 'envio' ? this.direccion.trim() : '',
      latitud: this.modalidad === 'envio' ? this.punto?.latitud ?? null : null,
      longitud: this.modalidad === 'envio' ? this.punto?.longitud ?? null : null,
      pedidoMinimoVisto: this.pedidoMinimo
    }).subscribe({
      next: (r) => {
        if (!r?.codigo) {
          this.enviando = false;
          return;
        }
        this.medicion.compra(r.codigo, this.total);
        this.carrito.vaciar(this.alias);
        if (r.urlPago) location.assign(r.urlPago);
        else this.router.navigate(['/tienda', this.alias, 'pedido', r.codigo]);
      },
      error: (e) => {
        this.enviando = false;
        const nuevo = this.minimoNuevo(e);
        if (nuevo !== null) this.pedidoMinimo = nuevo;
        const mapa = mapaErrores(e);
        if (mapa['nombre'] || mapa['telefono'] || mapa['email']) {
          this.errores.nombre = mapa['nombre'] ?? '';
          this.errores.telefono = mapa['telefono'] ?? '';
          this.errores.email = mapa['email'] ?? '';
          this.paso = 1;
          this.enfocarPaso();
        } else {
          this.ubicarError(this.mensajeError(e));
        }
        this.cotizar();
      }
    });
  }

  precio(n: number): string {
    return `$ ${Number(n).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
  }

  urlFoto(idImagen: number): string {
    return this.api.urlImagenTienda(this.alias, idImagen);
  }

  origen(valor: string | null): string {
    return valor === 'recorrido' ? 'por recorrido' : 'en línea recta';
  }

  elegirEntrega(valor: 'retiro' | 'envio'): void {
    this.modalidad = valor;
    this.errores.entrega = '';
    this.cotizar();
  }

  buscar(): void {
    const q = this.busqueda.trim();
    if (q.length < 4) {
      this.errores.entrega = 'Escribí la dirección con calle, número y localidad.';
      return;
    }
    this.buscando = true;
    this.errores.entrega = '';
    this.api.buscarUbicacionTienda(this.alias, q).subscribe({
      next: (r) => {
        this.buscando = false;
        this.lugares = r;
        this.errores.entrega = r.length === 0 ? 'No encontramos esa dirección. Probá con la localidad o marcá en el mapa.' : '';
      },
      error: (e) => {
        this.buscando = false;
        this.errores.entrega = e.status === 429 ? 'Esperá un segundo entre búsquedas.' : 'No se pudo buscar la dirección.';
      }
    });
  }

  elegir(lugar: LugarEncontradoDto): void {
    this.direccion = lugar.nombre.slice(0, 200);
    this.lugares = [];
    this.errores.entrega = '';
    this.marcar(lugar);
  }

  marcar(lugar: Ubicacion): void {
    this.punto = { latitud: lugar.latitud, longitud: lugar.longitud };
    this.errores.entrega = '';
    this.cotizar();
  }

  private validarPaso1(): boolean {
    this.errores.nombre = '';
    this.errores.telefono = '';
    this.errores.email = '';
    const n = this.nombre.trim();
    if (n.length < 2) this.errores.nombre = 'Escribí tu nombre.';
    const digitos = this.telefono.replace(/\D/g, '').length;
    if (digitos < 10 || digitos > 13) this.errores.telefono = 'Poné tu teléfono con código de área (10 dígitos, sin 0 ni 15).';
    const m = this.email.trim();
    if (!m || m.length > 200 || !FORMATO_EMAIL.test(m)) this.errores.email = 'El mail no es válido.';
    return !this.errores.nombre && !this.errores.telefono && !this.errores.email;
  }

  private validarPaso2(): boolean {
    this.errores.entrega = '';
    if (this.modalidad === 'retiro') return true;
    if (this.direccion.trim().length < 4) {
      this.errores.entrega = 'Escribí la dirección de entrega.';
      return false;
    }
    if (!this.punto) {
      this.errores.entrega = 'Buscá la dirección o marcá el punto en el mapa.';
      return false;
    }
    if (!this.cotizacion?.envio?.disponible) {
      this.errores.entrega = this.cotizacion?.envio?.motivo || 'El envío no está disponible para esa dirección.';
      return false;
    }
    return true;
  }

  private ubicarError(mensaje: string): void {
    const m = mensaje.toLowerCase();
    if (m.includes('teléfono') || m.includes('telefono')) {
      this.errores.telefono = mensaje;
      this.paso = 1;
      this.enfocarPaso();
      return;
    }
    if (m.includes('mail')) {
      this.errores.email = mensaje;
      this.paso = 1;
      this.enfocarPaso();
      return;
    }
    if (m.includes('nombre')) {
      this.errores.nombre = mensaje;
      this.paso = 1;
      this.enfocarPaso();
      return;
    }
    if (m.includes('envío') || m.includes('envio') || m.includes('dirección') || m.includes('direccion')) {
      this.errores.entrega = mensaje;
      this.paso = 2;
      this.enfocarPaso();
      return;
    }
    this.error = mensaje;
  }

  private enfocarPaso(): void {
    setTimeout(() => {
      const el = this.tituloPaso?.nativeElement;
      if (!el) return;
      el.focus();
      el.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    });
  }

  private cotizar(): void {
    const items = this.carrito.items(this.alias);
    if (items.length === 0) {
      this.cotizacion = null;
      return;
    }
    this.cargando = true;
    this.api.cotizarCarritoTienda(this.alias, items, this.modalidad === 'envio' ? this.punto : null).subscribe({
      next: (c) => {
        this.cargando = false;
        this.quitados = c.noDisponibles.length > 0;
        c.noDisponibles.forEach((id) => this.carrito.sacar(this.alias, id));
        this.cotizacion = c;
        if (!this.checkoutMedido && c.lineas.length > 0) {
          this.checkoutMedido = true;
          this.medicion.iniciarCheckout(this.total, this.cantidadTotal);
        }
        if (c.lineas.some((l) => l.maximo !== null)) this.resumenAbierto = true;
        if (!c.mercadoPago && !c.transferencia) this.medioPago = 'coordinar';
        else if (this.medioPago === 'mercadopago' && !c.mercadoPago) this.medioPago = c.transferencia ? 'transferencia' : 'coordinar';
        else if (this.medioPago === 'transferencia' && !c.transferencia) this.medioPago = c.mercadoPago ? 'mercadopago' : 'coordinar';
      },
      error: (e) => {
        this.cargando = false;
        this.error = this.mensajeError(e);
      }
    });
  }

  private mensajeError(e: { status: number; error: unknown }): string {
    if (e.status === 429) return 'Demasiados intentos. Esperá unos minutos y probá de nuevo.';
    if (e.status === 400) {
      const texto = mensajeError(e, '');
      if (texto) return texto;
      if (e.error && typeof e.error === 'object' && 'mensaje' in e.error)
        return String((e.error as { mensaje: unknown }).mensaje);
      return 'No se pudo completar. Probá de nuevo.';
    }
    return 'No se pudo completar. Probá de nuevo.';
  }

  private minimoNuevo(e: { error: unknown }): number | null {
    const cuerpo = e.error;
    if (!cuerpo || typeof cuerpo !== 'object' || !('pedidoMinimo' in cuerpo)) return null;
    const minimo = Number((cuerpo as { pedidoMinimo: unknown }).pedidoMinimo);
    return Number.isInteger(minimo) ? minimo : null;
  }
}
