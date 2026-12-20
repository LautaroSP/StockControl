import { Component, NgZone, OnDestroy, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { ApiService, PlanPublico } from '../servicios/api.service';
import { montarCaptcha } from '../servicios/turnstile';
import { TemaService } from '../servicios/tema.service';
import { TemaComponent } from '../tema.component';

const PANTALLAS = [
  'El carrito',
  'Cargar un producto',
  'Estadísticas',
  'Cargar un empleado',
  'El abono con Mercado Pago'
];

/** URL o ID de YouTube del video del landing. Vacío = no se muestra el reproductor. */
const VIDEO_LANDING = 'https://www.youtube.com/watch?v=OtrlZUFHYI8';

@Component({
    selector: 'sc-landing',
    imports: [FormsModule, RouterLink, TemaComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <div class="landing">
      <nav class="landing-nav">
        <a class="brand" href="#inicio">
          <strong>TiendaCaja</strong>
          <span>Punto de venta, stock y tienda online</span>
        </a>
        <div class="nav-public">
          <a class="enlace" href="#contacto">Contacto</a>
          <a class="btn btn-ghost" routerLink="/login">Entrar</a>
          <a class="btn btn-primary" routerLink="/registro">Registrate</a>
          <sc-tema [fijo]="false" />
        </div>
      </nav>

      <main id="inicio">
        <section class="hero">
          <div>
            <h1>Controlá tu negocio desde un solo lugar.</h1>
            @if (videoEmbed) {
              <div class="hero-video">
                <iframe
                  [src]="videoEmbed"
                  title="TiendaCaja en acción"
                  loading="lazy"
                  allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share"
                  referrerpolicy="strict-origin-when-cross-origin"
                  allowfullscreen
                ></iframe>
              </div>
            }
            <p class="lead">
              Administrá tus ventas, stock, empleados y cuentas pendientes.
              Cobrá con Mercado Pago y ofrecé tus productos desde tu propia tienda online.
            </p>
            <ul class="promesas">
              <li>7 días gratis</li>
              <li>Sin instalar nada</li>
              <li>Desde PC o celular</li>
            </ul>
            <div class="row" style="margin-top:18px">
              <a class="btn btn-primary" routerLink="/registro" style="padding:12px 16px;font-size:15px">Crear cuenta gratis</a>
              <a class="btn" href="#recorrido">Ver cómo funciona</a>
            </div>
            <p class="meta" style="margin-top:14px">Un local durante la prueba. Después elegís el plan.</p>
          </div>

          <div class="reel" id="recorrido" tabindex="0" aria-roledescription="carrusel" aria-label="Recorrido de la app"
               (keydown)="tecla($event)" (pointerdown)="punteroAbajo($event)" (pointerup)="punteroArriba($event)">
            <div class="reel-marco">
              <div class="reel-bar">
                <span>{{ titulo }}</span>
                <span>Tu local</span>
              </div>
              <div class="reel-vista">
                <div class="reel-track" [style.transform]="'translateX(-' + indice * 100 + '%)'">
                  <article class="slide" [inert]="indice !== 0">
                    <div class="slide-app">
                      <div class="linea"><span>Código + Enter</span><span class="meta">Caja 1</span></div>
                      <div class="linea"><div><b>Coca 500</b><div class="meta">1 × $ 2.500</div></div><span class="num">$ 2.500</span></div>
                      <div class="linea"><div><b>Pan lacteal</b><div class="meta">1 × $ 1.800</div></div><span class="num">$ 1.800</span></div>
                      <div class="linea"><div><b>Agua 2 L</b><div class="meta">1 × $ 1.600</div></div><span class="num">$ 1.600</span></div>
                      <div class="total-box">
                        <div><div class="lbl">Ítems</div><div>3</div></div>
                        <div><div class="lbl">Total</div><div class="val">$ 5.900</div></div>
                      </div>
                      <button class="btn btn-charge" type="button">Cobrar</button>
                    </div>
                  </article>
                  <article class="slide" [inert]="indice !== 1">
                    <div class="slide-app">
                      <div class="campo-fijo">Código <span>7790895001234</span></div>
                      <div class="campo-fijo">Nombre <span>Coca 500</span></div>
                      <div class="campo-fijo">Costo <span>$ 1.000</span></div>
                      <p class="hint" style="margin:0">Precio = costo × factor de ganancia × IVA</p>
                      <div class="precio-listo">
                        <span>Precio de venta</span>
                        <strong>$ 1.996,50</strong>
                      </div>
                      <p class="meta" style="margin:0">Factor 1,65 · IVA 1,21</p>
                      <button class="btn btn-primary" type="button">Guardar producto</button>
                    </div>
                  </article>
                  <article class="slide" [inert]="indice !== 2">
                    <div class="slide-app">
                      <div class="slide-kpis">
                        <div class="panel kpi"><div class="n">$ 3.359.600</div><div class="l">Vendido en el mes</div></div>
                        <div class="panel kpi"><div class="n">1.842</div><div class="l">Tickets</div></div>
                        <div class="panel kpi"><div class="n">$ 1.825</div><div class="l">Ticket promedio</div></div>
                        <div class="panel kpi"><div class="n">$ 980.000</div><div class="l">Margen</div></div>
                      </div>
                      <div class="linea"><div><b>Coca 500</b><div class="meta">420 unidades</div></div><span class="num">$ 1.050.000</span></div>
                      <div class="linea"><div><b>Pan lacteal</b><div class="meta">156 unidades</div></div><span class="num">$ 280.800</span></div>
                      <div class="bar-row"><span>Efectivo</span><div class="bar"><b style="width:55%"></b></div></div>
                      <div class="bar-row"><span>Mercado Pago</span><div class="bar"><b style="width:33%"></b></div></div>
                    </div>
                  </article>
                  <article class="slide" [inert]="indice !== 3">
                    <div class="slide-app">
                      <div class="linea">
                        <div><b>Ana López</b><div class="meta">ana · este local</div></div>
                        <span class="badge">Activa</span>
                      </div>
                      <div class="campo-fijo">Nombre <span>Pedro Ruiz</span></div>
                      <div class="campo-fijo">Usuario <span>pedro</span></div>
                      <div class="campo-fijo">Contraseña <span>••••••</span></div>
                      <p class="hint" style="margin:0">Los empleados no se cobran aparte. Pueden cobrar y no cambian precios.</p>
                      <button class="btn btn-primary" type="button">Guardar empleado</button>
                    </div>
                  </article>
                  <article class="slide" [inert]="indice !== 4">
                    <div class="slide-app">
                      <p class="meta" style="margin:0">Abono de este local</p>
                      <div class="marca-mp">
                        <img class="logo-mp logo-mp-color" src="mercadopago.svg" alt="Mercado Pago" />
                        <img class="logo-mp logo-mp-pluma" src="mercadopago-claro.svg" alt="Mercado Pago" />
                      </div>
                      <p style="margin:0">Elegís el mes, el año o una promo, si hay.</p>
                      <div class="banner" style="margin:0">
                        Antes, 7 días gratuitos. El primer cobro es cuando termina la prueba.
                      </div>
                      <a class="btn btn-primary" routerLink="/registro">Pagar con Mercado Pago</a>
                    </div>
                  </article>
                </div>
              </div>
            </div>
            <div class="reel-controles">
              <button class="btn" type="button" (click)="ir(indice - 1)">Anterior</button>
              <div class="puntos" role="tablist" aria-label="Pantallas">
                @for (nombre of pantallas; track nombre; let i = $index) {
                  <button type="button" [attr.aria-label]="nombre" [attr.aria-current]="i === indice ? 'true' : null" (click)="ir(i)"></button>
                }
              </div>
              <button class="btn" type="button" (click)="ir(indice + 1)">Siguiente</button>
            </div>
            <p class="caption">Pasá las pantallas: el carrito, un producto, las estadísticas, un empleado y el abono.</p>
          </div>
        </section>

        <section class="features" aria-label="Qué incluye">
          <h2 class="features-titulo">Sistema de caja, gestor de stock y tienda online</h2>
          <article class="panel feat feat-principal">
            <h3>Caja</h3>
            <p>El carrito del mostrador: código, cantidades y total. Cobrá en efectivo o con Mercado Pago. Al cerrar la caja queda el resumen del turno.</p>
          </article>
          <article class="panel feat feat-principal">
            <h3>Stock</h3>
            <p>Cada producto tiene costo, precio y stock. Al cobrar, el stock baja. Si lo dejás rígido, no se vende lo que no hay.</p>
          </article>
          <article class="panel feat feat-principal">
            <h3>Tienda online</h3>
            <p>Una página con tu catálogo, el mapa y los pedidos. Está incluida en el abono. Solo se cobra una gestión por cada pedido concretado.</p>
          </article>
          <article class="panel feat">
            <div class="marca-mp">
              <img class="logo-mp logo-mp-color" src="mercadopago.svg" alt="Mercado Pago" />
              <img class="logo-mp logo-mp-pluma" src="mercadopago-claro.svg" alt="Mercado Pago" />
            </div>
            <h3>Pasarela de pago</h3>
            <p>En el mostrador generás un QR para esa venta, cobrás con el Point o dejás un QR impreso en el puesto. Conectás la cuenta del local una vez. Ese dinero es de la venta, aparte del abono.</p>
          </article>
          <article class="panel feat">
            <h3>Ofertas y combos</h3>
            <p>Descuentos por fecha, llevás 3 y pagás 2, y combos de varios productos. La caja los aplica sola.</p>
          </article>
          <article class="panel feat">
            <h3>Cuentas pendientes</h3>
            <p>El cliente se lleva la mercadería y paga después. Ves cuánto debe cada uno y cobrás de a partes.</p>
          </article>
          <article class="panel feat">
            <h3>Balanza</h3>
            <p>Para lo que se vende por kilo: el peso por el precio por kilo entra al carrito.</p>
          </article>
          <article class="panel feat">
            <h3>Todos tus locales</h3>
            <p>Gestionás los locales que tengas desde un solo lugar. Creás cuentas de empleados o de socios.</p>
          </article>
          <article class="panel feat">
            <h3>Un local, los empleados que necesites</h3>
            <p>La prueba es de un local. Otro local es otro abono. Los empleados no se cobran aparte.</p>
          </article>
          <article class="panel feat">
            <h3>Estadísticas y cierre de caja</h3>
            <p>Ves lo vendido, los tickets y el margen. Al cerrar la caja queda el resumen del turno.</p>
          </article>
          <article class="panel feat">
            <h3>Proveedores</h3>
            <p>Cargás a quién le comprás, con teléfono y tipo de productos.</p>
          </article>
          <article class="panel feat">
            <h3>Modo claro y modo oscuro</h3>
            <p>Elegís el fondo claro o el oscuro. Si no elegiste, sigue el de tu celular o tu compu.</p>
          </article>
          <article class="panel feat">
            <h3>Desde el celular</h3>
            <p>La caja, los productos y el resto se abren en el navegador del teléfono. No hace falta instalar nada.</p>
          </article>
        </section>

        <section class="bloque" id="tienda">
          <h2>Tu negocio también está abierto en Internet.</h2>
          <p class="lead" style="margin-top:0">La tienda online es gratis. Viene con el abono del local y no se cobra aparte.</p>
          <ul class="plan-lista">
            <li>Catálogo de productos.</li>
            <li>Pedidos desde el celular.</li>
            <li>Retiro en el local o envío.</li>
            <li>Medios de pago disponibles.</li>
            <li>Información y ubicación del comercio.</li>
          </ul>
          <p>Por cada pedido concretado hay una gestión de $ 500. El dueño elige si la paga él o el comprador. Un pedido cancelado no la paga. Si el pedido es menor que $ 500, la gestión es el importe del pedido.</p>
          <p class="meta">Así la ve quien compra. Los datos de abajo son de ejemplo.</p>
          <div class="muestra" aria-hidden="true">
            <div class="muestra-cabecera">
              <strong>Almacén del barrio</strong>
              <span class="btn btn-primary">$ 4.100</span>
            </div>
            <div class="muestra-datos">
              <div class="panel pad muestra-presentacion">
                <svg class="muestra-logo" viewBox="0 0 88 88" aria-hidden="true">
                  <rect width="88" height="88" rx="16" fill="#2a6b52" />
                  <path d="M16 38h56l-6 8H22z" fill="#f4efe4" />
                  <rect x="24" y="46" width="40" height="24" rx="2" fill="#fff" />
                  <rect x="40" y="46" width="8" height="24" fill="#2a6b52" />
                </svg>
                <p><strong>Dirección:</strong> Calle Falsa 123</p>
                <p><strong>Horario:</strong> Lunes a sábado de 9 a 20</p>
                <p>Solo retiro en el local.</p>
                <span class="row">
                  <span class="btn btn-primary">WhatsApp</span>
                  <span class="btn">Instagram</span>
                </span>
              </div>
              <div class="panel muestra-mapa">
                <svg class="mapa-dibujo" viewBox="0 0 320 180" role="img" aria-label="Mapa de ejemplo">
                  <rect width="320" height="180" fill="#c9d7c4" />
                  <path d="M0 36h320M0 92h320M0 148h320M64 0v180M160 0v180M248 0v180" stroke="#f7f3ea" stroke-width="14" />
                  <path d="M168 58c-14 0-26 12-26 26 0 20 26 42 26 42s26-22 26-42c0-14-12-26-26-26z" fill="#2a6b52" />
                  <circle cx="168" cy="84" r="7" fill="#fff" />
                </svg>
                <span class="btn">Cómo llegar</span>
              </div>
            </div>
            <div class="muestra-productos">
              <div class="panel muestra-producto">
                <svg class="muestra-foto" viewBox="0 0 120 150" aria-hidden="true">
                  <rect width="120" height="150" rx="8" fill="#f4efe4" />
                  <rect x="48" y="16" width="24" height="12" rx="2" fill="#2a6b52" />
                  <path d="M44 28h32l8 20v74a8 8 0 0 1-8 8H44a8 8 0 0 1-8-8V48z" fill="#c23b3b" />
                  <rect x="40" y="62" width="40" height="30" rx="3" fill="#fff" />
                </svg>
                <strong>Gaseosa 500</strong>
                <span>$ 2.500</span>
                <span class="btn btn-primary">Agregar</span>
              </div>
              <div class="panel muestra-producto">
                <svg class="muestra-foto" viewBox="0 0 120 150" aria-hidden="true">
                  <rect width="120" height="150" rx="8" fill="#e7f2fb" />
                  <rect x="50" y="14" width="20" height="14" rx="2" fill="#6aa8d6" />
                  <path d="M42 28h36l6 16v76a10 10 0 0 1-10 10H46a10 10 0 0 1-10-10V44z" fill="#7ec8e3" />
                  <rect x="46" y="64" width="28" height="24" fill="#fff" opacity=".85" />
                </svg>
                <strong>Agua 2 L</strong>
                <span>$ 1.600</span>
                <span class="btn btn-primary">Agregar</span>
              </div>
              <div class="panel muestra-producto">
                <svg class="muestra-foto" viewBox="0 0 120 150" aria-hidden="true">
                  <rect width="120" height="150" rx="8" fill="#f8efe0" />
                  <ellipse cx="60" cy="92" rx="42" ry="30" fill="#e2b56a" />
                  <path d="M22 92c10-28 26-42 38-42s28 14 38 42" fill="#c9843a" />
                </svg>
                <strong>Pan lactal</strong>
                <span>$ 1.800</span>
                <span class="btn">1</span>
              </div>
            </div>
          </div>
        </section>

        @if (mostrarTiendasCerca) {
        <section class="bloque" id="cerca">
          <h2>Buscá la tienda más cercana</h2>
          <p class="lead" style="margin-top:0">Elegís dónde estás y ves los locales abiertos, del más cercano al más lejos.</p>
          <div class="muestra" aria-hidden="true">
            <svg class="mapa-dibujo" viewBox="0 0 640 200" role="img" aria-label="Mapa del buscador de tiendas">
              <rect width="640" height="200" fill="#c9d7c4" />
              <path d="M0 40h640M0 100h640M0 160h640M90 0v200M220 0v200M360 0v200M500 0v200" stroke="#f7f3ea" stroke-width="16" />
              <circle cx="230" cy="108" r="8" fill="#2a6b52" />
              <circle cx="370" cy="72" r="8" fill="#2a6b52" />
              <circle cx="490" cy="130" r="8" fill="#b33a2b" />
            </svg>
            <div class="muestra-buscar">Buscar un producto</div>
            <div class="muestra-radios">
              <span class="btn">2 km</span>
              <span class="btn btn-primary">5 km</span>
              <span class="btn">10 km</span>
              <span class="btn">25 km</span>
            </div>
            <div class="muestra-fichas">
              <div class="panel ficha-muestra">
                <svg class="muestra-logo" viewBox="0 0 88 88" aria-hidden="true">
                  <rect width="88" height="88" rx="16" fill="#2a6b52" />
                  <path d="M16 38h56l-6 8H22z" fill="#f4efe4" />
                  <rect x="24" y="46" width="40" height="24" rx="2" fill="#fff" />
                  <rect x="40" y="46" width="8" height="24" fill="#2a6b52" />
                </svg>
                <strong>Almacén del barrio</strong>
                <span>0,4 km</span>
                <span>Calle Falsa 123</span>
                <span class="meta">Lunes a sábado de 9 a 20</span>
                <span>Solo retiro</span>
              </div>
              <div class="panel ficha-muestra">
                <svg class="muestra-logo" viewBox="0 0 88 88" aria-hidden="true">
                  <rect width="88" height="88" rx="16" fill="#c9843a" />
                  <rect x="34" y="18" width="20" height="10" rx="2" fill="#fff" />
                  <path d="M28 28h32l-4 40H32z" fill="#fff" />
                  <rect x="36" y="40" width="16" height="10" fill="#c9843a" />
                </svg>
                <strong>Kiosco Norte</strong>
                <span>1,2 km</span>
                <span>Av. Inventada 450</span>
                <span class="meta">Todos los días de 8 a 22</span>
                <span>Envía</span>
              </div>
            </div>
          </div>
          <a class="btn btn-primary" routerLink="/tiendas" style="margin-top:14px">Ver tiendas cerca</a>
        </section>
        }

        <section class="bloque" id="precio">
          <p class="eyebrow">Planes</p>
          <h2>Contratá un plan.</h2>
          <div class="planes">
            @for (p of planes; track p.id) {
              <article class="panel pad plan">
                <p class="eyebrow">{{ etiquetaPlan(p.tipo) }}</p>
                <h3>{{ p.nombre }}</h3>
                <div class="price">
                  @if (p.precioDespues > p.precioMes) {
                    <s class="precio-tachado">$ {{ pesos(p.precioDespues) }}</s>
                  }
                  $ {{ pesos(p.precioMes) }} <small>/ mes</small>
                </div>
                <p>{{ p.bajada }}</p>
                <ul class="plan-lista">
                  <li>Caja y control de stock.</li>
                  <li>Empleados, sin cargo extra.</li>
                  <li>Tienda online incluida.</li>
                  <li>Cobro con Mercado Pago en el mostrador.</li>
                </ul>
                <a class="btn btn-primary" routerLink="/registro">Registrate</a>
              </article>
            }
          </div>
          <p>La tienda no suma otro abono. Por cada pedido concretado se cobra una gestión de $ 500, y el dueño elige si la paga él o el comprador.</p>
          <p>Otro local es otro abono, sin prueba. Si el abono vence, ese local no puede cobrar hasta renovarlo. También se puede hablar con <a href="#contacto">ventas</a>.</p>
        </section>

        <section class="bloque" id="contacto">
          <div class="contacto-publico">
            <div>
              <h2>Contacto</h2>
              <p class="lead" style="margin-top:0">Escribinos por la prueba, el abono o el uso de la caja. Usamos tu nombre, mail y mensaje solo para contestarte.</p>
              @if (url) {
                <p><a [href]="url">{{ telefono }}</a></p>
              } @else if (contactoCargado) {
                <p class="meta">Todavía no hay un teléfono de ventas.</p>
              }
              @if (email) {
                <p><a [href]="'mailto:' + email">{{ email }}</a></p>
              }
            </div>
            @if (formularioActivo) {
              <form class="panel pad" (ngSubmit)="enviar()">
                <label class="field">Nombre <input class="wide" type="text" name="nombre" maxlength="120" autocomplete="name" [(ngModel)]="nombre" /></label>
                <label class="field">Correo <input class="wide" type="email" name="correo" maxlength="200" autocomplete="email" [(ngModel)]="correo" /></label>
                <label class="field">Mensaje <textarea class="wide" name="mensaje" rows="4" maxlength="2000" [(ngModel)]="mensaje"></textarea></label>
                <input type="hidden" name="apertura" [(ngModel)]="apertura" />
                <input class="campo-oculto" type="text" name="sitio" [(ngModel)]="sitio" tabindex="-1" autocomplete="off" aria-hidden="true" />
                @if (captchaActivo) {
                  <div id="captcha-landing" class="captcha"></div>
                }
                <button class="btn btn-primary wide" type="submit" [disabled]="enviando || (captchaActivo && !captcha)">{{ enviando ? 'Enviando...' : 'Enviar' }}</button>
                @if (aviso) { <p class="meta">{{ aviso }}</p> }
                @if (error) { <p class="error">{{ error }}</p> }
              </form>
            } @else {
              <p class="meta">El formulario está desactivado. Escribinos por teléfono o por mail.</p>
            }
          </div>
        </section>
      </main>

      <footer class="site-foot" id="terminos">
        <h2>Términos y condiciones</h2>
        <div class="terminos">
          <p>TiendaCaja es el servicio de caja, stock y tienda online. La prueba dura 7 días, en un local. Después se abona el plan publicado arriba: el mes o el año. Una promo, si está publicada, se elige al pagar. La tienda está incluida: cada pedido concretado tiene una gestión de $ 500, a cargo del dueño o del comprador.</p>
          <p><a routerLink="/terminos">Leer los términos</a> y la <a routerLink="/privacidad">política de privacidad</a>.</p>
        </div>
        <div class="foot-row">
          <span>TiendaCaja · Argentina</span>
          <nav aria-label="Pie">
            <a routerLink="/registro">Registrate</a>
            <a routerLink="/login">Entrar</a>
            <a routerLink="/sobre-nosotros">Sobre nosotros</a>
            <a routerLink="/preguntas">Preguntas frecuentes</a>
            <a href="#contacto">Contacto</a>
            <a routerLink="/terminos">Términos</a>
            <a routerLink="/privacidad">Privacidad</a>
            <a routerLink="/arrepentimiento">Botón de arrepentimiento</a>
            <a href="https://www.argentina.gob.ar/economia/industria-y-comercio/defensadelconsumidor" target="_blank" rel="noopener">Defensa del consumidor</a>
          </nav>
        </div>
      </footer>
    </div>
  `
})
export class LandingComponent implements OnInit, OnDestroy {
  readonly pantallas = PANTALLAS;
  readonly mostrarTiendasCerca = false;
  readonly videoEmbed: SafeResourceUrl | null;
  indice = 0;
  planes: PlanPublico[] = [];
  telefono = '';
  email = '';
  url: string | null = null;
  contactoCargado = false;
  formularioActivo = true;
  nombre = '';
  correo = '';
  mensaje = '';
  sitio = '';
  apertura = '';
  captcha = '';
  captchaActivo = false;
  enviando = false;
  aviso = '';
  error = '';
  private origen: number | null = null;
  private reloj: ReturnType<typeof setInterval> | null = null;
  private readonly tituloAnterior = document.title;

  private limpiarCaptcha: (() => void) | null = null;

  constructor(
    private readonly api: ApiService,
    private readonly tema: TemaService,
    private readonly zona: NgZone,
    sanitizer: DomSanitizer
  ) {
    if (tema.elegido()) tema.aplicar();
    else tema.mostrar('oscuro');
    const id = idYoutube(VIDEO_LANDING);
    this.videoEmbed = id
      ? sanitizer.bypassSecurityTrustResourceUrl(`https://www.youtube-nocookie.com/embed/${id}`)
      : null;
  }

  get titulo(): string {
    return this.pantallas[this.indice];
  }

  etiquetaPlan(tipo: string): string {
    if (tipo === 'anual') return 'Plan anual';
    if (tipo === 'promo') return 'Promo';
    return 'Plan mensual';
  }

  pesos(n: number): string {
    return Math.trunc(n).toLocaleString('es-AR');
  }

  ngOnInit(): void {
    document.title = 'TiendaCaja — punto de venta, stock y tienda online';
    this.api.contactoVentas().subscribe({
      next: (r) => {
        this.telefono = r.telefono;
        this.email = r.email;
        this.url = r.url;
        this.formularioActivo = r.formularioActivo;
        this.apertura = r.apertura ?? '';
        this.contactoCargado = true;
      },
      error: () => (this.contactoCargado = true)
    });
    this.api.planes().subscribe({
      next: (planes) => (this.planes = planes),
      error: () => (this.planes = [])
    });
    this.api.captchaRegistro().subscribe({
      next: (r) => {
        if (!r.siteKey) return;
        this.captchaActivo = true;
        setTimeout(() => {
          this.limpiarCaptcha = montarCaptcha(this.zona, 'captcha-landing', r.siteKey!, (token) => { this.captcha = token; });
        });
      }
    });
    if (!this.tema.elegido() && !window.matchMedia('(prefers-reduced-motion: reduce)').matches)
      this.reloj = setInterval(() => this.alternarTema(), 8000);
  }

  ngOnDestroy(): void {
    this.limpiarCaptcha?.();
    if (this.reloj) clearInterval(this.reloj);
    document.documentElement.classList.remove('tema-suave');
    document.title = this.tituloAnterior;
    this.tema.aplicar();
  }

  enviar(): void {
    if (!this.nombre.trim() || !this.correo.trim() || !this.mensaje.trim()) {
      this.error = 'Completá nombre, correo y mensaje.';
      this.aviso = '';
      return;
    }
    this.enviando = true;
    this.error = '';
    this.api.enviarContacto({
      nombre: this.nombre.trim(),
      correo: this.correo.trim(),
      mensaje: this.mensaje.trim(),
      sitio: this.sitio,
      apertura: this.apertura,
      captcha: this.captcha
    }).subscribe({
      next: () => {
        this.nombre = '';
        this.correo = '';
        this.mensaje = '';
        this.sitio = '';
        this.captcha = '';
        this.enviando = false;
        this.aviso = 'Mensaje enviado.';
      },
      error: (e) => {
        this.enviando = false;
        this.aviso = '';
        this.error = e.status === 429
          ? 'Demasiados envíos. Probá de nuevo en unos minutos.'
          : typeof e.error === 'string' ? e.error : 'No se pudo enviar el mensaje.';
      }
    });
  }

  ir(n: number): void {
    this.indice = (n + this.pantallas.length) % this.pantallas.length;
  }

  tecla(evento: KeyboardEvent): void {
    if (evento.key === 'ArrowLeft') this.ir(this.indice - 1);
    if (evento.key === 'ArrowRight') this.ir(this.indice + 1);
  }

  punteroAbajo(evento: PointerEvent): void {
    if ((evento.target as HTMLElement).closest('button, a')) return;
    this.origen = evento.clientX;
  }

  punteroArriba(evento: PointerEvent): void {
    if (this.origen == null) return;
    const delta = evento.clientX - this.origen;
    if (delta > 48) this.ir(this.indice - 1);
    if (delta < -48) this.ir(this.indice + 1);
    this.origen = null;
  }

  private alternarTema(): void {
    if (this.tema.elegido()) {
      if (this.reloj) clearInterval(this.reloj);
      this.reloj = null;
      return;
    }
    const html = document.documentElement;
    html.classList.add('tema-suave');
    this.tema.mostrar(this.tema.tema() === 'oscuro' ? 'claro' : 'oscuro');
    window.setTimeout(() => html.classList.remove('tema-suave'), 1100);
  }
}

function idYoutube(entrada: string): string | null {
  const valor = entrada.trim();
  if (!valor) return null;
  if (/^[\w-]{11}$/.test(valor)) return valor;
  try {
    const url = new URL(valor);
    if (url.hostname.includes('youtu.be')) {
      const id = url.pathname.split('/').filter(Boolean)[0];
      return id && /^[\w-]{11}$/.test(id) ? id : null;
    }
    const v = url.searchParams.get('v');
    if (v && /^[\w-]{11}$/.test(v)) return v;
    const partes = url.pathname.split('/').filter(Boolean);
    const i = partes.findIndex((p) => p === 'embed' || p === 'shorts' || p === 'live');
    if (i >= 0 && partes[i + 1] && /^[\w-]{11}$/.test(partes[i + 1])) return partes[i + 1];
  } catch {
    return null;
  }
  return null;
}
