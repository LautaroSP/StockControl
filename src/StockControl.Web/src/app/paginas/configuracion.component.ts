import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, ConfiguracionLocalDto, CuentaMercadoPagoDto, LectorMercadoPagoDto, PlantillasCartelDto, TamanoCartel } from '../servicios/api.service';
import { DialogoService } from '../servicios/dialogo.service';
import { ImpresoraTermicaService } from '../servicios/impresora-termica.service';
import { SesionService } from '../servicios/sesion.service';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { IconoComponent } from '../icono.component';
import { errorRestante, mapaErrores, mensajeError as textoErrorApi } from '../errores-api';

@Component({
    selector: 'sc-configuracion',
    imports: [FormsModule, RouterLink, IconoComponent],
    template: `
    <div class="topbar">
      <h1>Configuración del local</h1>
    </div>
    @if (error) { <p class="error">{{ error }}</p> }
    <section class="panel config-form">
      <h2><sc-icono nombre="locales" /> Datos del local</h2>
      <label class="field">Nombre del local <input class="wide" type="text" [(ngModel)]="form.nombreLocal" /></label>
      @if (erroresCampo['nombreLocal']) { <p class="error error-campo">{{ erroresCampo['nombreLocal'] }}</p> }

      <h2><sc-icono nombre="precios" /> Precios</h2>
      <div class="row">
        <label class="field grow">Factor de ganancia <input class="wide" type="number" min="0.0001" step="0.01" [(ngModel)]="form.factorGanancia" /></label>
        <label class="field grow">IVA <input class="wide" type="number" min="0" step="0.01" [(ngModel)]="form.iva" /></label>
      </div>
      <p class="hint">El precio de lista se calcula como costo × factor de ganancia × IVA.</p>
      <div class="row">
        <label class="field grow">Factor sector <input class="wide" type="number" min="0.0001" step="0.01" [(ngModel)]="form.factorGananciaSector" /></label>
        <label class="field grow">Factor genérico <input class="wide" type="number" min="0.0001" step="0.01" [(ngModel)]="form.factorGananciaGenerico" /></label>
      </div>
      <p class="hint">Sector y genérico se cobran a precio libre. La ganancia se estima como precio − precio / factor. Si el factor genérico queda en 1, usa el factor de ganancia. Con los dos en 1 no se estima.</p>

      <div style="margin-top:12px">
        <label class="check"><input type="checkbox" [(ngModel)]="usaPreciosDolares" /> Precios en dólares</label>
        @if (usaPreciosDolares) {
          <div class="row" style="margin-top:8px;align-items:end">
            <label class="field grow">Cotización del dólar ($) <input class="wide" type="number" min="0.01" step="0.01" [(ngModel)]="cotizacionDolar" /></label>
            <button class="btn" type="button" [disabled]="guardandoDolar" (click)="guardarDolares()">Guardar dólar</button>
          </div>
          <p class="hint">Al guardar la cotización, se recalculan en pesos todos los productos marcados en dólares.</p>
        } @else {
          <button class="btn" type="button" style="margin-top:6px" [disabled]="guardandoDolar" (click)="guardarDolares()">Guardar opción de dólares</button>
        }
      </div>

      <h2><sc-icono nombre="stock" /> Stock</h2>
      <label class="check"><input type="checkbox" [(ngModel)]="form.stockRigido" /> No permitir vender sin stock suficiente</label>
      <label class="field">Umbral de stock bajo <input class="wide" type="number" min="0" step="1" [(ngModel)]="form.umbralStockBajo" /></label>
      @if (erroresCampo['umbralStockBajo']) { <p class="error error-campo">{{ erroresCampo['umbralStockBajo'] }}</p> }

      <h2><sc-icono nombre="empleados" /> Empleados</h2>
      <label class="check"><input type="checkbox" [(ngModel)]="form.empleadoPuedeModificarPrecios" /> El empleado puede modificar precios de lista</label>
      <label class="check"><input type="checkbox" [(ngModel)]="form.empleadoPuedeFiar" /> El empleado puede fiar</label>
      <label class="check"><input type="checkbox" [(ngModel)]="form.empleadoVePedidosTienda" /> El empleado ve y entrega los pedidos de la tienda</label>
      <label class="check"><input type="checkbox" [(ngModel)]="form.empleadoVeVentasCaja" /> El empleado ve las ventas de su caja (también las de otros usuarios del puesto)</label>
      <label class="check"><input type="checkbox" [(ngModel)]="form.empleadoPuedeSumarStock" /> El empleado puede sumar stock a productos</label>

      <h2><sc-icono nombre="tickets" /> Tickets</h2>
      <label class="field">Formato
        <select class="wide" [(ngModel)]="form.formatoTicket">
          <option value="POS-58">POS 58 mm</option>
          <option value="POS-80">POS 80 mm</option>
          <option value="A4">A4</option>
        </select>
      </label>
      <label class="check"><input type="checkbox" [(ngModel)]="form.imprimirTicketAlCobrar" /> Imprimir ticket al cobrar por defecto</label>

      <div class="bloque-impresora">
        <strong>Impresión instantánea (solo Chrome o Edge)</strong>
        @if (impresora.soportada) {
          @if (impresora.conectada()) {
            <p class="cuenta-mp"><sc-icono nombre="check" /> {{ impresora.etiqueta() }}</p>
          } @else {
            <p class="meta">Sin puerto configurado en esta PC.</p>
          }
          <div class="row" style="gap:8px; flex-wrap:wrap; margin-top:6px">
            <button class="btn" type="button" (click)="elegirPuertoImpresora()">{{ impresora.conectada() ? 'Cambiar puerto' : 'Elegir puerto de ticketera' }}</button>
            @if (impresora.conectada()) {
              <button class="btn" type="button" [disabled]="probandoImpresora" (click)="probarImpresora()">{{ probandoImpresora ? 'Imprimiendo…' : 'Ticket de prueba' }}</button>
              <button class="btn btn-ghost" type="button" (click)="quitarPuertoImpresora()">Quitar puerto</button>
            }
          </div>
          @if (mensajeImpresora) { <p class="hint">{{ mensajeImpresora }}</p> }
          @if (errorImpresora) { <p class="error">{{ errorImpresora }}</p> }
          <p class="hint">
            La primera vez Chrome/Edge te pide elegir el puerto COM de la ticketera térmica (58 u 80 mm) y queda guardado en esta PC.
            Para ver qué puerto usa en Windows: abrí <strong>Administrador de dispositivos → Puertos (COM y LPT)</strong> (clic derecho en el botón Inicio), o entrá a <strong>Panel de control → Dispositivos e impresoras → clic derecho en la ticketera → Propiedades de impresora → pestaña Puertos</strong>.
          </p>
        } @else {
          <p class="hint">Disponible solo en Google Chrome o Microsoft Edge desde una PC.</p>
        }
      </div>
      <p class="hint atajo-aviso">
        ¿Tu impresora no está en la lista?
        <button class="atajo-link" type="button" (click)="abrirInstructivoAtajo()">Podés optar por esta opción</button>
      </p>
      <section class="bloque-impresora atajo-ticket" id="atajo-ticket" [hidden]="!instructivoAtajo">
        <strong>Imprimir el ticket sin diálogo</strong>
        <p class="hint">Esto usa la impresora de Windows. Sirve aunque la ticketera esté en USB001. Solo anda en navegadores basados en Chromium: Google Chrome, Microsoft Edge, Brave y Opera. Firefox y Safari no.</p>
        <ol>
          <li>Conectá la ticketera e instalala en Windows. Tiene que salir una página de prueba.</li>
          <li>Dejá esa ticketera como impresora predeterminada de Windows.</li>
          <li>En Tickets, elegí POS 58 mm o POS 80 mm según el papel y guardá.</li>
          <li>En Caja, tildá <strong>Imprimir ticket</strong>. Destildá <strong>Imprimir instantáneamente</strong>: esa casilla es para el puerto COM.</li>
          <li>Elegí el navegador y confirmá la ruta del programa. Si el archivo no está ahí, buscá el <code>.exe</code> en esa PC.</li>
          <li>Cerrá todas las ventanas de ese navegador. Si queda una abierta, el acceso directo no toma el modo nuevo.</li>
          <li>Clic derecho en el escritorio → Nuevo → Acceso directo. Pegá el comando de abajo.</li>
          <li>Poné de nombre <strong>TiendaCaja Caja</strong>.</li>
          <li>Abrí la caja solo desde ese acceso directo y cobrá una venta de prueba. El ticket tiene que salir solo.</li>
        </ol>
        <label class="field">Navegador
          <select class="wide" [ngModel]="navegadorAtajo" (ngModelChange)="elegirNavegadorAtajo($event)">
            <option value="chrome">Google Chrome</option>
            <option value="edge">Microsoft Edge</option>
            <option value="brave">Brave</option>
            <option value="opera">Opera</option>
          </select>
        </label>
        <label class="field">Ruta del navegador
          <input class="wide" type="text" [(ngModel)]="rutaNavegador" />
        </label>
        <p class="hint">Comando para el acceso directo:</p>
        <p class="atajo-comando">{{ comandoAtajo() }}</p>
        <button class="btn" type="button" (click)="copiarComandoAtajo()">{{ comandoCopiado ? 'Copiado' : 'Copiar comando' }}</button>
        @if (navegadorAtajo === 'edge') {
          <p class="hint">Si en Edge sigue apareciendo el diálogo, armá el acceso directo con <code>--kiosk --edge-kiosk-type=fullscreen --kiosk-printing</code> y la misma dirección.</p>
        }
        <p class="hint">Si después abrís el navegador normal, vuelve el diálogo. El atajo es solo para la PC de caja. El ticket sale por la impresora predeterminada.</p>
      </section>

      <h2><sc-icono nombre="cajas" /> Cajas</h2>
      <label class="field">Cantidad de cajas/puestos <input class="wide" type="number" min="1" max="50" [(ngModel)]="form.cantidadCajas" /></label>
      @if (erroresCampo['cantidadCajas']) { <p class="error error-campo">{{ erroresCampo['cantidadCajas'] }}</p> }
      <div class="lector-titulo" style="margin-top:8px">
        <label class="check" style="margin:0"><input type="checkbox" [(ngModel)]="form.permitirCantidadesNegativas" /> Permitir cantidades negativas en el carrito</label>
        <span class="ayuda-wrap">
          <button type="button" class="ayuda" [attr.aria-expanded]="ayudaNegativas" aria-describedby="ayuda-negativas" (click)="ayudaNegativas = !ayudaNegativas">?</button>
          <span id="ayuda-negativas" class="ayuda-texto" [class.visible]="ayudaNegativas" role="tooltip">Sirve para devoluciones o cambios: al poner −1 en un producto en Caja, se suma 1 al stock y se descuenta su importe del total.</span>
        </span>
      </div>

      <h2 class="titulo-mp">
        <img class="logo-mp logo-mp-color" src="mercadopago.svg" alt="Mercado Pago" />
        <img class="logo-mp logo-mp-pluma" src="mercadopago-claro.svg" alt="Mercado Pago" />
      </h2>
      <p class="hint">La cuenta de este local. El mostrador cobra ahí. El empleado no la cambia.</p>
      @if (mpVinculada) {
        <p class="cuenta-mp"><sc-icono nombre="check" /> Cuenta conectada</p>
      } @else {
        <p class="meta">Sin conectar.</p>
      }
      @if (sesion.puedeConfigurarLocal()) {
        <button class="btn" type="button" (click)="conectarMp()">{{ mpVinculada ? 'Conectar otra cuenta' : 'Conectar Mercado Pago' }}</button>
      }
      <p class="hint">Point: los lectores se conectan aparte, con la misma cuenta de Mercado Pago.</p>
      @if (mpVinculadaPoint) {
        <p class="cuenta-mp"><sc-icono nombre="check" /> Point conectado</p>
      } @else {
        <p class="meta">Point sin conectar.</p>
      }
      @if (sesion.puedeConfigurarLocal()) {
        <button class="btn" type="button" (click)="conectarMp('point')">{{ mpVinculadaPoint ? 'Reconectar Point' : 'Conectar Point' }}</button>
      }
      @if (mpVinculadaPoint) {
        <button class="btn" type="button" [disabled]="cargandoLectores" (click)="cargarLectores()">{{ cargandoLectores ? 'Buscando lectores…' : 'Actualizar lectores Point' }}</button>
        @if (!cargandoLectores && lectoresCargados && lectoresMp.length === 0) {
          <p class="hint">Todavía no aparece ningún Point en la cuenta conectada. Encendé el Point Smart (N950), vinculalo desde la app de Mercado Pago a una sucursal y una caja, y tocá Actualizar.</p>
        }
      }
      @for (nro of puestos(); track nro) {
        <div class="row" style="align-items:center; margin-top:8px">
          <strong style="width:80px">Puesto {{ nro }}</strong>
          @if (puesto(nro)?.listo) {
            <a class="btn" [href]="$safeNavigationMigration(puesto(nro)?.urlQr)" target="_blank" rel="noopener">QR para imprimir</a>
          } @else {
            <span class="meta">Sin QR</span>
          }
          <button class="btn" type="button" (click)="prepararPuesto(nro)">Preparar QR</button>
          <div class="field grow">
            <span class="lector-titulo">
              Lector Point
              <span class="ayuda-wrap">
                <button type="button" class="ayuda" [attr.aria-expanded]="ayudaLector === nro" [attr.aria-describedby]="'ayuda-lector-' + nro" (click)="ayudaLector = ayudaLector === nro ? 0 : nro">?</button>
                <span [id]="'ayuda-lector-' + nro" class="ayuda-texto" [class.visible]="ayudaLector === nro" role="tooltip">Sale solo de la cuenta de Mercado Pago conectada: tiene que ser un Point Smart (por ejemplo el N950) vinculado en la app de Mercado Pago a una sucursal y una caja. Al guardar se pasa a modo PDV si hace falta: reinicialo y al cobrar el monto llega solo, en el Point no se tipea nada.</span>
              </span>
            </span>
            <select class="wide" [attr.aria-label]="'Lector Point del puesto ' + nro" [disabled]="!mpVinculadaPoint" [ngModel]="lectores[nro] || ''" (ngModelChange)="lector(nro, $event)">
              <option value="">Sin lector</option>
              @for (lec of opcionesLector(nro); track lec.id) {
                <option [value]="lec.id">{{ etiquetaLector(lec) }}</option>
              }
            </select>
          </div>
          <button class="btn" type="button" (click)="guardarLector(nro)">Guardar lector</button>
        </div>
      }

      <h2><sc-icono nombre="carteles" /> Carteles</h2>
      @for (t of tamanos; track t) {
        <div class="row" style="align-items:center; margin-bottom:8px">
          <strong style="width:70px">{{ t === 'grande' ? 'Grande' : 'Chico' }}</strong>
          @if (plantillas[t]) {
            <img [src]="plantillas[t]" alt="Plantilla {{ t }}" style="height:48px; border:1px solid var(--line); border-radius:4px" />
            <span class="meta">Plantilla propia</span>
            <button class="btn" type="button" (click)="quitarPlantilla(t)">Usar genérica</button>
          } @else {
            <span class="meta">Plantilla genérica</span>
          }
          <label class="btn">
            Subir {{ t }}
            <input type="file" accept="image/png,image/jpeg" hidden (change)="subirPlantilla(t, $event)" />
          </label>
        </div>
      }
      <p class="hint">PNG o JPG de hasta 1 MB. Se usa de fondo en ese tamaño de cartel.</p>

      @if (sesion.rol() === 'dueno' && !sesion.configuracionGuardada()) {
        <p class="hint">Ajustá el local y guardá para seguir a la caja.</p>
      }
      <div class="row" style="margin-top:16px">
        <button class="btn btn-primary" type="button" (click)="guardar()">Guardar configuración</button>
      </div>
      @if (mensaje) { <p class="meta">{{ mensaje }}</p> }
    </section>
    <p class="meta" style="margin-top:16px"><sc-icono nombre="tienda" /> La tienda online se configura en <a routerLink="/mi-tienda/configuracion">Tienda</a>.</p>
    <p class="meta"><a routerLink="/terminos">Términos</a> · <a routerLink="/privacidad">Privacidad</a> · La baja del abono está en <a routerLink="/activar">Abono</a>.</p>
  `,
    changeDetection: ChangeDetectionStrategy.Eager,
    styles: `
    .lector-titulo { display: flex; align-items: center; gap: 6px; }
    .ayuda-wrap { position: relative; display: inline-flex; }
    .ayuda {
      width: 22px; height: 22px; border-radius: 50%; border: 1px solid var(--line);
      background: var(--panel); color: var(--ink); font-weight: 700; line-height: 1; padding: 0; cursor: pointer;
    }
    .ayuda-texto {
      display: none; position: absolute; z-index: 2; left: 0; top: calc(100% + 6px); width: min(320px, 70vw);
      padding: 8px 10px; background: var(--panel); color: var(--ink); border: 1px solid var(--line);
      border-radius: 8px; font-size: 13px; font-weight: 400; line-height: 1.35;
    }
    .ayuda-wrap:hover .ayuda-texto,
    .ayuda-wrap:focus-within .ayuda-texto,
    .ayuda-texto.visible { display: block; }
    .bloque-impresora { margin-top: 10px; padding: 10px 12px; border: 1px solid var(--line); border-radius: 8px; }
    .atajo-aviso { margin-top: 8px; }
    .atajo-link {
      border: 0; padding: 0; background: none; color: var(--forest-mid);
      font: inherit; cursor: pointer; text-decoration: underline;
    }
    .atajo-ticket { margin-top: 8px; }
    .atajo-ticket ol { margin: 8px 0 10px 18px; padding: 0; }
    .atajo-ticket li { margin: 6px 0; }
    .atajo-comando {
      margin: 4px 0 8px; padding: 8px; border: 1px solid var(--line); border-radius: 6px;
      background: var(--paper); color: var(--ink); font-family: var(--mono); font-size: 12px; word-break: break-all;
    }
  `
})
export class ConfiguracionComponent implements OnInit {
  form: ConfiguracionLocalDto & { recalcularPrecios: boolean } = {
    nombreLocal: '', factorGanancia: 1, factorGananciaSector: 1, factorGananciaGenerico: 1, iva: 1.21, stockRigido: false, umbralStockBajo: 5,
    empleadoPuedeModificarPrecios: false, empleadoPuedeFiar: false, empleadoVePedidosTienda: false, empleadoVeVentasCaja: false, empleadoPuedeSumarStock: false, formatoTicket: 'POS-80', imprimirTicketAlCobrar: true, permitirCantidadesNegativas: false,
    cantidadCajas: 1, recalcularPrecios: false
  };
  original = { factorGanancia: 1, iva: 1.21 };
  readonly tamanos: TamanoCartel[] = ['grande', 'chico'];
  plantillas: PlantillasCartelDto = { grande: null, chico: null };
  error = '';
  erroresCampo: Record<string, string> = {};
  usaPreciosDolares = false;
  cotizacionDolar = 0;
  guardandoDolar = false;
  mensaje = '';
  mpVinculada = false;
  mpVinculadaPoint = false;
  mpPuestos: CuentaMercadoPagoDto['puestos'] = [];
  lectores: Record<number, string> = {};
  lectoresMp: LectorMercadoPagoDto[] = [];
  cargandoLectores = false;
  lectoresCargados = false;
  ayudaLector = 0;
  ayudaNegativas = false;
  probandoImpresora = false;
  mensajeImpresora = '';
  errorImpresora = '';
  instructivoAtajo = false;
  navegadorAtajo: NavegadorAtajo = 'chrome';
  rutaNavegador = RUTAS_NAVEGADOR.chrome;
  comandoCopiado = false;

