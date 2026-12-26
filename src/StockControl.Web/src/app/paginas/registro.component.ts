import { Component, NgZone, OnDestroy, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService, RegistroPedidoDto } from '../servicios/api.service';
import { PiePublicoComponent } from '../pie-publico.component';
import { errorRestante, mapaErrores } from '../errores-api';

@Component({
    selector: 'sc-registro',
    imports: [FormsModule, RouterLink, PiePublicoComponent],
    template: `
    <div class="auth">
      <div class="panel auth-card">
        <div class="brand" style="border:0;padding:0 0 8px">
          <strong>TiendaCaja</strong>
          <span>Argentina</span>
        </div>
        <h1>Crear cuenta</h1>
        <p class="meta">Sos el dueño: después sumás empleados desde Usuarios.</p>
        <form (ngSubmit)="registrar()">
          <label class="field">
            Tu nombre
            <input class="wide" type="text" name="nombre" [(ngModel)]="pedido.nombre" maxlength="120" autocomplete="name" />
          </label>
          @if (erroresCampo['nombre']) { <p class="error error-campo">{{ erroresCampo['nombre'] }}</p> }
          <label class="field">
            Mail
            <input class="wide" type="email" name="email" [(ngModel)]="pedido.email" maxlength="200" autocomplete="email" />
          </label>
          @if (erroresCampo['email']) { <p class="error error-campo">{{ erroresCampo['email'] }}</p> }
          <label class="field">
            Usuario
            <input class="wide" type="text" name="usuario" [(ngModel)]="pedido.nombreUsuario" maxlength="80" autocomplete="username" />
          </label>
          @if (erroresCampo['nombreUsuario']) { <p class="error error-campo">{{ erroresCampo['nombreUsuario'] }}</p> }
          <label class="field">
            Contraseña (mín. 8, una mayúscula y un carácter especial . - ! # $ %)
            <div class="row" style="gap:6px">
              <input class="wide" [type]="verClave ? 'text' : 'password'" name="clave" [(ngModel)]="pedido.clave" maxlength="200" autocomplete="new-password" />
              <button class="btn" type="button" (click)="verClave = !verClave" [attr.aria-pressed]="verClave">{{ verClave ? 'Ocultar' : 'Ver' }}</button>
            </div>
          </label>
          @if (erroresCampo['clave']) { <p class="error error-campo">{{ erroresCampo['clave'] }}</p> }
          <label class="field">
            Repetir contraseña
            <div class="row" style="gap:6px">
              <input class="wide" [type]="verClave2 ? 'text' : 'password'" name="clave2" [(ngModel)]="clave2" maxlength="200" autocomplete="new-password" />
              <button class="btn" type="button" (click)="verClave2 = !verClave2" [attr.aria-pressed]="verClave2">{{ verClave2 ? 'Ocultar' : 'Ver' }}</button>
            </div>
          </label>
          <label class="field">
            Nombre del local
            <input class="wide" type="text" name="local" [(ngModel)]="pedido.nombreLocal" maxlength="200" />
          </label>
          @if (erroresCampo['nombreLocal']) { <p class="error error-campo">{{ erroresCampo['nombreLocal'] }}</p> }
          <input class="campo-oculto" type="text" name="sitio" [(ngModel)]="pedido.sitio" tabindex="-1" autocomplete="off" aria-hidden="true" />
          <div class="row" style="margin:8px 0 12px">
            <label class="row" style="gap:6px">
              <input type="radio" name="modalidad" value="prueba" [(ngModel)]="pedido.modalidad" />
              Probar 7 días gratis
            </label>
            <label class="row" style="gap:6px">
              <input type="radio" name="modalidad" value="pagar" [(ngModel)]="pedido.modalidad" />
              Pagar ahora
            </label>
          </div>
          <label class="check" style="margin:4px 0 16px">
            <input type="checkbox" name="acepta" [(ngModel)]="pedido.aceptaTerminos" />
            <span>Acepto los <a routerLink="/terminos" target="_blank" rel="noopener" (click)="$event.stopPropagation()">términos</a> y la <a routerLink="/privacidad" target="_blank" rel="noopener" (click)="$event.stopPropagation()">política de privacidad</a>.</span>
          </label>
          @if (captchaActivo) {
            <div id="captcha-registro" class="captcha"></div>
          }
          @if (error) {
            <p class="error">{{ error }}</p>
          }
          @if (aviso) {
            <p>{{ aviso }}</p>
            <a class="btn btn-primary wide" routerLink="/login">Ir a entrar</a>
          } @else {
            <button class="btn btn-primary wide" type="submit" [disabled]="cargando || (captchaActivo && !pedido.captcha)">Crear cuenta</button>
          }
        </form>
        <p class="meta" style="margin-top:16px">¿Ya tenés cuenta? <a routerLink="/login">Entrá</a> · <a routerLink="/">Inicio</a></p>
      </div>
    </div>
    <sc-pie-publico />
  `,
    changeDetection: ChangeDetectionStrategy.Eager,
    styles: `
    .captcha { margin: 4px 0 12px; min-height: 65px; }
  `
})
export class RegistroComponent implements OnInit, OnDestroy {
  pedido: RegistroPedidoDto = {
    nombre: '',
    email: '',
    nombreUsuario: '',
    nombreLocal: '',
    modalidad: 'prueba',
    clave: '',
    sitio: '',
    captcha: '',
    aceptaTerminos: false
  };
  clave2 = '';
  verClave = false;
  verClave2 = false;
  error = '';
  erroresCampo: Record<string, string> = {};
  aviso = '';
  cargando = false;
  captchaActivo = false;
  private widget: string | null = null;

