import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AjusteBanner, ApiService, ConfiguracionTiendaDto, ImagenTiendaDto, LugarEncontradoDto, ProductoTiendaDto, VistaTienda } from '../servicios/api.service';
import { DialogoService } from '../servicios/dialogo.service';
import { IconoComponent } from '../icono.component';
import { MapaComponent, Ubicacion } from '../mapa.component';
import { avisosColores, BOTON_STOCK, FICHA_STOCK, FONDO_STOCK, hexDe, textoClaro } from '../servicios/paleta';
import { errorRestante, mapaErrores, mensajeError } from '../errores-api';

const CENTRO_POR_DEFECTO: Ubicacion = { latitud: -34.603722, longitud: -58.381592 };
const LADO_LOGO = 200;
const ANCHO_BANNER = 1080;
const ALTO_BANNER = 360;
const MAXIMO_BYTES_LOGO = 20 * 1024 * 1024;
const LARGO_BARRA = 120;

async function achicarLogo(archivo: File): Promise<string> {
  const imagen = await createImageBitmap(archivo);
  const escala = Math.min(1, LADO_LOGO / imagen.width, LADO_LOGO / imagen.height);
  const lienzo = document.createElement('canvas');
  lienzo.width = Math.max(1, Math.round(imagen.width * escala));
  lienzo.height = Math.max(1, Math.round(imagen.height * escala));
  const contexto = lienzo.getContext('2d')!;
  contexto.drawImage(imagen, 0, 0, lienzo.width, lienzo.height);
  imagen.close();
  return lienzo.toDataURL('image/png');
}

async function achicarBanner(archivo: File): Promise<string> {
  const imagen = await createImageBitmap(archivo);
  const escala = Math.min(1, ANCHO_BANNER / imagen.width, ALTO_BANNER / imagen.height);
  const lienzo = document.createElement('canvas');
  lienzo.width = Math.max(1, Math.round(imagen.width * escala));
  lienzo.height = Math.max(1, Math.round(imagen.height * escala));
  const contexto = lienzo.getContext('2d')!;
  contexto.drawImage(imagen, 0, 0, lienzo.width, lienzo.height);
  imagen.close();
  const png = archivo.type === 'image/png';
  return lienzo.toDataURL(png ? 'image/png' : 'image/jpeg', png ? undefined : 0.85);
}

const PLAZOS_TRANSFERENCIA: { horas: number | null; texto: string }[] = [
  { horas: 2, texto: '2 horas' },
  { horas: 6, texto: '6 horas' },
  { horas: 12, texto: '12 horas' },
  { horas: 24, texto: '24 horas' },
  { horas: 48, texto: '48 horas' },
  { horas: 72, texto: '72 horas' },
  { horas: null, texto: 'Sin vencimiento' }
];