  constructor(
    private readonly api: ApiService,
    private readonly router: Router,
    private readonly ruta: ActivatedRoute,
    readonly sesion: SesionService,
    private readonly dialogo: DialogoService,
    readonly impresora: ImpresoraTermicaService
  ) {}

  ngOnInit(): void {
    this.api.configuracionDolares().subscribe({
      next: (d) => {
        this.usaPreciosDolares = d.usaPreciosDolares;
        this.cotizacionDolar = d.cotizacionDolar;
      }
    });
    if (!this.sesion.puedeConfigurarLocal()) {
      void this.router.navigateByUrl('/caja');
      return;
    }
    this.api.configuracionLocal().subscribe({
      next: (r) => {
        this.form = { ...r, recalcularPrecios: false };
        this.original = { factorGanancia: r.factorGanancia, iva: r.iva };
      },
      error: (e) => (this.error = this.mensajeError(e, 'No se pudo cargar la configuración.'))
    });
    this.api.plantillasCartel().subscribe({
      next: (r) => (this.plantillas = r),
      error: (e) => (this.error = this.mensajeError(e, 'No se pudieron cargar las plantillas de cartel.'))
    });
    const aviso = this.ruta.snapshot.queryParamMap.get('mp');
    if (aviso === 'ok') this.mensaje = 'Mercado Pago conectado.';
    if (aviso === 'error') this.error = 'No se pudo conectar Mercado Pago.';
    this.cargarMp();
    void this.impresora.verificarPuertoGuardado();
    this.elegirNavegadorAtajo(navegadorActual());
  }

