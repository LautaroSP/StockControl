import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService } from '../servicios/api.service';
import { TemaComponent } from '../tema.component';
import { PiePublicoComponent } from '../pie-publico.component';
import { errorRestante, mapaErrores, mensajeError } from '../errores-api';

@Component({
    selector: 'sc-recuperar',
    imports: [FormsModule, RouterLink, TemaComponent, PiePublicoComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <sc-tema />
    <div class="auth" style="padding-top:72px">
      <div class="panel auth-card">
        <div class="brand" style="border:0;padding:0 0 8px">
          <strong>TiendaCaja</strong>
          <span>Recuperar la contraseña</span>
        </div>
        @if (cambiada) {
          <h1>Listo</h1>
          <p>Ya podés entrar con la contraseña nueva. Las sesiones abiertas se cerraron.</p>
          <a class="btn btn-primary wide" routerLink="/login">Entrar</a>
        } @else if (token) {
          <h1>Contraseña nueva</h1>
          <form (ngSubmit)="guardar()">
            <label class="field">Contraseña nueva (mínimo 8)
              <input class="wide" type="password" name="clave" minlength="8" autocomplete="new-password" [(ngModel)]="clave" />
            </label>
            @if (erroresCampo['clave']) { <p class="error error-campo">{{ erroresCampo['clave'] }}</p> }
            <label class="field">Repetila
              <input class="wide" type="password" name="clave2" autocomplete="new-password" [(ngModel)]="clave2" />
            </label>
            @if (error) { <p class="error">{{ error }}</p> }
            <button class="btn btn-primary wide" type="submit" [disabled]="enviando">Guardar</button>
          </form>
        } @else {
          <h1>¿Olvidaste tu contraseña?</h1>
          <p class="meta">Para el dueño y el socio. Si sos empleado, pedile al dueño que te la cambie desde Usuarios.</p>
          @if (aviso) {
            <p>{{ aviso }}</p>
          } @else {
            <form (ngSubmit)="pedir()">
              <label class="field">Mail o usuario
                <input class="wide" type="text" name="identificador" maxlength="200" autocomplete="username" [(ngModel)]="identificador" />
              </label>
              @if (erroresCampo['identificador']) { <p class="error error-campo">{{ erroresCampo['identificador'] }}</p> }
              @if (error) { <p class="error">{{ error }}</p> }
              <button class="btn btn-primary wide" type="submit" [disabled]="enviando">{{ enviando ? 'Enviando...' : 'Mandame el link' }}</button>
            </form>
          }
        }
        <p class="meta" style="margin-top:12px"><a routerLink="/login">Volver a entrar</a> · <a routerLink="/">Inicio</a></p>
      </div>
    </div>
    <sc-pie-publico />
  `
})
export class RecuperarComponent implements OnInit {
  token = '';
  identificador = '';
  clave = '';
  clave2 = '';
  aviso = '';
  error = '';
  erroresCampo: Record<string, string> = {};
  enviando = false;
  cambiada = false;

  constructor(
    private readonly ruta: ActivatedRoute,
    private readonly api: ApiService
  ) {}

  ngOnInit(): void {
    document.title = 'TiendaCaja — recuperar la contraseña';
    this.token = this.ruta.snapshot.queryParamMap.get('token') ?? '';
  }

  pedir(): void {
    if (!this.identificador.trim()) {
      this.error = 'Escribí tu mail o tu usuario.';
      return;
    }
    this.enviando = true;
    this.error = '';
    this.erroresCampo = {};
    this.api.recuperarClave(this.identificador.trim()).subscribe({
      next: (r) => {
        this.enviando = false;
        this.aviso = r.mensaje;
      },
      error: (e) => {
        this.enviando = false;
        this.erroresCampo = mapaErrores(e);
        this.error = e.status === 429
          ? 'Demasiados pedidos. Probá de nuevo en unos minutos.'
          : errorRestante(e, 'No se pudo mandar el pedido.', ['identificador']);
      }
    });
  }

  guardar(): void {
    if (this.clave.length < 8 || !/[A-ZÁÉÍÓÚÑ]/.test(this.clave) || !/[^A-Za-z0-9ÁÉÍÓÚáéíóúÑñ\s]/.test(this.clave)) {
      this.error = 'La contraseña debe tener al menos 8 caracteres, una mayúscula y un carácter especial (ej: . - ! # $ %).';
      return;
    }
    if (this.clave !== this.clave2) {
      this.error = 'Las dos contraseñas no coinciden.';
      return;
    }
    this.enviando = true;
    this.error = '';
    this.erroresCampo = {};
    this.api.nuevaClave(this.token, this.clave).subscribe({
      next: () => {
        this.enviando = false;
        this.cambiada = true;
      },
      error: (e) => {
        this.enviando = false;
        this.erroresCampo = mapaErrores(e);
        this.error = e.status === 429
          ? 'Demasiados intentos. Probá de nuevo en unos minutos.'
          : errorRestante(e, 'No se pudo cambiar la contraseña.', ['clave']);
      }
    });
  }
}