@Component({
    selector: 'sc-config-tienda',
    imports: [FormsModule, IconoComponent, MapaComponent, RouterLink],
    template: `
    <div class="topbar">
      <h1>Configuración de la tienda</h1>
    </div>
    <section class="panel config-form">
      <h2><sc-icono nombre="tienda" /> Tienda online</h2>
      <p class="hint">Catálogo público del local, sin login.</p>

      @if (gestion > 0) {
        <div class="bloque-gestion">
          <h2 class="gestion-titulo">Gestión por pedido: {{ precio(gestion) }}</h2>
          <p class="gestion-texto">Es un cargo de TiendaCaja por cada pedido concretado de la tienda. No es el abono mensual de la caja.</p>
          <fieldset class="gestion-opciones">
            <legend>¿Quién la paga frente al comprador?</legend>
            <label class="check gestion-check">
              <input type="radio" name="quienGestion" [checked]="form.gestionACargoComprador" (change)="form.gestionACargoComprador = true" />
              <span><strong>El comprador.</strong> Se muestra en el carrito y se suma al total que paga.</span>
            </label>
            <label class="check gestion-check">
              <input type="radio" name="quienGestion" [checked]="!form.gestionACargoComprador" (change)="form.gestionACargoComprador = false" />
              <span><strong>El local.</strong> El comprador no la ve; igual la debés a TiendaCaja.</span>
            </label>
          </fieldset>
          <p class="gestion-texto">Si el pedido es menor que {{ precio(gestion) }}, la gestión es el importe del pedido. Un pedido cancelado no paga gestión. Con Mercado Pago se separa sola; con transferencia o efectivo queda deuda y se paga en Abono.</p>
          <p class="gestion-aviso">Si no la pagás a tiempo (vencimiento del abono + 7 días), se cierra la tienda online. La caja del mostrador sigue. La deuda no se borra.</p>
          <label class="check gestion-check">
            <input type="checkbox" [(ngModel)]="aceptaTerminosTienda" [disabled]="terminosTiendaVigentes" />
            <span>
              @if (terminosTiendaVigentes) {
                Ya aceptaste los <a routerLink="/terminos-tienda-online" target="_blank">términos de la tienda online</a>.
              } @else {
                Acepto los <a routerLink="/terminos-tienda-online" target="_blank">términos de la tienda online</a> (gestión, plazo e incumplimiento). Obligatorio para activar.
              }
            </span>
          </label>
        </div>
      } @else {
        <p class="meta">Este local no paga gestión por los pedidos online.</p>
      }

      <div class="row">
        <label class="field grow">Estado
          <select class="wide" [(ngModel)]="form.estado">
            <option value="inactiva">Apagada (el link no existe)</option>
            <option value="activa">Activa</option>
            <option value="pausada">Pausada (avisa que no está disponible)</option>
          </select>
        </label>
        <label class="field grow">URL (nombre fantasía de tienda)
          <input class="wide" type="text" maxlength="40" placeholder="almacen-don-pepe" [(ngModel)]="form.alias" [style.borderColor]="aliasInvalido() ? 'var(--danger)' : null" />
        </label>
      </div>
      @if (erroresCampo['alias']) { <p class="error error-campo">{{ erroresCampo['alias'] }}</p> }
      @if (aliasInvalido()) {
        <p class="error" style="margin:4px 0 6px">Sin espacios ni caracteres especiales (solo letras sin acento, números y guiones).</p>
      }
      <p class="hint">Ejemplo de cómo quedaría: <strong>{{ ejemploLink() }}</strong> · Sin espacios ni caracteres especiales (solo letras sin acento, números y guiones). Es único en todo el sistema.</p>
      <label class="field">Filtro de categorías en la tienda
        <select class="wide" [(ngModel)]="form.filtroCategorias">
          <option value="chips">Chips (recomendado si hay pocas)</option>
          <option value="menu">Menú lateral (categorías y subcategorías)</option>
        </select>
      </label>
      <p class="hint">Las categorías se arman en Categorías (plantillas de almacén, refrigeración, etc.).</p>
      @if (link()) {
        <div class="row">
          <a [href]="link()" target="_blank" rel="noopener">{{ link() }}</a>
          <button class="btn" type="button" (click)="copiar()">Copiar link</button>
        </div>
      }
      @if (vista === 'cerrada') {
        <p class="aviso-abono">Con el abono vencido o pendiente, la tienda muestra «Tienda temporalmente cerrada».</p>
      }

      <label class="field">Horario <input class="wide" type="text" maxlength="200" placeholder="Lunes a sábado de 9 a 20" [(ngModel)]="form.horario" /></label>
      @if (erroresCampo['horario']) { <p class="error error-campo">{{ erroresCampo['horario'] }}</p> }
      <label class="field">WhatsApp <input class="wide" type="tel" maxlength="30" placeholder="011 15 1234-5678" [(ngModel)]="form.whatsApp" /></label>
      @if (erroresCampo['whatsApp']) { <p class="error error-campo">{{ erroresCampo['whatsApp'] }}</p> }
      <label class="field">Mail de contacto <input class="wide" type="email" maxlength="200" placeholder="Opcional" [(ngModel)]="form.correo" /></label>
      @if (erroresCampo['correo']) { <p class="error error-campo">{{ erroresCampo['correo'] }}</p> }
      <label class="field">Instagram <input class="wide" type="text" maxlength="120" placeholder="@usuario o link (opcional)" [(ngModel)]="form.instagram" /></label>
      @if (erroresCampo['instagram']) { <p class="error error-campo">{{ erroresCampo['instagram'] }}</p> }
      <label class="field">Pedido mínimo
        <input class="wide" type="number" min="0" max="1000000" step="1" [(ngModel)]="form.pedidoMinimo" />
      </label>
      @if (erroresCampo['pedidoMinimo']) { <p class="error error-campo">{{ erroresCampo['pedidoMinimo'] }}</p> }
      <p class="hint">Pesos enteros, de 0 a 1.000.000. 0 no exige mínimo. El envío y la gestión no cuentan.</p>
      <label class="field">Tiempo de preparación (minutos)
        <input class="wide" type="number" min="0" max="999" step="1" [(ngModel)]="form.minutosPreparacion" />
      </label>
      @if (erroresCampo['minutosPreparacion']) { <p class="error error-campo">{{ erroresCampo['minutosPreparacion'] }}</p> }
      <p class="hint">0: no se muestra al comprador ni se precarga en Pedidos. Si es mayor, el carrito avisa que es aproximado.</p>
      <label class="field">Políticas de devolución
        <textarea class="wide" rows="5" maxlength="4000" placeholder="Opcional, recomendado" [(ngModel)]="form.politicasDevolucion"></textarea>
      </label>
      <p class="hint">Opcional. Si las cargás, el comprador las ve en el pie de la tienda. Son del local, no de TiendaCaja. Ejemplos: plazos de cambio, si aceptás devolución sin falla, quién paga el envío del retorno. El botón de arrepentimiento legal sigue aparte.</p>
      <label class="check"><input type="checkbox" [(ngModel)]="form.haceEnvios" /> Hace envíos (si no, solo retiro en el local)</label>
      @if (form.haceEnvios) {
        <label class="check"><input type="checkbox" [(ngModel)]="form.envioGratisSiempre" /> Envío gratis siempre</label>
        <p class="hint">Dentro del radio el comprador no paga envío. Fuera del radio, solo puede retirar. Sin pin en el mapa la tienda solo ofrece retiro.</p>
        @if (!form.envioGratisSiempre) {
          <div class="row">
            <label class="field grow">Precio por km
              <input class="wide" type="number" min="0" step="0.01" [(ngModel)]="form.precioEnvioKm" />
            </label>
            <label class="field grow">Envío mínimo
              <input class="wide" type="number" min="0" step="0.01" placeholder="Opcional" [(ngModel)]="form.envioMinimo" />
            </label>
          </div>
          <label class="field">Envío gratis desde
            <input class="wide" type="number" min="0" step="0.01" placeholder="Opcional, subtotal de productos" [(ngModel)]="form.envioGratisDesde" />
          </label>
        }
        <label class="field">Radio máximo (km)
          <input class="wide" type="number" min="0" max="500" step="0.01" placeholder="Opcional, hasta 500" [(ngModel)]="form.radioEnvioKm" />
        </label>
      }

      <label class="field">CUIT o CUIL del local
        <input class="wide" type="text" inputmode="numeric" maxlength="13" placeholder="20-12345678-9" [(ngModel)]="form.cuit" />
      </label>
      @if (erroresCampo['cuit']) { <p class="error error-campo">{{ erroresCampo['cuit'] }}</p> }
      <p class="hint">Persona o empresa. Sin CUIT/CUIL la tienda no se publica. Con o sin guiones.</p>

      <h2>Ubicación</h2>
      <div class="row">
        <input class="grow" type="search" maxlength="200" placeholder="Calle, número y localidad" aria-label="Buscar dirección"
               [(ngModel)]="busqueda" (keydown.enter)="buscar()" />
        <button class="btn" type="button" [disabled]="buscando" (click)="buscar()">{{ buscando ? 'Buscando...' : 'Buscar' }}</button>
        @if (tieneUbicacion()) {
          <button class="btn" type="button" (click)="quitarUbicacion()">Quitar ubicación</button>
        } @else {
          <button class="btn" type="button" (click)="marcar(centroPorDefecto)">Marcar en el mapa</button>
        }
      </div>
      @if (lugares.length > 0) {
        <ul class="lista-lugares">
          @for (l of lugares; track $index) {
            <li><button class="btn" type="button" (click)="marcar(l)">{{ l.nombre }}</button></li>
          }
        </ul>
      }
      @if (tieneUbicacion()) {
        <sc-mapa [latitud]="form.latitud!" [longitud]="form.longitud!" [editable]="true" (movido)="marcar($event)" />
        @if (form.direccion) { <p class="meta">{{ form.direccion }}</p> }
        <p class="hint">Mové el marcador o tocá el mapa para ajustar. Esa ubicación es la dirección de la tienda.</p>
      } @else {
        <p class="meta">Sin ubicación no hay mapa ni dirección en la tienda.</p>
      }

      <p class="meta">Productos publicados: {{ publicados }}. Se eligen en Productos. Hasta 10 pueden ir destacados: salen en el carrusel, arriba del catálogo, en «Sumalo a tu pedido» del carrito y en «También te puede interesar» de la ficha.</p>

      <h2>Logo</h2>
      <p class="hint">Se achica para entrar en 200 × 200, sin deformarlo. Queda centrado en la ficha de dirección, arriba del texto y del botón.</p>
      @if (logo && aliasGuardado) {
        <img class="logo-previa" [src]="urlLogo()" alt="Logo de la tienda" />
      }
      <div class="row">
        <label class="btn">
          {{ subiendoLogo ? 'Subiendo…' : 'Subir logo' }}
          <input type="file" accept="image/jpeg,image/png,image/webp" hidden (change)="subirLogo($event)" [disabled]="subiendoLogo" />
        </label>
        @if (logo) {
          <button class="btn" type="button" (click)="quitarLogo()" [disabled]="subiendoLogo">Quitar logo</button>
        }
      </div>

      <h2>Banner</h2>
      <p class="hint">Arriba de todo, de punta a punta. Entra en 1080 × 360, sin agrandarlo ni deformarlo. Un PNG transparente (un logo) se ve al tamaño real. Una foto puede estirarse a todo el ancho.</p>
      @if (banner && aliasGuardado) {
        <div class="banner-previa" [class.estirado]="ajusteBanner === 'estirado'" [class.centrado]="ajusteBanner === 'centrado'" [class.izquierda]="ajusteBanner === 'izquierda'" [class.derecha]="ajusteBanner === 'derecha'">
          <img [src]="urlBanner()" alt="Banner de la tienda" />
        </div>
      }
      <div class="row">
        <label class="btn">
          {{ subiendoBanner ? 'Subiendo…' : 'Subir banner' }}
          <input type="file" accept="image/jpeg,image/png,image/webp" hidden (change)="subirBanner($event)" [disabled]="subiendoBanner" />
        </label>
        @if (banner) {
          <button class="btn" type="button" (click)="quitarBanner()" [disabled]="subiendoBanner">Quitar banner</button>
        }
      </div>
      <fieldset class="ajuste-banner">
        <legend>Cómo se muestra</legend>
        <label class="check"><input type="radio" name="ajusteBanner" [checked]="ajusteBanner === 'estirado'" [disabled]="!banner || subiendoBanner" (change)="guardarAjuste('estirado')" /> Estirado, de punta a punta</label>
        <label class="check"><input type="radio" name="ajusteBanner" [checked]="ajusteBanner === 'centrado'" [disabled]="!banner || subiendoBanner" (change)="guardarAjuste('centrado')" /> Centrado, tamaño real</label>
        <label class="check"><input type="radio" name="ajusteBanner" [checked]="ajusteBanner === 'izquierda'" [disabled]="!banner || subiendoBanner" (change)="guardarAjuste('izquierda')" /> Izquierda, tamaño real</label>
        <label class="check"><input type="radio" name="ajusteBanner" [checked]="ajusteBanner === 'derecha'" [disabled]="!banner || subiendoBanner" (change)="guardarAjuste('derecha')" /> Derecha, tamaño real</label>
      </fieldset>

      <h2>Barra de aviso</h2>
      <p class="hint">Una franja arriba de todo en la tienda, el carrito y la ficha del producto. Ej.: Envío gratis desde $ 30.000 · Abrimos el domingo. Vacío = sin barra.</p>
      <label class="field">Mensaje
        <input class="wide" type="text" [maxlength]="largoBarra" [(ngModel)]="form.mensajeBarra" />
      </label>
      <p class="hint">{{ (form.mensajeBarra ?? '').length }} / {{ largoBarra }}</p>
      <div class="barra-color-fila">
        <label class="paleta-texto">Color
          <input type="text" maxlength="7" [placeholder]="hex(form.colorMarca) || botonStock" [(ngModel)]="form.colorBarra" />
        </label>
        <input class="muestra-color" type="color" aria-label="Elegir color de la barra" [value]="colorBarra()" (input)="elegirBarra($event)" />
        <button class="btn" type="button" (click)="form = { ...form, colorBarra: '' }">Usar el color de los botones</button>
      </div>
      <p class="barra-previa" [style.background]="colorBarra()" [style.color]="textoDeBarra()">{{ form.mensajeBarra?.trim() || 'Tu mensaje acá' }}</p>

      <h2>
        Publicidad (Meta Pixel y Google Analytics)
        <span class="ayuda-wrap">
          <button type="button" class="ayuda" [attr.aria-expanded]="ayudaPixel" aria-describedby="ayuda-pixel-texto" (click)="ayudaPixel = !ayudaPixel">?</button>
          <span id="ayuda-pixel-texto" class="ayuda-texto" [class.visible]="ayudaPixel" role="tooltip">
            Sirve para medir tus anuncios en Meta Ads y Google Ads: ver producto, agregar al carrito, iniciar compra y compra (sin datos personales). Funciona tanto en tu link de TiendaCaja como en un dominio propio.
          </span>
        </span>
      </h2>
      <p class="hint">Opcional. Si lo dejás vacío, no se carga ningún script en tu tienda. <a routerLink="/contacto">¿Necesitás ayuda?</a></p>
      <div class="row">
        <label class="field grow">ID de Meta Pixel
          <input class="wide" type="text" maxlength="30" placeholder="Ej.: 123456789012345" [(ngModel)]="form.metaPixelId" />
        </label>
        <label class="field grow">ID de Google Analytics (GA4)
          <input class="wide" type="text" maxlength="30" placeholder="Ej.: G-XXXXXXXXXX" [(ngModel)]="form.googleAnalyticsId" />
        </label>
      </div>

      <h2>
        Dominio propio
        <span class="ayuda-wrap">
          <button type="button" class="ayuda" [attr.aria-expanded]="ayudaDominio" aria-describedby="ayuda-dominio-texto" (click)="ayudaDominio = !ayudaDominio">?</button>
          <span id="ayuda-dominio-texto" class="ayuda-texto" [class.visible]="ayudaDominio" role="tooltip">
            Mostrá tu tienda en tu propia dirección (ej.: sutienda.com.ar). El dominio queda siempre a tu nombre; TiendaCaja solo administra el DNS. Antes de activar verificamos que no apunte a otra web para no pisar nada sin avisarte.
          </span>
        </span>
      </h2>
      <p class="hint">
        Extra mensual: <strong>$ {{ (form.precioDominioPropio ?? 5000).toLocaleString('es-AR') }} / mes</strong> (además del abono).
        <a routerLink="/contacto">¿Necesitás ayuda?</a>
      </p>
      @if (!form.dominioPropioHabilitado) {
        <p class="meta">Todavía no tenés habilitado el extra de dominio propio. <a routerLink="/contacto">Pedilo desde contacto</a>.</p>
      } @else {
        <label class="field">Tu dominio (sin https:// ni www.)
          <input class="wide" type="text" maxlength="120" placeholder="Ej.: sutienda.com.ar" [(ngModel)]="form.dominioTienda" />
        </label>
        @if (form.ipPublica) {
          <p class="hint">Registros DNS necesarios: <code>A @ → {{ form.ipPublica }}</code> y <code>A www → {{ form.ipPublica }}</code>.</p>
        }
        <div class="row" style="margin-top:8px">
          <button class="btn" type="button" [disabled]="verificandoDominio || !form.dominioTienda?.trim()" (click)="verificarDominio()">
            {{ verificandoDominio ? 'Verificando DNS…' : 'Verificar DNS' }}
          </button>
          @if (form.dominioTiendaVerificado) {
            <span class="badge">Verificado</span>
          } @else if (form.dominioTienda?.trim()) {
            <span class="badge badge-vencido">Pendiente de verificar</span>
          }
        </div>
        @if (avisoDominio) {
          <p [class]="estadoDominio === 'verificado' ? 'meta' : 'error'" style="margin-top:8px">{{ avisoDominio }}</p>
        }
      }

      <h2>Personalizar Tienda Online</h2>
      <p class="hint paleta-ayuda">Vacío es la paleta de TiendaCaja. El fondo es la página, la ficha es la carta del producto y el texto de esa carta se lee sobre ese color.</p>
      <div class="paleta">
        <div class="paleta-controles">
          <div class="paleta-fila">
            <label class="paleta-texto">Fondo
              <input type="text" maxlength="7" placeholder="#f4efe4" [(ngModel)]="form.colorFondo" />
            </label>
            <input class="muestra-color" type="color" aria-label="Elegir fondo" [value]="hex(form.colorFondo) || fondoStock" (input)="elegirFondo($event)" />
          </div>
          <div class="paleta-fila">
            <label class="paleta-texto">Ficha
              <input type="text" maxlength="7" placeholder="#fffdf8" [(ngModel)]="form.colorFicha" />
            </label>
            <input class="muestra-color" type="color" aria-label="Elegir ficha" [value]="hex(form.colorFicha) || fichaStock" (input)="elegirFicha($event)" />
          </div>
          <div class="paleta-fila">
            <label class="paleta-texto">Botones
              <input type="text" maxlength="7" placeholder="#2a6b52" [(ngModel)]="form.colorMarca" />
            </label>
            <input class="muestra-color" type="color" aria-label="Elegir botones" [value]="hex(form.colorMarca) || botonStock" (input)="elegirBoton($event)" />
          </div>
        </div>
        <div class="vista-paleta" [style.background]="hex(form.colorFondo) || fondoStock" [style.color]="textoDeFondo()">
          <strong>Tu tienda</strong>
          <div class="vista-ficha" [style.background]="hex(form.colorFicha) || fichaStock" [style.color]="textoDeFicha()">
            @if (fotoMuestra(); as foto) {
              <img class="vista-foto" [src]="urlFoto(foto.id)" [alt]="muestra!.nombre" />
              @if (foto.origen === 'openfoodfacts') {
                <span class="vista-atribucion">Foto: {{ foto.fuente }} · {{ foto.licencia }}</span>
              }
            } @else {
              <span class="vista-foto vista-foto-vacia">Sin imagen</span>
            }
            <span class="vista-nombre">{{ muestra?.nombre ?? 'Producto' }}</span>
            <span class="vista-precio" [style.color]="hex(form.colorMarca) || botonStock">{{ precioTienda(muestra?.precio ?? 1000) }}</span>
            <span [class]="muestra && !muestra.hayStock ? 'vista-stock vista-stock-no' : 'vista-stock'">{{ muestra && !muestra.hayStock ? 'Sin stock' : 'Hay stock' }}</span>
            <span class="row tienda-cantidad">
              <button class="btn vista-cantidad" type="button" [style.background]="hex(form.colorMarca) || botonStock" [style.border-color]="hex(form.colorMarca) || botonStock">−</button>
              <span>1</span>
              <button class="btn vista-cantidad" type="button" [style.background]="hex(form.colorMarca) || botonStock" [style.border-color]="hex(form.colorMarca) || botonStock">+</button>
            </span>
          </div>
          <p class="vista-pie">Dirección · horario</p>
        </div>
      </div>
      <button class="btn" type="button" (click)="limpiarColores()">Paleta de TiendaCaja</button>
      @if (hex(form.colorMarca) || hex(form.colorFondo) || hex(form.colorFicha)) {
        <label class="check" style="margin-top:10px;display:flex">
          <input type="checkbox" [(ngModel)]="form.soloPaletaTienda" />
          Desactivar modo oscuro en la tienda y dejar solo esta paleta
        </label>
      }

      <h2>Pago con Mercado Pago</h2>
      @if (mercadoPago) {
        <p class="hint">El comprador puede pagar con la cuenta de Mercado Pago del local. La plata entra en esa cuenta.</p>
      } @else {
        <p class="meta">Conectá Mercado Pago en Configuración del local para cobrar los pedidos online.</p>
      }
      <h2>Pago por transferencia</h2>
      <p class="hint">El comprador ve estos datos en su pedido, transfiere y vos confirmás en Pedidos cuando la plata entra. Sin CBU o alias y titular, la tienda no ofrece transferencia.</p>
      <div class="row">
        <label class="field grow">CBU o CVU
          <input class="wide" type="text" inputmode="numeric" maxlength="30" placeholder="22 números" [(ngModel)]="form.cbu" />
        </label>
        <label class="field grow">Alias
          <input class="wide" type="text" maxlength="20" placeholder="CASA.PERRO.MESA" [(ngModel)]="form.aliasCbu" />
        </label>
      </div>
      <div class="row">
        <label class="field grow">Titular de la cuenta
          <input class="wide" type="text" maxlength="80" [(ngModel)]="form.titular" />
        </label>
        <label class="field grow">Plazo para confirmar
          <select class="wide" [(ngModel)]="form.plazoTransferenciaHoras">
            @for (p of plazos; track p.horas) { <option [ngValue]="p.horas">{{ p.texto }}</option> }
          </select>
        </label>
      </div>
      <p class="hint">Si no confirmás a tiempo, el pedido se cancela solo y se libera el stock.</p>

      <div class="row" style="margin-top:16px">
        <button class="btn btn-primary" type="button" [disabled]="guardando" (click)="guardar()">Guardar tienda</button>
      </div>
      @if (error) { <p class="error">{{ error }}</p> }
      @if (mensaje) { <p class="meta">{{ mensaje }}</p> }
    </section>
  `,
    changeDetection: ChangeDetectionStrategy.Eager,
    styles: `
    .lista-lugares { list-style: none; padding: 0; margin: 8px 0; display: grid; gap: 6px; }
    .lista-lugares .btn { text-align: left; width: 100%; }
    .bloque-gestion {
      margin: 12px 0 20px; padding: 16px 18px; border: 1px solid var(--line); border-radius: 10px;
      background: color-mix(in srgb, var(--panel) 92%, var(--ink) 8%);
      display: grid; gap: 10px; min-width: 0; max-width: 100%; box-sizing: border-box;
    }
    .bloque-gestion > * { min-width: 0; max-width: 100%; overflow-wrap: break-word; }
    .gestion-titulo { margin: 0; font-size: 1.25rem; line-height: 1.25; }
    .gestion-texto { margin: 0; font-size: 15px; line-height: 1.45; color: var(--ink); }
    .gestion-aviso {
      margin: 0; padding: 10px 12px; border-radius: 8px; font-size: 15px; line-height: 1.4;
      background: color-mix(in srgb, #b33a2b 12%, var(--panel)); border: 1px solid color-mix(in srgb, #b33a2b 35%, var(--line));
    }
    .gestion-opciones { margin: 0; padding: 0; border: 0; display: grid; gap: 10px; min-width: 0; max-width: 100%; }
    .gestion-opciones legend { font-weight: 700; font-size: 1.05rem; margin-bottom: 4px; padding: 0; }
    .gestion-check { align-items: flex-start; gap: 10px; font-size: 15px; line-height: 1.4; min-width: 0; }
    .gestion-check input { margin-top: 3px; flex-shrink: 0; }
    .gestion-check span { min-width: 0; overflow-wrap: break-word; }
    .paleta-ayuda { font-size: 12px; margin-top: 0; }
    .paleta { display: flex; align-items: flex-start; gap: 20px; flex-wrap: wrap; margin: 8px 0 12px; }
    .paleta-controles { display: grid; gap: 10px; }
    .paleta-fila { display: grid; grid-template-columns: auto 32px; align-items: center; column-gap: 12px; }
    .paleta-texto {
      display: flex; align-items: center; gap: 8px; margin: 0;
      font-size: 12px; color: var(--ink-soft);
    }
    .paleta-texto input { width: 108px; font-size: 13px; color: var(--ink); }
    .muestra-color {
      width: 32px; height: 32px; padding: 0; border: 1px solid var(--line); border-radius: 8px;
      background: transparent; cursor: pointer;
    }
    .vista-paleta { padding: 12px; border-radius: 10px; display: grid; gap: 8px; width: 220px; }
    .vista-ficha {
      background: #fffdf8; color: #1b241f; border: 1px solid #d9d0c0; border-radius: 10px;
      padding: 14px; display: flex; flex-direction: column; align-items: flex-start; gap: 6px;
    }
    .vista-foto {
      width: 100%; height: 120px; object-fit: contain; align-self: center;
      border-radius: 8px; background: #f4efe4;
    }
    .vista-foto-vacia { display: flex; align-items: center; justify-content: center; color: #4a574f; font-size: 12px; }
    .vista-atribucion { font-size: 11px; color: #4a574f; }
    .vista-nombre { font-weight: 600; }
    .vista-precio { font-size: 18px; font-variant-numeric: tabular-nums; }
    .vista-stock {
      display: inline-block; font-size: 11px; padding: 2px 7px; border-radius: 99px;
      background: #e5f3ea; color: #2f7d57;
    }
    .vista-stock-no { background: #f7e4c4; color: #b33a2b; }
    .vista-agregar, .vista-cantidad { color: #fff; }
    .vista-ficha .vista-foto-vacia,
    .vista-ficha .vista-atribucion { color: color-mix(in srgb, currentColor 72%, transparent); }
    .vista-pie { margin: 0; padding-top: 8px; border-top: 1px solid color-mix(in srgb, currentColor 40%, transparent); font-size: 12px; }
    .logo-previa { max-width: 200px; max-height: 200px; object-fit: contain; display: block; margin: 0 0 12px; }
    .banner-previa {
      margin: 0 0 12px; display: flex; align-items: center; overflow: hidden;
      background: var(--paper); border: 1px solid var(--line); border-radius: 8px; max-height: 120px;
    }
    .banner-previa.estirado { height: 96px; }
    .banner-previa.estirado img { width: 100%; height: 100%; object-fit: fill; }
    .banner-previa.centrado { justify-content: center; }
    .banner-previa.izquierda { justify-content: flex-start; }
    .banner-previa.derecha { justify-content: flex-end; }
    .banner-previa:not(.estirado) img { max-width: 100%; max-height: 120px; width: auto; height: auto; }
    .ajuste-banner { border: 0; margin: 10px 0 0; padding: 0; display: grid; gap: 6px; }
    .barra-color-fila { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; margin-top: 8px; }
    .barra-previa {
      margin: 10px 0 0; padding: 7px 12px; border-radius: 8px; text-align: center;
      font-family: 'Montserrat', sans-serif; font-size: 13px; font-weight: 600;
      text-transform: uppercase; letter-spacing: 0.04em; line-height: 1.35; overflow-wrap: anywhere;
    }
    .ajuste-banner legend { font-weight: 700; margin-bottom: 4px; padding: 0; }
    .ayuda-wrap { position: relative; display: inline-flex; vertical-align: middle; margin-left: 6px; }
    .ayuda {
      width: 20px; height: 20px; border-radius: 50%; border: 1px solid var(--line);
      background: var(--panel); color: var(--ink); font-weight: 700; line-height: 1; padding: 0; cursor: pointer; font-size: 12px;
    }
    .ayuda-texto {
      display: none; position: absolute; z-index: 2; left: 0; bottom: calc(100% + 6px); width: min(300px, 75vw);
      padding: 8px 10px; background: var(--panel); color: var(--ink); border: 1px solid var(--line);
      border-radius: 8px; font-size: 13px; font-weight: 400; line-height: 1.35;
    }
    .ayuda-wrap:hover .ayuda-texto,
    .ayuda-wrap:focus-within .ayuda-texto,
    .ayuda-texto.visible { display: block; }
  `
})
export class ConfigTiendaComponent implements OnInit {
  form: ConfiguracionTiendaDto = {
    alias: '', estado: 'inactiva', direccion: '', horario: '', whatsApp: '', correo: '', instagram: '', haceEnvios: false,
    envioGratisSiempre: false, precioEnvioKm: null, envioMinimo: null, radioEnvioKm: null, envioGratisDesde: null,
    latitud: null, longitud: null,
    gestionACargoComprador: false, filtroCategorias: 'chips', cbu: '', aliasCbu: '', titular: '', plazoTransferenciaHoras: 24,
    pedidoMinimo: 0,
    minutosPreparacion: 0,
    politicasDevolucion: '',
    mensajeBarra: '', colorBarra: '',
    dominioTienda: '', dominioTiendaVerificado: false, dominioPropioHabilitado: false,
    metaPixelId: '', googleAnalyticsId: '', precioDominioPropio: 5000, ipPublica: '',
    colorMarca: '', colorFondo: '', colorFicha: '', soloPaletaTienda: true,
    aparecerEnTiendas: true,
    cuit: ''
  };
  readonly centroPorDefecto = CENTRO_POR_DEFECTO;
  readonly plazos = PLAZOS_TRANSFERENCIA;
  readonly fondoStock = FONDO_STOCK;
  readonly fichaStock = FICHA_STOCK;
  readonly botonStock = BOTON_STOCK;
  readonly hex = hexDe;
  readonly largoBarra = LARGO_BARRA;
  aliasGuardado = '';
  ayudaPixel = false;
  ayudaDominio = false;
  verificandoDominio = false;
  avisoDominio = '';
  estadoDominio: '' | 'sin_dns' | 'otra_web' | 'verificado' = '';
  logo: string | null = null;
  subiendoLogo = false;
  banner: string | null = null;
  ajusteBanner: AjusteBanner = 'centrado';
  subiendoBanner = false;
  vista: VistaTienda | null = null;
  publicados = 0;
  muestra: ProductoTiendaDto | null = null;
  mercadoPago = false;
  gestion = 0;
  terminosTiendaVigentes = false;
  aceptaTerminosTienda = false;
  busqueda = '';
  lugares: LugarEncontradoDto[] = [];
  buscando = false;
  guardando = false;
  error = '';
  erroresCampo: Record<string, string> = {};
  mensaje = '';