  async elegirPuertoImpresora(): Promise<void> {
    this.mensajeImpresora = '';
    this.errorImpresora = '';
    const ok = await this.impresora.elegirPuerto();
    if (ok) this.mensajeImpresora = 'Puerto guardado en esta PC. Tocá "Ticket de prueba" para confirmar que imprime.';
  }

  async probarImpresora(): Promise<void> {
    this.mensajeImpresora = '';
    this.errorImpresora = '';
    this.probandoImpresora = true;
    try {
      await this.impresora.imprimirPrueba(this.form.nombreLocal || this.sesion.nombreLocal(), this.form.formatoTicket);
      this.mensajeImpresora = 'Ticket de prueba enviado.';
    } catch {
      this.errorImpresora = 'No se pudo imprimir en ese puerto. Verificá que la ticketera esté encendida y sea el puerto correcto.';
    } finally {
      this.probandoImpresora = false;
    }
  }

  async quitarPuertoImpresora(): Promise<void> {
    this.mensajeImpresora = '';
    this.errorImpresora = '';
    await this.impresora.olvidarPuerto();
    this.mensajeImpresora = 'Puerto desconectado.';
  }

  abrirInstructivoAtajo(): void {
    this.instructivoAtajo = true;
    setTimeout(() => document.getElementById('atajo-ticket')?.scrollIntoView({ behavior: 'smooth', block: 'start' }));
  }

