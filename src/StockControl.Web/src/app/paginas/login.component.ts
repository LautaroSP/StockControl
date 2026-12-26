import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiService } from '../servicios/api.service';
import { SesionService } from '../servicios/sesion.service';
import { TemaComponent } from '../tema.component';
import { PiePublicoComponent } from '../pie-publico.component';
import { errorRestante, mapaErrores, mensajeError } from '../errores-api';

@Component({
    selector: 'sc-login',
    imports: [FormsModule, RouterLink, TemaComponent, PiePublicoComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <sc-tema />
    <div class="auth" style="padding-top:72px">
      <div class="panel auth-card">
        <div class="brand" style="border:0;padding:0 0 8px">
          <strong>TiendaCaja</strong>
          <span>Argentina</span>
        </div>
        <h1>Entrar</h1>
        @if (aviso) {
          <p>{{ aviso }}</p>
        }
        @if (sesion.hayToken() && !sesion.esDemo()) {
          <p class="meta"><a routerLink="/caja">Seguir en la caja</a></p>
        }
        <p class="meta">Usuario y contraseña del local.</p>
        <form (ngSubmit)="entrar()">
          <label class="field">
            Usuario
            <input class="wide" type="text" name="usuario" [(ngModel)]="usuario" autocomplete="username" />
          </label>
          @if (erroresCampo['usuario']) { <p class="error error-campo">{{ erroresCampo['usuario'] }}</p> }
          <label class="field">
            Contraseña
            <div class="row" style="gap:6px">
              <input class="wide" [type]="verClave ? 'text' : 'password'" name="clave" [(ngModel)]="clave" autocomplete="current-password" />
              <button class="btn" type="button" (click)="verClave = !verClave" [attr.aria-pressed]="verClave">{{ verClave ? 'Ocultar' : 'Ver' }}</button>
            </div>
          </label>
          @if (erroresCampo['clave']) { <p class="error error-campo">{{ erroresCampo['clave'] }}</p> }
          @if (error) {
            <p class="error">{{ error }}</p>
          }
          <button class="btn btn-primary wide" type="submit" [disabled]="cargando">Entrar</button>
        </form>
        <button class="btn wide" type="button" style="margin-top:12px" [disabled]="cargando" (click)="probarDemo()">Probar la demo</button>
        <p class="meta" style="margin-top:12px"><a routerLink="/recuperar">¿Olvidaste tu contraseña?</a></p>
        <p class="meta" style="margin-top:12px">¿No tenés cuenta? <a routerLink="/registro">Registrate</a></p>
        <p class="meta"><a routerLink="/">Inicio</a> · <a routerLink="/terminos" target="_blank" rel="noopener">Términos</a> · <a routerLink="/privacidad" target="_blank" rel="noopener">Privacidad</a></p>
      </div>
    </div>
    <sc-pie-publico />
  `
})
export class LoginComponent {
  usuario = '';
  clave = '';
  verClave = false;
  error = '';
  erroresCampo: Record<string, string> = {};
  aviso = '';
  cargando = false;

  constructor(
    private readonly api: ApiService,
    readonly sesion: SesionService,
    private readonly router: Router,
    ruta: ActivatedRoute
  ) {
    document.title = 'TiendaCaja — entrar';
    if (ruta.snapshot.queryParamMap.get('creada') === '1') {
      this.aviso = 'Cuenta creada. El mail de confirmación todavía no está activo: entrá con tu usuario.';
      this.sesion.salir();
    } else if (sesion.hayToken()) {
      this.aviso = 'Ya tenés una sesión abierta. Podés seguir o probar la demo sin cerrarla.';
    }
  }

  probarDemo(): void {
    this.error = '';
    this.cargando = true;
    this.api.entrarDemo().subscribe({
      next: (r) => {
        this.sesion.guardarLogin(r.token, r.rol, r.nombre, r.terminosVigentes);
        this.sesion.guardarLocal(r.token, r.idLocal, r.nombreLocal, r.configuracionGuardada);
        this.sesion.guardarCaja(r.token, r.nroCaja);
        void this.router.navigateByUrl('/caja');
      },
      error: (err) => {
        this.error = err.status === 0
          ? 'No se puede comunicar con el servidor. Intentá más tarde.'
          : mensajeError(err, 'Intentá más tarde.');
        this.cargando = false;
      }
    });
  }

  entrar(): void {
    this.error = '';
    this.erroresCampo = {};
    this.cargando = true;
    this.api.login(this.usuario.trim(), this.clave).subscribe({
      next: (r) => {
        this.sesion.guardarLogin(r.token, r.rol, r.nombre, r.terminosVigentes);
        this.router.navigateByUrl(r.rol === 'admin' ? '/admin' : '/locales');
      },
      error: (err) => {
        this.erroresCampo = mapaErrores(err);
        this.error = err.status === 0
          ? 'No se puede comunicar con el servidor. Intentá más tarde.'
          : errorRestante(err, 'Usuario o contraseña incorrectos.', ['usuario', 'clave']);
        this.cargando = false;
      }
    });
  }

  private destino(): string {
    if (this.sesion.rol() === 'admin') return '/admin';
    if (!this.sesion.idLocal()) return '/locales';
    return this.sesion.inicioDelLocal('', this.sesion.configuracionGuardada());
  }
}