  constructor(
    private readonly api: ApiService,
    private readonly dialogo: DialogoService
  ) {}

  ngOnInit(): void {
    this.api.configuracionTienda().subscribe({
      next: (r) => {
        const { vista, publicados, conImagen, mercadoPago, gestion, terminosTiendaVigentes, logo, banner, ajusteBanner, ...form } = r;
        this.logo = logo;
        this.banner = banner;
        this.ajusteBanner = ajusteBanner || 'centrado';
        this.form = {
          ...form,
          cuit: form.cuit ?? '',
          minutosPreparacion: form.minutosPreparacion ?? 0,
          politicasDevolucion: form.politicasDevolucion ?? '',
          mensajeBarra: form.mensajeBarra ?? '',
          colorBarra: form.colorBarra ?? '',
          dominioTienda: form.dominioTienda ?? '',
          dominioTiendaVerificado: !!form.dominioTiendaVerificado,
          dominioPropioHabilitado: !!form.dominioPropioHabilitado,
          metaPixelId: form.metaPixelId ?? '',
          googleAnalyticsId: form.googleAnalyticsId ?? '',
          precioDominioPropio: form.precioDominioPropio ?? 5000,
          ipPublica: form.ipPublica ?? '',
          colorMarca: form.colorMarca ?? '',
          colorFondo: form.colorFondo ?? '',
          colorFicha: form.colorFicha ?? '',
          soloPaletaTienda: form.soloPaletaTienda ?? true
        };
        this.aliasGuardado = form.alias;
        this.vista = vista;
        this.publicados = publicados;
        this.mercadoPago = mercadoPago;
        this.gestion = gestion;
        this.terminosTiendaVigentes = terminosTiendaVigentes;
        this.aceptaTerminosTienda = terminosTiendaVigentes;
        this.cargarMuestra(form.alias);
      },
      error: (e) => (this.error = this.mensajeError(e, 'No se pudo cargar la tienda.'))
    });
  }

