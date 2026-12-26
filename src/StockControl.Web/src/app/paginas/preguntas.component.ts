import { Component, NgZone, OnDestroy, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../servicios/api.service';
import { montarCaptcha } from '../servicios/turnstile';
import { TemaComponent } from '../tema.component';
import { PreguntasComponent } from '../preguntas.component';
import { PiePublicoComponent } from '../pie-publico.component';
import { mensajeError } from '../errores-api';

@Component({
    selector: 'sc-pagina-preguntas',
    imports: [FormsModule, RouterLink, TemaComponent, PreguntasComponent, PiePublicoComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <sc-tema />
    <div class="auth" style="padding-top:72px;align-items:start">
      <article class="panel legal">
        <div class="brand" style="border:0;padding:0 0 8px">
          <strong>TiendaCaja</strong>
          <span>Preguntas frecuentes</span>
        </div>
        <h1>Preguntas frecuentes</h1>
        <sc-preguntas />
        <section class="pregunta-contacto">
          <h2>¿Tu pregunta no aparece acá?</h2>
          <p>Contactanos. Usamos tu nombre, mail y mensaje solo para contestarte.</p>
          @if (formularioActivo) {
            <form (ngSubmit)="enviar()">
              <label class="field">Nombre <input class="wide" type="text" name="nombre" maxlength="120" autocomplete="name" [(ngModel)]="nombre" /></label>
              <label class="field">Correo <input class="wide" type="email" name="correo" maxlength="200" autocomplete="email" [(ngModel)]="correo" /></label>
              <label class="field">Mensaje <textarea class="wide" name="mensaje" rows="4" maxlength="2000" [(ngModel)]="mensaje"></textarea></label>
              <input type="hidden" name="apertura" [(ngModel)]="apertura" />
              <input class="campo-oculto" type="text" name="sitio" [(ngModel)]="sitio" tabindex="-1" autocomplete="off" aria-hidden="true" />
              @if (captchaActivo) {
                <div id="captcha-preguntas" class="captcha"></div>
              }
              <button class="btn btn-primary" type="submit" [disabled]="enviando || (captchaActivo && !captcha)">{{ enviando ? 'Enviando...' : 'Enviar' }}</button>
            </form>
            @if (aviso) { <p class="meta">{{ aviso }}</p> }
            @if (error) { <p class="error">{{ error }}</p> }
          } @else {
            <p class="meta">El formulario está desactivado. Escribinos por teléfono o por mail.</p>
            @if (url) { <p><a [href]="url">{{ telefono }}</a></p> }
            @if (email) { <p><a [href]="'mailto:' + email">{{ email }}</a></p> }
          }
        </section>
        <p class="meta" style="margin-top:16px"><a routerLink="/">Inicio</a></p>
      </article>
    </div>
    <sc-pie-publico />
  `,
    styles: `
    .pregunta-contacto { margin-top: 36px; }
    .pregunta-contacto h2 { margin: 0 0 8px; font-size: 22px; }
    .pregunta-contacto p { margin: 0 0 12px; }
    .captcha { margin: 4px 0 12px; min-height: 65px; }
  `
})
export class PaginaPreguntasComponent implements OnInit, OnDestroy {
  telefono = '';
  email = '';
  url: string | null = null;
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

  private limpiarCaptcha: (() => void) | null = null;

  constructor(
    private readonly api: ApiService,
    private readonly zona: NgZone
  ) {}

  ngOnInit(): void {
    document.title = 'TiendaCaja — preguntas frecuentes';
    this.api.contactoVentas().subscribe({
      next: (r) => {
        this.telefono = r.telefono;
        this.email = r.email;
        this.url = r.url;
        this.formularioActivo = r.formularioActivo;
        this.apertura = r.apertura ?? '';
      }
    });
    this.api.captchaRegistro().subscribe({
      next: (r) => {
        if (!r.siteKey) return;
        this.captchaActivo = true;
        setTimeout(() => {
          this.limpiarCaptcha = montarCaptcha(this.zona, 'captcha-preguntas', r.siteKey!, (token) => { this.captcha = token; });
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
          : mensajeError(e, 'No se pudo enviar el mensaje.');
      }
    });
  }
}