  elegirNavegadorAtajo(navegador: string): void {
    this.navegadorAtajo = esNavegadorAtajo(navegador) ? navegador : 'chrome';
    this.rutaNavegador = RUTAS_NAVEGADOR[this.navegadorAtajo];
    this.comandoCopiado = false;
  }

  comandoAtajo(): string {
    const origen = typeof location === 'undefined' ? 'https://tiendacaja.io' : location.origin;
    return `"${this.rutaNavegador.trim()}" --kiosk-printing ${origen}/caja`;
  }

  async copiarComandoAtajo(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.comandoAtajo());
      this.comandoCopiado = true;
    } catch {
      this.comandoCopiado = false;
    }
  }

  puestos(): number[] {
    return Array.from({ length: Math.max(1, Number(this.form.cantidadCajas) || 1) }, (_, i) => i + 1);
  }

  puesto(nro: number) {
    return this.mpPuestos.find((p) => p.nroCaja === nro);
  }

  lector(nro: number, valor: string): void {
    this.lectores[nro] = valor;
  }

  opcionesLector(nro: number): LectorMercadoPagoDto[] {
    const actual = this.lectores[nro] ?? '';
    if (!actual || this.lectoresMp.some((l) => l.id === actual)) return this.lectoresMp;
    const partes = actual.split('__');
    return [{ id: actual, serial: partes[partes.length - 1] || actual, modelo: '', modo: '' }, ...this.lectoresMp];
  }

  etiquetaLector(lec: LectorMercadoPagoDto): string {
    const modo = (lec.modo || '').trim().toUpperCase();
    if (modo === 'PDV') return `${lec.serial} · PDV (integrado)`;
    if (modo === 'SELF_SERVICE') return `${lec.serial} · autoservicio`;
    if (modo === 'STANDALONE') return `${lec.serial} · sin integrar`;
    return modo ? `${lec.serial} · ${lec.modo}` : `${lec.serial} · no aparece en la cuenta conectada`;
  }

  cargarLectores(): void {
    if (!this.mpVinculadaPoint || this.cargandoLectores) return;
    this.cargandoLectores = true;
    this.api.lectoresMercadoPago().subscribe({
      next: (r) => {
        this.lectoresMp = r;
        this.lectoresCargados = true;
        this.cargandoLectores = false;
      },
      error: (e) => {
        this.cargandoLectores = false;
        this.error = this.mensajeError(e, 'No se pudieron listar los lectores de Mercado Pago.');
      }
    });
  }

  conectarMp(app: 'mostrador' | 'point' = 'mostrador'): void {
    this.api.conectarMercadoPago(app).subscribe({
      next: (r) => { window.location.href = r.url; },
      error: (e) => (this.error = this.mensajeError(e, 'No se pudo iniciar la conexión.'))
    });
  }

  prepararPuesto(nro: number): void {
    this.api.prepararPuestoMercadoPago(nro).subscribe({
      next: () => {
        this.error = '';
        this.mensaje = `QR del puesto ${nro} listo.`;
        this.cargarMp();
      },
      error: (e) => (this.error = this.mensajeError(e, 'No se pudo preparar el puesto.'))
    });
  }

  guardarLector(nro: number): void {
    const nroPuesto = nro;
    const id = this.lectores[nro] ?? this.puesto(nro)?.idLector ?? '';
    this.api.guardarLectorMercadoPago(nro, id).subscribe({
      next: (r) => {
        this.error = '';
        this.mensaje = r.activado
          ? `Lector del puesto ${nroPuesto} guardado. Reiniciá el Point para que tome el modo PDV.`
          : `Lector del puesto ${nroPuesto} guardado.`;
        this.cargarMp();
      },
      error: (e) => (this.error = this.mensajeError(e, 'No se pudo guardar el lector.'))
    });
  }

  private cargarMp(): void {
    this.api.cuentaMercadoPago().subscribe({
      next: (r) => {
        this.mpVinculada = r.vinculada;
        this.mpVinculadaPoint = r.vinculadaPoint;
        this.mpPuestos = r.puestos;
        this.lectores = Object.fromEntries(r.puestos.map((p) => [p.nroCaja, p.idLector]));
        if (r.vinculadaPoint) this.cargarLectores();
      }
    });
  }

  subirPlantilla(tamano: TamanoCartel, evento: Event): void {
    const input = evento.target as HTMLInputElement;
    const archivo = input.files?.[0];
    input.value = '';
    if (!archivo) return;
    if (archivo.size > 1024 * 1024) {
      this.error = 'La imagen no puede superar 1 MB.';
      return;
    }
    const lector = new FileReader();
    lector.onload = () => {
      this.api.subirPlantillaCartel(tamano, String(lector.result)).subscribe({
        next: (r) => {
          this.plantillas = { ...this.plantillas, [tamano]: r.plantilla };
          this.error = '';
          this.mensaje = `Plantilla ${tamano} guardada.`;
        },
        error: (e) => (this.error = this.mensajeError(e, 'No se pudo subir la plantilla.'))
      });
    };
    lector.readAsDataURL(archivo);
  }

  quitarPlantilla(tamano: TamanoCartel): void {
    this.api.quitarPlantillaCartel(tamano).subscribe({
      next: () => {
        this.plantillas = { ...this.plantillas, [tamano]: null };
        this.error = '';
        this.mensaje = `Cartel ${tamano}: vuelve a la plantilla genérica.`;
      },
      error: (e) => (this.error = this.mensajeError(e, 'No se pudo quitar la plantilla.'))
    });
  }

  async guardar(): Promise<void> {
    if (!this.form.nombreLocal.trim() || this.form.factorGanancia <= 0 || this.form.factorGananciaSector <= 0 || this.form.factorGananciaGenerico <= 0 || this.form.iva < 0 || this.form.umbralStockBajo < 0 || this.form.cantidadCajas < 1 || this.form.cantidadCajas > 50) {
      this.error = 'Revisá los valores de configuración.';
      return;
    }
    const cambioPrecios = this.form.factorGanancia !== this.original.factorGanancia || this.form.iva !== this.original.iva;
    const recalcular = cambioPrecios && await this.dialogo.confirmar('Cambiaste el factor o el IVA. ¿Querés actualizar los precios de los productos?', 'Sí', 'No');
    const eraPrimera = this.sesion.rol() === 'dueno' && !this.sesion.configuracionGuardada();
    this.erroresCampo = {};
    this.api.guardarConfiguracionLocal({ ...this.form, recalcularPrecios: recalcular }).subscribe({
      next: (r) => {
        this.original = { factorGanancia: this.form.factorGanancia, iva: this.form.iva };
        this.sesion.marcarConfiguracionGuardada();
        this.error = '';
        if (eraPrimera) {
          void this.router.navigateByUrl('/caja');
          return;
        }
        this.mensaje = r.recalculados > 0 ? `Configuración guardada. Productos actualizados: ${r.recalculados}.` : 'Configuración guardada.';
      },
      error: (e) => {
        this.erroresCampo = mapaErrores(e);
        this.error = errorRestante(e, 'No se pudo guardar la configuración.', ['nombreLocal', 'umbralStockBajo', 'cantidadCajas']);
      }
    });
  }

  guardarDolares(): void {
    this.guardandoDolar = true;
    this.error = '';
    this.mensaje = '';
    this.api.guardarConfiguracionDolares(this.usaPreciosDolares, Number(this.cotizacionDolar) || 0).subscribe({
      next: (r) => {
        this.guardandoDolar = false;
        this.usaPreciosDolares = r.usaPreciosDolares;
        this.cotizacionDolar = r.cotizacionDolar;
        this.mensaje = r.actualizados > 0
          ? `Dólar guardado · ${r.actualizados} productos actualizados.`
          : 'Configuración de dólares guardada.';
      },
      error: (e) => {
        this.guardandoDolar = false;
        this.error = this.mensajeError(e, 'No se pudo guardar la cotización.');
      }
    });
  }

  private mensajeError(error: { error?: unknown }, defecto: string): string {
    return textoErrorApi(error, defecto);
  }
}

type NavegadorAtajo = 'chrome' | 'edge' | 'brave' | 'opera';

const RUTAS_NAVEGADOR: Record<NavegadorAtajo, string> = {
  chrome: 'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe',
  edge: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
  brave: 'C:\\Program Files\\BraveSoftware\\Brave-Browser\\Application\\brave.exe',
  opera: 'C:\\Program Files\\Opera\\opera.exe'
};

function esNavegadorAtajo(valor: string): valor is NavegadorAtajo {
  return valor === 'chrome' || valor === 'edge' || valor === 'brave' || valor === 'opera';
}

function navegadorActual(): NavegadorAtajo {
  const ua = navigator.userAgent;
  if (ua.includes('Edg/')) return 'edge';
  if (ua.includes('OPR/') || ua.includes('Opera')) return 'opera';
  if (ua.includes('Brave') || (navigator as Navigator & { brave?: unknown }).brave) return 'brave';
  return 'chrome';
}