  urlLogo(): string {
    return this.logo && this.aliasGuardado ? this.api.urlLogoTienda(this.aliasGuardado, this.logo) : '';
  }

  async subirLogo(evento: Event): Promise<void> {
    const input = evento.target as HTMLInputElement;
    const archivo = input.files?.[0];
    input.value = '';
    if (!archivo) return;
    if (archivo.size > MAXIMO_BYTES_LOGO) {
      this.error = 'La imagen no puede superar 20 MB.';
      return;
    }
    this.subiendoLogo = true;
    this.error = '';
    let imagen: string;
    try {
      imagen = await achicarLogo(archivo);
    } catch {
      this.subiendoLogo = false;
      this.error = 'No se pudo leer la imagen. Probá con JPG o PNG.';
      return;
    }
    this.api.subirLogoTienda(imagen).subscribe({
      next: (r) => {
        this.logo = r.logo;
        this.subiendoLogo = false;
        this.mensaje = 'Logo guardado.';
      },
      error: (e) => {
        this.subiendoLogo = false;
        this.error = this.mensajeError(e, 'No se pudo subir el logo.');
      }
    });
  }

  urlBanner(): string {
    return this.banner && this.aliasGuardado ? this.api.urlBannerTienda(this.aliasGuardado, this.banner) : '';
  }

