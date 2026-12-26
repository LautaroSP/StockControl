import { Component, NgZone, OnDestroy, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Location } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../servicios/api.service';
import { montarCaptcha } from '../servicios/turnstile';
import { TemaComponent } from '../tema.component';
import { PiePublicoComponent } from '../pie-publico.component';
import { errorRestante, mapaErrores, mensajeError } from '../errores-api';

@Component({
    selector: 'sc-contacto',
    imports: [FormsModule, RouterLink, TemaComponent, PiePublicoComponent],
    template: `
    <sc-tema />
    <div class="auth" style="padding-top:72px">
      <div class="panel auth-card" style="max-width:440px">
        <div class="brand" style="border:0;padding:0 0 8px">
          <strong>TiendaCaja</strong>
          <span>Contacto</span>
        </div>
        <h1>Contacto</h1>
        <p>Escribinos por la prueba, el abono o el uso de la caja.</p>
        <p class="meta">Usamos tu nombre, mail y mensaje solo para contestarte.</p>
        @if (url) {
          <p><a [href]="url">{{ telefono }}</a></p>
        } @else if (contactoCargado) {
          <p class="meta">Todavía no hay un teléfono de ventas.</p>
        }
        @if (email) {
          <p><a [href]="'mailto:' + email">{{ email }}</a></p>
        }
        @if (formularioActivo) {
          <form (ngSubmit)="enviar()">
            <label class="field">Nombre <input class="wide" type="text" name="nombre" maxlength="120" autocomplete="name" [(ngModel)]="nombre" /></label>
            @if (erroresCampo['nombre']) { <p class="error error-campo">{{ erroresCampo['nombre'] }}</p> }
            <label class="field">Correo <input class="wide" type="email" name="correo" maxlength="200" autocomplete="email" [(ngModel)]="correo" /></label>
            @if (erroresCampo['correo']) { <p class="error error-campo">{{ erroresCampo['correo'] }}</p> }
            <label class="field">Mensaje <textarea class="wide" name="mensaje" rows="4" maxlength="2000" [(ngModel)]="mensaje"></textarea></label>
            @if (erroresCampo['mensaje']) { <p class="error error-campo">{{ erroresCampo['mensaje'] }}</p> }
            <input type="hidden" name="apertura" [(ngModel)]="apertura" />
            <input class="campo-oculto" type="text" name="sitio" [(ngModel)]="sitio" tabindex="-1" autocomplete="off" aria-hidden="true" />
            @if (captchaActivo) {
              <div id="captcha-contacto" class="captcha"></div>
            }
            <button class="btn btn-primary wide" type="submit" [disabled]="enviando || (captchaActivo && !captcha)">{{ enviando ? 'Enviando...' : 'Enviar' }}</button>
          </form>
          @if (aviso) { <p class="meta">{{ aviso }}</p> }
          @if (error) { <p class="error">{{ error }}</p> }
        } @else {
          <p class="meta">El formulario está desactivado. Escribinos por teléfono o por mail.</p>
        }
        <p class="meta"><a routerLink="/terminos">Términos</a> · <a routerLink="/privacidad">Privacidad</a></p>
        <button class="btn wide contacto-volver" type="button" (click)="volver()">Volver</button>
      </div>
    </div>
    <sc-pie-publico />
  `,
    changeDetection: ChangeDetectionStrategy.Eager,
    styles: `
    .contacto-volver { display: block; margin-top: 36px; }
    .captcha { margin: 4px 0 12px; min-height: 65px; }
  `
})
export class ContactoComponent implements OnInit, OnDestroy {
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
  erroresCampo: Record<string, string> = {};

  private limpiarCaptcha: (() => void) | null = null;

  constructor(
    private readonly lugar: Location,
    private readonly api: ApiService,
    private readonly zona: NgZone
  ) {}

  ngOnInit(): void {
    document.title = 'TiendaCaja — contacto';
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
    this.api.captchaRegistro().subscribe({
      next: (r) => {
        if (!r.siteKey) return;
        this.captchaActivo = true;
        setTimeout(() => {
          this.limpiarCaptcha = montarCaptcha(this.zona, 'captcha-contacto', r.siteKey!, (token) => { this.captcha = token; });
        });
      }
    });
  }

  ngOnDestroy(): void {
    this.limpiarCaptcha?.();
  }

  enviar(): void {
    if (!this.nombre.trim() || !this.correo.trim() || !this.mensaje.trim()) {
      this.error = 'Completá nombre, correo y mensaje.';
      this.aviso = '';
      return;
    }
    this.enviando = true;
    this.error = '';
    this.erroresCampo = {};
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
        this.erroresCampo = mapaErrores(e);
        this.error = e.status === 429
          ? 'Demasiados envíos. Probá de nuevo en unos minutos.'
          : errorRestante(e, 'No se pudo enviar el mensaje.', ['nombre', 'correo', 'mensaje']);
      }
    });
  }

  volver(): void {
    this.lugar.back();
  }
}
