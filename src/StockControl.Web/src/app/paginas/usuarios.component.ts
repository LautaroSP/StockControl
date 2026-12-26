import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, UsuarioDto } from '../servicios/api.service';
import { DialogoService } from '../servicios/dialogo.service';
import { SesionService } from '../servicios/sesion.service';
import { errorRestante, mapaErrores, mensajeError } from '../errores-api';

@Component({
    selector: 'sc-usuarios',
    imports: [FormsModule],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <div class="topbar">
      <h1>Usuarios</h1>
      <button class="btn btn-primary" type="button" (click)="nuevo()">Nuevo usuario</button>
    </div>
    @if (error) { <p class="error">{{ error }}</p> }
    <section class="panel">
      @if (!cargando && usuarios.length === 0) {
        <p class="meta">No hay usuarios.</p>
      }
      <table class="data tabla-usuarios">
        <thead><tr><th>Nombre</th><th>Usuario</th><th>Rol</th><th>Locales</th><th>Estado</th><th></th></tr></thead>
        <tbody>
          @for (usuario of usuarios; track usuario.id) {
            <tr>
              <td data-etiqueta="Nombre">{{ usuario.nombre }}</td>
              <td data-etiqueta="Usuario">{{ usuario.nombreUsuario }}</td>
              <td data-etiqueta="Rol">{{ etiquetaRol(usuario.rol) }}</td>
              <td data-etiqueta="Locales">{{ nombresLocales(usuario) }}</td>
              <td data-etiqueta="Estado">{{ usuario.activo ? 'Activo' : 'Inactivo' }}</td>
              <td class="num acciones">
                @if (puedeEditar(usuario)) {
                  <button class="btn" type="button" (click)="editar(usuario)">Editar</button>
                  @if (usuario.activo) {
                    <button class="btn btn-danger" type="button" (click)="cambiarEstado(usuario, false)">Desactivar</button>
                  } @else {
                    <button class="btn" type="button" (click)="cambiarEstado(usuario, true)">Activar</button>
                  }
                  <button class="btn" type="button" (click)="resetearClave(usuario)">Reiniciar clave</button>
                  @if (sesion.esDuenoTitular()) {
                    <button class="btn" type="button" (click)="cerrarSesiones(usuario)">Cerrar sesiones</button>
                  }
                }
              </td>
            </tr>
          }
        </tbody>
      </table>
    </section>

    <div class="modal-back" [class.show]="formAbierto">
      <div class="modal">
        <h2 style="margin:0 0 8px;font-size:18px">{{ editando ? 'Editar usuario' : 'Nuevo usuario' }}</h2>
        <label class="field">Nombre <input class="wide" type="text" [(ngModel)]="form.nombre" /></label>
        @if (erroresCampo['nombre']) { <p class="error error-campo">{{ erroresCampo['nombre'] }}</p> }
        <label class="field">Usuario <input class="wide" type="text" [(ngModel)]="form.nombreUsuario" [disabled]="!!editando" /></label>
        @if (erroresCampo['nombreUsuario']) { <p class="error error-campo">{{ erroresCampo['nombreUsuario'] }}</p> }
        @if (!editando) {
          <label class="field">Clave inicial (mínimo 8) <input class="wide" type="password" minlength="8" [(ngModel)]="form.clave" /></label>
          @if (erroresCampo['clave']) { <p class="error error-campo">{{ erroresCampo['clave'] }}</p> }
        }
        <label class="field">Rol
          <select class="wide" [(ngModel)]="form.rol">
            <option value="empleado">Empleado</option>
            @if (sesion.esDuenoTitular()) { <option value="socio">Socio</option> }
          </select>
        </label>
        <p class="meta">Locales de la cuenta. El usuario puede entrar a uno o a varios.</p>
        @for (local of locales; track local.idLocal) {
          <label class="check">
            <input type="checkbox" [checked]="form.idsLocal.includes(local.idLocal)" (change)="alternarLocal(local.idLocal, $event)" />
            {{ local.nombre }}
          </label>
        }
        <div class="row" style="margin-top:12px">
          <button class="btn btn-primary grow" type="button" (click)="guardar()">Guardar</button>
          <button class="btn" type="button" (click)="formAbierto = false">Cancelar</button>
        </div>
      </div>
    </div>
  `
})
export class UsuariosComponent implements OnInit {
  usuarios: UsuarioDto[] = [];
  locales: { idLocal: number; nombre: string }[] = [];
  formAbierto = false;
  cargando = false;
  error = '';
  erroresCampo: Record<string, string> = {};
  editando: UsuarioDto | null = null;
  form = this.formulario();

  constructor(readonly api: ApiService, readonly sesion: SesionService, private readonly dialogo: DialogoService) {}

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.cargando = true;
    this.api.usuarios().subscribe({
      next: (r) => {
        this.usuarios = r.usuarios;
        this.locales = r.locales;
        this.cargando = false;
      },
      error: (e) => { this.error = this.mensaje(e, 'No se pudieron cargar los usuarios.'); this.cargando = false; }
    });
  }

  nuevo(): void {
    this.editando = null;
    this.form = this.formulario();
    this.form.idsLocal = this.sesion.idLocal() ? [this.sesion.idLocal()] : [];
    this.erroresCampo = {};
    this.error = '';
    this.formAbierto = true;
  }

  editar(usuario: UsuarioDto): void {
    this.editando = usuario;
    this.form = {
      nombre: usuario.nombre,
      nombreUsuario: usuario.nombreUsuario,
      rol: usuario.rol === 'socio' && !this.sesion.esDuenoTitular() ? 'empleado' : usuario.rol,
      idsLocal: usuario.locales.map((l) => l.idLocal),
      clave: ''
    };
    this.erroresCampo = {};
    this.error = '';
    this.formAbierto = true;
  }

  alternarLocal(idLocal: number, event: Event): void {
    const marcado = (event.target as HTMLInputElement).checked;
    this.form.idsLocal = marcado
      ? [...this.form.idsLocal, idLocal]
      : this.form.idsLocal.filter((id) => id !== idLocal);
  }

  guardar(): void {
    this.erroresCampo = {};
    this.error = '';
    if (!this.form.nombre.trim() || !this.form.nombreUsuario.trim() || this.form.idsLocal.length === 0) {
      this.error = 'Nombre, usuario y al menos un local son obligatorios.';
      return;
    }
    const observable = this.editando
      ? this.api.editarUsuario(this.editando.id, { ...this.form, nombre: this.form.nombre.trim(), nombreUsuario: this.form.nombreUsuario.trim() })
      : this.api.crearUsuario({ ...this.form, nombre: this.form.nombre.trim(), nombreUsuario: this.form.nombreUsuario.trim(), clave: this.form.clave });
    observable.subscribe({
      next: () => { this.formAbierto = false; this.error = ''; this.cargar(); },
      error: (e) => {
        this.erroresCampo = mapaErrores(e);
        this.error = errorRestante(e, 'No se pudo guardar el usuario.', ['nombre', 'nombreUsuario', 'clave', 'rol']);
      }
    });
  }

  async cambiarEstado(usuario: UsuarioDto, activo: boolean): Promise<void> {
    if (!activo && !await this.dialogo.confirmar(`¿Desactivar a ${usuario.nombre}?`)) return;
    this.api.cambiarEstadoUsuario(usuario.id, activo).subscribe({
      next: () => this.cargar(),
      error: (e) => (this.error = this.mensaje(e, 'No se pudo cambiar el estado.'))
    });
  }

  async resetearClave(usuario: UsuarioDto): Promise<void> {
    const clave = await this.dialogo.pedir(`Nueva clave para ${usuario.nombre}`, '', true);
    if (!clave) return;
    this.api.resetearClaveUsuario(usuario.id, clave).subscribe({
      next: () => (this.error = ''),
      error: (e) => (this.error = this.mensaje(e, 'No se pudo resetear la clave.'))
    });
  }

  async cerrarSesiones(usuario: UsuarioDto): Promise<void> {
    if (!await this.dialogo.confirmar(`¿Cerrar las sesiones de ${usuario.nombre}?`)) return;
    this.api.cerrarSesionesUsuario(usuario.id).subscribe({
      next: () => (this.error = ''),
      error: (e) => (this.error = this.mensaje(e, 'No se pudieron cerrar las sesiones.'))
    });
  }

  nombresLocales(usuario: UsuarioDto): string {
    return usuario.locales.map((l) => l.nombre).join(', ');
  }

  etiquetaRol(rol: string): string {
    return rol === 'socio' ? 'Socio' : rol === 'dueno' ? 'Dueño' : 'Empleado';
  }

  puedeEditar(usuario: UsuarioDto): boolean {
    return this.sesion.esDuenoTitular() || usuario.rol === 'empleado';
  }

  private formulario() {
    return { nombre: '', nombreUsuario: '', rol: 'empleado', idsLocal: [] as number[], clave: '' };
  }

  private mensaje(error: { error?: unknown }, defecto: string): string {
    return mensajeError(error, defecto);
  }
}