  async subirBanner(evento: Event): Promise<void> {
    const input = evento.target as HTMLInputElement;
    const archivo = input.files?.[0];
    input.value = '';
    if (!archivo) return;
    if (archivo.size > MAXIMO_BYTES_LOGO) {
      this.error = 'La imagen no puede superar 20 MB.';
      return;
    }
    this.subiendoBanner = true;
    this.error = '';
    let imagen: string;
    try {
      imagen = await achicarBanner(archivo);
    } catch {
      this.subiendoBanner = false;
      this.error = 'No se pudo leer la imagen. Probá con JPG o PNG.';
      return;
    }
    this.api.subirBannerTienda(imagen, this.ajusteBanner).subscribe({
      next: (r) => {
        this.banner = r.banner;
        this.ajusteBanner = r.ajusteBanner;
        this.subiendoBanner = false;
        this.mensaje = 'Banner guardado.';
      },
      error: (e) => {
        this.subiendoBanner = false;
        this.error = this.mensajeError(e, 'No se pudo subir el banner.');
      }
    });
  }

  guardarAjuste(ajuste: AjusteBanner): void {
    if (!this.banner || ajuste === this.ajusteBanner) return;
    const anterior = this.ajusteBanner;
    this.ajusteBanner = ajuste;
    this.api.guardarAjusteBanner(ajuste).subscribe({
      next: (r) => {
        this.ajusteBanner = r.ajusteBanner;
        this.error = '';
        this.mensaje = 'Banner actualizado.';
      },
      error: (e) => {
        this.ajusteBanner = anterior;
        this.error = this.mensajeError(e, 'No se pudo guardar cómo se muestra el banner.');
      }
    });
  }