  constructor(
    private readonly api: ApiService,
    private readonly router: Router,
    private readonly zona: NgZone
  ) {}

  ngOnInit(): void {
    document.title = 'TiendaCaja — crear cuenta';
    this.api.captchaRegistro().subscribe({
      next: (r) => {
        if (!r.siteKey) return;
        this.captchaActivo = true;
        setTimeout(() => this.mostrarCaptcha(r.siteKey!), 0);
      }
    });
  }

  ngOnDestroy(): void {
    const api = this.turnstile();
    if (api && this.widget) api.remove(this.widget);
  }

  registrar(): void {
    this.error = this.validar();
    this.erroresCampo = {};
    this.aviso = '';
    if (this.error) return;
    this.cargando = true;
    this.api.registrar(this.pedido).subscribe({
      next: (r) => {
        this.cargando = false;
        if (r?.pendiente) {
          this.aviso = 'Te enviamos un mail. Abrí el enlace para activar la cuenta.';
          return;
        }
        if (!r?.token) {
          this.error = 'No se pudo crear la cuenta.';
          return;
        }
        void this.router.navigate(['/login'], { queryParams: { creada: '1' } });
      },
      error: (err) => {
        this.erroresCampo = mapaErrores(err);
        this.error = err.status === 429
          ? 'Demasiados intentos. Esperá un minuto.'
          : errorRestante(err, 'No se pudo crear la cuenta.', ['nombre', 'email', 'nombreUsuario', 'clave', 'nombreLocal']);
        this.cargando = false;
      }
    });
  }

  private mostrarCaptcha(siteKey: string): void {
    const pintar = () => this.zona.run(() => {
      const api = this.turnstile();
      const caja = document.getElementById('captcha-registro');
      if (!api || !caja || this.widget) return;
      this.widget = api.render(caja, {
        sitekey: siteKey,
        theme: document.documentElement.getAttribute('data-tema') === 'oscuro' ? 'dark' : 'light',
        callback: (token: string) => this.zona.run(() => { this.pedido.captcha = token; }),
        'expired-callback': () => this.zona.run(() => { this.pedido.captcha = ''; }),
        'error-callback': () => this.zona.run(() => { this.error = 'No se pudo cargar la verificación.'; })
      });
    });
    if (this.turnstile()) {
      pintar();
      return;
    }
    const script = document.createElement('script');
    script.src = 'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit';
    script.async = true;
    script.onload = () => pintar();
    script.onerror = () => this.zona.run(() => { this.error = 'No se pudo cargar la verificación.'; });
    document.head.appendChild(script);
  }

  private turnstile(): { render(el: HTMLElement, opts: object): string; remove(id: string): void } | undefined {
    return (window as unknown as { turnstile?: { render(el: HTMLElement, opts: object): string; remove(id: string): void } }).turnstile;
  }

  private validar(): string {
    const p = this.pedido;
    if (!p.nombre.trim() || !p.email.trim() || !p.nombreUsuario.trim() || !p.nombreLocal.trim())
      return 'Completá todos los datos.';
    if (p.clave.length < 8 || !/[A-ZÁÉÍÓÚÑ]/.test(p.clave) || !/[^A-Za-z0-9ÁÉÍÓÚáéíóúÑñ\s]/.test(p.clave))
      return 'La contraseña debe tener al menos 8 caracteres, una mayúscula y un carácter especial (ej: . - ! # $ %).';
    if (p.clave !== this.clave2) return 'Las contraseñas no coinciden.';
    if (!p.aceptaTerminos) return 'Tenés que aceptar los términos y la política de privacidad.';
    return '';
  }
}
