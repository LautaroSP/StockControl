import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiService } from '../servicios/api.service';
import { SesionService } from '../servicios/sesion.service';
import { TemaComponent } from '../tema.component';
import { PiePublicoComponent } from '../pie-publico.component';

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
        <p class="meta">Usuario y contraseña del local.</p>
        <form (ngSubmit)="entrar()">
          <label class="field">
            Usuario
            <input class="wide" type="text" name="usuario" [(ngModel)]="usuario" autocomplete="username" />
          </label>
          <label class="field">
            Contraseña
            <div class="row" style="gap:6px">
              <input class="wide" [type]="verClave ? 'text' : 'password'" name="clave" [(ngModel)]="clave" autocomplete="current-password" />
              <button class="btn" type="button" (click)="verClave = !verClave" [attr.aria-pressed]="verClave">{{ verClave ? 'Ocultar' : 'Ver' }}</button>
            </div>
          </label>
          @if (error) {
            <p class="error">{{ error }}</p>
          }
          <button class="btn btn-primary wide" type="submit" [disabled]="cargando">Entrar</button>
        </form>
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
  aviso = '';
  cargando = false;

  constructor(
    private readonly api: ApiService,
    private readonly sesion: SesionService,
    private readonly router: Router,
    ruta: ActivatedRoute
  ) {
    document.title = 'TiendaCaja — entrar';
    if (ruta.snapshot.queryParamMap.get('creada') === '1') {
      this.aviso = 'Cuenta creada. El mail de confirmación todavía no está activo: entrá con tu usuario.';
      this.sesion.salir();
    } else if (sesion.hayToken())
      router.navigateByUrl(this.destino());
  }

  entrar(): void {
    this.error = '';
    this.cargando = true;
    this.api.login(this.usuario.trim(), this.clave).subscribe({
      next: (r) => {
        this.sesion.guardarLogin(r.token, r.rol, r.nombre, r.terminosVigentes);
        this.router.navigateByUrl(r.rol === 'admin' ? '/admin' : '/locales');
      },
      error: (err) => {
        this.error = err.status === 0
          ? 'No se pudo conectar con la API. ¿Está corriendo en el puerto 5263?'
          : typeof err.error === 'string'
            ? err.error
            : 'Usuario o contraseña incorrectos.';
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