  quitarBanner(): void {
    this.subiendoBanner = true;
    this.api.quitarBannerTienda().subscribe({
      next: () => {
        this.banner = null;
        this.ajusteBanner = 'centrado';
        this.subiendoBanner = false;
        this.mensaje = 'Banner quitado.';
      },
      error: (e) => {
        this.subiendoBanner = false;
        this.error = this.mensajeError(e, 'No se pudo quitar el banner.');
      }
    });
  }

  quitarLogo(): void {
    this.subiendoLogo = true;
    this.api.quitarLogoTienda().subscribe({
      next: () => {
        this.logo = null;
        this.subiendoLogo = false;
        this.mensaje = 'Logo quitado.';
      },
      error: (e) => {
        this.subiendoLogo = false;
        this.error = this.mensajeError(e, 'No se pudo quitar el logo.');
      }
    });
  }

  link(): string {
    return this.aliasGuardado ? `${location.origin}/tienda/${this.aliasGuardado}` : '';
  }

  ejemploLink(): string {
    const alias = this.form.alias.trim().toLowerCase() || 'almacen-don-pepe';
    return `${location.origin}/tienda/${alias}`;
  }

  aliasInvalido(): boolean {
    return this.form.alias.length > 0 && !/^[a-zA-Z0-9-]+$/.test(this.form.alias);
  }

  tieneUbicacion(): boolean {
    return this.form.latitud !== null && this.form.longitud !== null;
  }

  copiar(): void {
    void navigator.clipboard?.writeText(this.link()).then(() => (this.mensaje = 'Link copiado.'));
  }

  buscar(): void {
    const q = this.busqueda.trim();
    if (q.length < 4) {
      this.error = 'Escribí la dirección con calle, número y localidad.';
      return;
    }
    this.buscando = true;
    this.api.buscarUbicacion(q).subscribe({
      next: (r) => {
        this.buscando = false;
        this.lugares = r;
        this.error = r.length === 0 ? 'No encontramos esa dirección. Probá con la localidad o marcá en el mapa.' : '';
      },
      error: (e) => {
        this.buscando = false;
        this.error = e.status === 429 ? 'Esperá un segundo entre búsquedas.' : this.mensajeError(e, 'No se pudo buscar la dirección.');
      }
    });
  }

  marcar(lugar: Ubicacion): void {
    const nombre = 'nombre' in lugar && typeof lugar.nombre === 'string' ? lugar.nombre : this.form.direccion;
    this.form = { ...this.form, latitud: lugar.latitud, longitud: lugar.longitud, direccion: nombre.slice(0, 200) };
    this.lugares = [];
  }

  quitarUbicacion(): void {
    this.form = { ...this.form, latitud: null, longitud: null, direccion: '' };
  }

  elegirBoton(evento: Event): void {
    this.form = { ...this.form, colorMarca: (evento.target as HTMLInputElement).value };
  }

  elegirFondo(evento: Event): void {
    this.form = { ...this.form, colorFondo: (evento.target as HTMLInputElement).value };
  }

  elegirFicha(evento: Event): void {
    this.form = { ...this.form, colorFicha: (evento.target as HTMLInputElement).value };
  }

  elegirBarra(evento: Event): void {
    this.form = { ...this.form, colorBarra: (evento.target as HTMLInputElement).value };
  }

  colorBarra(): string {
    return this.hex(this.form.colorBarra) || this.hex(this.form.colorMarca) || this.botonStock;
  }

  textoDeBarra(): string {
    return !this.hex(this.form.colorBarra) || textoClaro(this.colorBarra()) ? '#ffffff' : '#1b241f';
  }

  limpiarColores(): void {
    this.form = { ...this.form, colorMarca: '', colorFondo: '', colorFicha: '' };
  }

  textoDeFondo(): string {
    const fondo = this.hex(this.form.colorFondo);
    return fondo && textoClaro(fondo) ? '#ffffff' : '#1b241f';
  }

  textoDeFicha(): string {
    const ficha = this.hex(this.form.colorFicha);
    return ficha && textoClaro(ficha) ? '#ffffff' : '#1b241f';
  }

  fotoMuestra(): ImagenTiendaDto | null {
    return this.muestra?.imagenes[0] ?? null;
  }

  urlFoto(id: number): string {
    return this.api.urlImagenTienda(this.aliasGuardado, id);
  }

  precioTienda(n: number): string {
    return `$ ${Number(n).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
  }

  private cargarMuestra(alias: string, pagina = 1): void {
    if (!alias || this.vista !== 'catalogo' || pagina > 5) return;
    this.api.productosTienda(alias, { pagina }).subscribe({
      next: (r) => {
        const conFoto = r.items.find((p) => p.imagenes.length > 0);
        if (conFoto) {
          this.muestra = conFoto;
          return;
        }
        this.muestra ??= r.items[0] ?? null;
        if (pagina * r.tamano < r.total) this.cargarMuestra(alias, pagina + 1);
      },
      error: () => { this.muestra ??= null; }
    });
  }

  verificarDominio(): void {
    this.verificandoDominio = true;
    this.avisoDominio = '';
    this.estadoDominio = '';
    this.api.verificarDominioTienda().subscribe({
      next: (r) => {
        this.verificandoDominio = false;
        this.form = { ...this.form, dominioTiendaVerificado: r.verificado };
        this.estadoDominio = r.estado;
        this.avisoDominio = r.mensaje;
      },
      error: (e) => {
        this.verificandoDominio = false;
        this.avisoDominio = mensajeError(e ?? {}, 'No se pudo verificar el DNS.');
      }
    });
  }

  async guardar(): Promise<void> {
    const alias = this.form.alias.trim().toLowerCase();
    if (this.aliasGuardado && alias !== this.aliasGuardado
      && !await this.dialogo.confirmar(`El link /tienda/${this.aliasGuardado} va a dejar de funcionar. ¿Cambiar el alias?`)) {
      return;
    }
    if (this.form.estado === 'activa' && !this.terminosTiendaVigentes && !this.aceptaTerminosTienda) {
      this.error = 'Tenés que aceptar los términos de la tienda online.';
      return;
    }
    this.erroresCampo = {};
    const avisos = avisosColores(this.hex(this.form.colorMarca), this.hex(this.form.colorFondo), this.hex(this.form.colorFicha));
    if (avisos.length > 0
      && !await this.dialogo.confirmar(`Con estos colores no se lee bien ${avisos.join(', ')}. ¿Guardar igual?`)) {
      return;
    }
    this.guardando = true;
    this.api.guardarConfiguracionTienda({
      ...this.form,
      alias,
      pedidoMinimo: this.form.pedidoMinimo ?? 0,
      minutosPreparacion: this.form.minutosPreparacion ?? 0,
      politicasDevolucion: this.form.politicasDevolucion ?? '',
      mensajeBarra: this.form.mensajeBarra ?? '',
      aceptaTerminosTienda: this.aceptaTerminosTienda
    }).subscribe({
      next: (r) => {
        this.guardando = false;
        this.form = { ...this.form, alias: r.alias, estado: r.estado };
        this.aliasGuardado = r.alias;
        this.vista = r.vista;
        if (r.estado === 'activa') {
          this.terminosTiendaVigentes = true;
          this.aceptaTerminosTienda = true;
        }
        this.error = '';
        this.mensaje = 'Tienda guardada.';
      },
      error: (e) => {
        this.guardando = false;
        this.mensaje = '';
        this.erroresCampo = mapaErrores(e);
        this.error = errorRestante(e, 'No se pudo guardar la tienda.', ['alias', 'horario', 'whatsApp', 'correo', 'instagram', 'pedidoMinimo', 'minutosPreparacion', 'cuit']);
      }
    });
  }

  precio(n: number): string {
    return `$ ${Number(n).toLocaleString('es-AR', { maximumFractionDigits: 2 })}`;
  }

  private mensajeError(error: { error?: unknown }, defecto: string): string {
    return mensajeError(error, defecto);
  }
}
