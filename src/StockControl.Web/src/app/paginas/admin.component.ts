import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService, ArrepentimientoAdminDto, CorteAdminDto, LocalAdminDto, LocalPlataformaDto, MensajeContactoDto, PlanPublico, ResolverArrepentimientoDto, UsuarioAdminDto, UsuarioCreadoDto } from '../servicios/api.service';
import { DialogoService } from '../servicios/dialogo.service';
import { SesionService } from '../servicios/sesion.service';
import { TemaComponent } from '../tema.component';
import { GestionTiendaAdminComponent } from './gestion-tienda-admin.component';
import { errorRestante, mapaErrores, mensajeError } from '../errores-api';

@Component({
    selector: 'sc-admin',
    imports: [DatePipe, FormsModule, GestionTiendaAdminComponent, NgTemplateOutlet, RouterLink, TemaComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <sc-tema />
    <div class="auth" style="align-items:start;padding-top:72px">
      <div style="width:min(880px,100%)">
        <div class="topbar">
          <div>
            <h1>Panel de admin</h1>
            <p class="meta">Dueños registrados. Un clic muestra sus locales.</p>
          </div>
          <div class="row">
            <a class="btn" routerLink="/locales">Mis locales</a>
            <button class="btn" type="button" (click)="salir()">Salir</button>
          </div>
        </div>

        <section class="panel pad" style="margin-bottom:16px">
          <h2 style="margin:0 0 8px;font-size:16px">Alta de local</h2>
          <p class="meta">El primer local del dueño tiene 7 días de prueba. Si ya tiene uno, el siguiente espera el pago.</p>
          <div class="row">
            <label class="check">
              <input type="checkbox" [(ngModel)]="crearDueno" />
              Crear dueño en este paso
            </label>
            @if (!crearDueno) {
              <label class="field" style="margin:0;min-width:220px">
                Dueño
                <select [(ngModel)]="idDueno" (ngModelChange)="idLocalOrigen = 0">
                  <option [ngValue]="0">Elegí un dueño</option>
                  @for (u of usuarios; track u.id) {
                    @if (u.rol === 'dueno') {
                      <option [ngValue]="u.id">{{ u.nombre }} ({{ u.nombreUsuario }})</option>
                    }
                  }
                </select>
              </label>
            }
            <label class="field grow" style="margin:0">
              Nombre del local
              <input class="wide" type="text" [(ngModel)]="nombreLocal" />
            </label>
            @if (erroresCampo['nombre']) { <p class="error error-campo">{{ erroresCampo['nombre'] }}</p> }
            @if (!crearDueno && localesDelDueno.length) {
              <label class="field" style="margin:0;min-width:220px">
                Copiar productos de
                <select [(ngModel)]="idLocalOrigen">
                  <option [ngValue]="0">No copiar</option>
                  @for (l of localesDelDueno; track l.idLocal) {
                    <option [ngValue]="l.idLocal">{{ l.nombre }}</option>
                  }
                </select>
              </label>
            }
            <button class="btn btn-primary" type="button" (click)="crearLocal()" [disabled]="ocupado">Dar de alta</button>
          </div>
          @if (crearDueno) {
            <div class="row" style="margin-top:8px">
              <label class="field grow" style="margin:0">Nombre <input class="wide" type="text" [(ngModel)]="nombreDueno" /></label>
              @if (erroresCampo['nombreDueno']) { <p class="error error-campo">{{ erroresCampo['nombreDueno'] }}</p> }
              <label class="field grow" style="margin:0">Mail <input class="wide" type="email" [(ngModel)]="emailDueno" /></label>
              @if (erroresCampo['email']) { <p class="error error-campo">{{ erroresCampo['email'] }}</p> }
              <label class="field grow" style="margin:0">Usuario <input class="wide" type="text" [(ngModel)]="usuarioDueno" autocomplete="off" /></label>
              @if (erroresCampo['nombreUsuario']) { <p class="error error-campo">{{ erroresCampo['nombreUsuario'] }}</p> }
              <label class="field grow" style="margin:0">Clave (mínimo 8) <input class="wide" type="password" minlength="8" [(ngModel)]="claveDueno" autocomplete="new-password" /></label>
              @if (erroresCampo['claveDueno']) { <p class="error error-campo">{{ erroresCampo['claveDueno'] }}</p> }
            </div>
          }
        </section>

        @if (error) {
          <p class="error">{{ error }}</p>
        }
        @if (aviso) {
          <p class="meta">{{ aviso }}</p>
        }

        <section class="panel pad" style="margin-bottom:16px">
          <h2 style="margin:0 0 8px;font-size:16px">Este mes</h2>
          <p class="meta">{{ localesPagos }} {{ localesPagos === 1 ? 'local pago' : 'locales pagos' }} × $ {{ pesos(precioMensual) }} = $ {{ pesos(totalMes) }}. La prueba no cuenta.</p>
          <div class="row" style="margin-top:12px">
            <label class="field grow" style="margin:0">
              Teléfono de ventas
              <input class="wide" type="tel" [(ngModel)]="telefono" />
            </label>
            <label class="field grow" style="margin:0">
              Mail de contacto
              <input class="wide" type="email" [(ngModel)]="emailContacto" />
            </label>
            <label class="field" style="margin:0;min-width:180px">
              Clave maestra
              <input class="wide" type="password" [(ngModel)]="claveTelefono" autocomplete="off" />
            </label>
            <button class="btn" type="button" (click)="guardarTelefono()" [disabled]="ocupado">Guardar contacto</button>
          </div>
        </section>

        <section class="panel pad" style="margin-bottom:16px">
          <h2 style="margin:0 0 8px;font-size:16px">Precios</h2>
          <p class="meta">El mensual y el anual se ven en el inicio. Una promo activa suma una tarjeta y una opción al pagar.</p>
          @for (p of planes; track p.id) {
            <div class="panel" style="padding:12px;margin-top:8px">
              <strong>{{ p.tipo === 'promo' ? 'Promo' : p.nombre }}</strong>
              <div class="row">
                <label class="field grow" style="margin:0">Nombre <input class="wide" type="text" maxlength="40" [(ngModel)]="p.nombre" /></label>
                <label class="field" style="margin:0">$ / mes <input class="wide" type="number" min="1" [(ngModel)]="p.precioMes" /></label>
                @if (p.tipo === 'anual') {
                  <label class="field" style="margin:0">Meses <input class="wide" type="number" min="1" max="36" [(ngModel)]="p.meses" /></label>
                } @else {
                  <label class="field" style="margin:0">Meses a ese precio <input class="wide" type="number" min="1" max="36" [(ngModel)]="p.meses" /></label>
                  <label class="field" style="margin:0">Después, $ / mes <input class="wide" type="number" min="0" [(ngModel)]="p.precioDespues" /></label>
                }
                @if (p.tipo !== 'mensual') {
                  <label class="check"><input type="checkbox" [(ngModel)]="p.activo" /> Publicada</label>
                }
                <button class="btn" type="button" (click)="guardarPlan(p)" [disabled]="ocupado">Guardar</button>
              </div>
              @if (p.tipo === 'anual') {
                <p class="meta">Se cobra $ {{ pesos(p.precioMes * p.meses) }} una vez y no se renueva solo.</p>
              }
            </div>
          }
          <h3 style="margin:16px 0 8px;font-size:15px">Nueva promo</h3>
          <div class="row">
            <label class="field grow" style="margin:0">Nombre <input class="wide" type="text" maxlength="40" [(ngModel)]="promoNombre" /></label>
            <label class="field" style="margin:0">$ / mes <input class="wide" type="number" min="1" [(ngModel)]="promoPrecio" /></label>
            <label class="field" style="margin:0">Meses <input class="wide" type="number" min="1" max="36" [(ngModel)]="promoMeses" /></label>
            <label class="field" style="margin:0">Después, $ / mes <input class="wide" type="number" min="0" [(ngModel)]="promoDespues" /></label>
          </div>
          <div class="row" style="margin-top:8px">
            <label class="field" style="margin:0;min-width:180px">
              Clave maestra
              <input class="wide" type="password" [(ngModel)]="clavePlanes" autocomplete="off" />
            </label>
            <button class="btn btn-primary" type="button" (click)="crearPromo()" [disabled]="ocupado">Agregar promo</button>
          </div>
          <h3 style="margin:16px 0 8px;font-size:15px">Extra: dominio propio de tienda</h3>
          <div class="row">
            <label class="field" style="margin:0">$ / mes <input class="wide" type="number" min="0" [(ngModel)]="precioDominioPropio" /></label>
            <button class="btn btn-primary" type="button" (click)="guardarPrecioDominioPropio()" [disabled]="ocupado">Guardar extra</button>
          </div>
          <p class="meta">Se muestra en Tienda › Configuración como adicional mensual. Usa la misma clave maestra de arriba.</p>
          <h3 style="margin:16px 0 8px;font-size:15px">Texto de la gestión por pedido</h3>
          <textarea class="wide" rows="3" maxlength="200" [(ngModel)]="textoGestion"></textarea>
          <div class="row" style="margin-top:8px">
            <span class="meta">{{ textoGestion.length }} / 200</span>
            <button class="btn btn-primary" type="button" (click)="guardarTextoGestion()" [disabled]="ocupado">Guardar texto</button>
          </div>
          <p class="meta">Sale en el inicio y en las preguntas frecuentes. Usa la misma clave maestra de arriba.</p>
        </section>

        <div class="row" style="margin:0 0 8px">
          <button class="btn" type="button" [class.btn-primary]="vista === 'usuarios'" (click)="vista = 'usuarios'">Usuarios</button>
          <button class="btn" type="button" [class.btn-primary]="vista === 'locales'" (click)="vista = 'locales'">Locales</button>
          <button class="btn" type="button" [class.btn-primary]="vista === 'contacto'" (click)="verContacto()">Contacto</button>
          <button class="btn" type="button" [class.btn-primary]="vista === 'arrepentimiento'" (click)="verArrepentimiento()">Arrepentimiento</button>
          <button class="btn" type="button" [class.btn-primary]="vista === 'cortes'" (click)="verCortes()">Cortes</button>
          <button class="btn" type="button" [class.btn-primary]="vista === 'gestion'" (click)="vista = 'gestion'">Gestión tienda</button>
        </div>

        @if (vista === 'gestion') {
          <sc-gestion-tienda-admin />
        }

        @if (vista === 'arrepentimiento') {
          <section class="panel pad" style="margin-bottom:16px">
            <strong>Pedidos de arrepentimiento del abono</strong>
            <p class="meta">Pendiente, reintegrado o rechazado. Cada cambio manda un mail.</p>
            @if (arrepentimientos.length === 0) {
              <p class="meta">No hay pedidos.</p>
            } @else {
              <ul>
                @for (a of arrepentimientos; track a.codigo) {
                  <li>
                    <strong>{{ a.codigo }}</strong> · {{ a.nombre }} · {{ a.correo }}
                    @if (a.local) { · {{ a.local }} }
                    <span class="meta"> · {{ a.creado | date: 'dd/MM HH:mm' }} · {{ a.estado }}</span>
                    <span class="meta"> · {{ plazo(a) }}</span>
                    <span class="meta"> · {{ a.mailEnviado ? 'Mail enviado' : 'El mail no salió' }}</span>
                    @if (a.idAbono) { <span class="meta"> · pago {{ a.idAbono }}</span> }
                    @if (a.mensaje) { <p>{{ a.mensaje }}</p> }
                    @if (a.motivo) { <p class="meta">Motivo: {{ a.motivo }}</p> }
                    @if (a.nota) { <p class="meta">Nota: {{ a.nota }}</p> }
                    @if (a.estado === 'pendiente') {
                      <div class="row">
                        <button class="btn btn-primary" type="button" [disabled]="ocupado" (click)="reintegrar(a)">Reintegrar</button>
                        <button class="btn" type="button" [disabled]="ocupado" (click)="rechazar(a)">Rechazar</button>
                      </div>
                    }
                  </li>
                }
              </ul>
            }
          </section>
        }

        @if (vista === 'cortes') {
          <section class="panel pad" style="margin-bottom:16px">
            <strong>Cortes del servicio</strong>
            <p class="meta">Más de 48 h: 25 %. Más de 72 h: 50 %. Más de 5 días: 75 %. Más de 7 días: el mes siguiente es gratis.</p>
            <div class="row">
              <label class="field" style="margin:0">
                Inicio
                <input class="wide" type="datetime-local" [(ngModel)]="corteInicio" />
              </label>
              <label class="field" style="margin:0">
                Fin
                <input class="wide" type="datetime-local" [(ngModel)]="corteFin" />
              </label>
              <label class="field grow" style="margin:0">
                Descripción
                <input class="wide" type="text" maxlength="200" [(ngModel)]="corteDescripcion" />
              </label>
              <label class="field" style="margin:0;min-width:180px">
                Clave maestra
                <input class="wide" type="password" [(ngModel)]="claveCorte" autocomplete="off" />
              </label>
              <button class="btn btn-primary" type="button" (click)="crearCorte()" [disabled]="ocupado">Registrar corte</button>
            </div>
            @if (cortes.length === 0) {
              <p class="meta">No hay cortes.</p>
            } @else {
              <ul>
                @for (c of cortes; track c.id) {
                  <li>
                    <strong>{{ c.inicio | date: 'dd/MM/yyyy HH:mm' }} – {{ c.fin | date: 'dd/MM/yyyy HH:mm' }}</strong>
                    · {{ c.porcentaje }} %
                    · {{ c.pendientes }} {{ c.pendientes === 1 ? 'pendiente' : 'pendientes' }}
                    · {{ c.usados }} {{ c.usados === 1 ? 'usado' : 'usados' }}
                    @if (c.descripcion) { <span class="meta"> · {{ c.descripcion }}</span> }
                  </li>
                }
              </ul>
            }
          </section>
        }

        @if (vista === 'contacto') {
          <section class="panel pad" style="margin-bottom:16px">
            <div class="row">
              <strong>Formularios de contacto</strong>
              <button class="btn" type="button" (click)="alternarFormulario()" [disabled]="ocupado">
                {{ formularioActivo ? 'Desactivar formulario' : 'Activar formulario' }}
              </button>
            </div>
            <p class="meta">
              {{ formularioActivo ? 'Quien escribe en Contacto queda acá.' : 'El formulario está apagado. El teléfono y el mail siguen visibles.' }}
              Los leídos se borran a los 3 días.
            </p>
            @if (mensajes.length === 0) {
              <p class="meta">No hay mensajes.</p>
            }
            @for (m of mensajes; track m.id) {
              <article class="panel" style="margin-top:10px">
                <div class="pad">
                  <div class="row">
                    <strong>{{ m.nombre }}</strong>
                    <span class="meta">{{ m.correo }} · {{ m.creado | date: 'dd/MM/yyyy HH:mm' }}</span>
                    @if (!m.leido) {
                      <button class="btn" type="button" (click)="marcarLeido(m)" [disabled]="ocupado">Leído</button>
                    } @else {
                      <span class="meta">Leído · se borra {{ m.vence | date: 'dd/MM/yyyy HH:mm' }}</span>
                    }
                  </div>
                  <p style="white-space:pre-wrap;margin:8px 0 0">{{ m.mensaje }}</p>
                </div>
              </article>
            }
          </section>
        }

        @if (vista === 'locales') {
        @for (l of locales; track l.idLocal) {
          <article class="panel" style="margin-bottom:10px">
            <div class="pad">
              <div class="row">
                <span>
                  {{ l.cliente || 'Sin dueño' }} · {{ l.nombre }}
                  · {{ l.empleados }} {{ l.empleados === 1 ? 'empleado' : 'empleados' }}
                  · {{ l.estado }}
                  · vence {{ l.vence ? (l.vence | date: 'dd/MM/yyyy HH:mm') : '—' }}
                </span>
                @if (!l.activo) {
                  <span class="badge badge-vencido">Desactivado</span>
                }
                @if (l.exentoGestion) {
                  <span class="badge">Sin cargo de gestión</span>
                } @else {
                  <span class="badge">Gestión $ {{ pesos(l.importeGestion) }}</span>
                }
                @if (l.dominioPropioHabilitado) {
                  <span class="badge">{{ l.dominioTienda ? (l.dominioTiendaVerificado ? 'Dominio: ' + l.dominioTienda : 'Dominio pendiente: ' + l.dominioTienda) : 'Dominio propio habilitado' }}</span>
                }
              </div>
              <div class="row" style="margin-top:8px">
                <button class="btn" type="button" (click)="abrirAccion('pago', l.idLocal)">Marcar pago</button>
                <button class="btn" type="button" (click)="abrirAccion('anular', l.idLocal)">Anular pago</button>
                <button class="btn" type="button" (click)="abrirVence(l)">Vencimiento</button>
                <button class="btn" type="button" (click)="abrirGestion(l)">Configurar gestión</button>
                <button class="btn" type="button" (click)="abrirDominio(l)">{{ l.dominioPropioHabilitado ? 'Quitar dominio propio' : 'Habilitar dominio propio' }}</button>
                @if (l.activo) {
                  <button class="btn btn-danger" type="button" (click)="abrirAccion('baja', l.idLocal)">Desactivar</button>
                } @else {
                  <button class="btn" type="button" (click)="abrirAccion('activar', l.idLocal)">Activar</button>
                }
              </div>
              <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'gestion', id: l.idLocal }" />
              <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'dominio', id: l.idLocal }" />
              <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'pago', id: l.idLocal }" />
              <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'anular', id: l.idLocal }" />
              <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'vence', id: l.idLocal }" />
              <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'baja', id: l.idLocal }" />
              <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'activar', id: l.idLocal }" />
            </div>
          </article>
        }
        }

        @if (vista === 'usuarios') {
        @for (u of usuarios; track u.id) {
          <article class="panel" style="margin-bottom:10px">
            <button class="btn" type="button" style="width:100%;text-align:left" (click)="alternar(u.id)">
              {{ u.nombre }}
              <span class="meta">{{ u.nombreUsuario }} · {{ u.rol }}</span>
              @if (!u.activo) {
                <span class="badge badge-vencido">Bloqueado</span>
              }
            </button>
            @if (abierto === u.id) {
              <div class="pad">
                <h2 style="margin:0 0 8px;font-size:15px">Locales</h2>
                @if (!u.locales.length) {
                  <p class="meta">Sin locales.</p>
                } @else {
                  <div style="margin-bottom:12px">
                    @for (l of u.locales; track l.idLocal) {
                      <div class="row" style="margin-bottom:8px">
                        <span>{{ l.nombre }} · {{ l.estado }} · vence {{ l.vence ? (l.vence | date: 'dd/MM/yyyy HH:mm') : '—' }}</span>
                        <button class="btn" type="button" (click)="abrirAccion('pago', l.idLocal)">Marcar pago</button>
                        <button class="btn" type="button" (click)="abrirAccion('anular', l.idLocal)">Anular pago</button>
                        <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'pago', id: l.idLocal }" />
                        <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'anular', id: l.idLocal }" />
                      </div>
                    }
                  </div>
                }
                <div class="row">
                  <button class="btn" type="button" (click)="verCreados(u)">Ver usuarios</button>
                  @if (u.activo) {
                    <button class="btn" type="button" (click)="abrirAccion('bloquear', u.id)">Bloquear</button>
                  }
                  @if (u.rol !== 'admin') {
                    <button class="btn" type="button" (click)="pideClave = pideClave === u.id ? 0 : u.id">Hacer admin</button>
                  }
                  <button class="btn" type="button" (click)="abrirClave(u.id)">Cambiar clave</button>
                  <button class="btn" type="button" (click)="cerrarSesiones(u.id, u.nombre)">Cerrar sesiones</button>
                  <button class="btn btn-danger" type="button" (click)="abrirAccion('eliminar', u.id)">Eliminar</button>
                </div>
                <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'bloquear', id: u.id }" />
                <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'eliminar', id: u.id }" />
                @if (cambiaClave === u.id) {
                  <label class="field">
                    Nueva clave (mínimo 8)
                    <input class="wide" type="password" [(ngModel)]="nuevaClave" autocomplete="new-password" />
                  </label>
                  <label class="field">
                    Clave maestra
                    <input class="wide" type="password" [(ngModel)]="claveMaestra" autocomplete="off" />
                  </label>
                  <button class="btn btn-primary" type="button" (click)="guardarClave(u.id)" [disabled]="ocupado">Guardar clave</button>
                }
                @if (pideClave === u.id) {
                  <label class="field">
                    Clave maestra
                    <input class="wide" type="password" [(ngModel)]="clave" autocomplete="off" />
                  </label>
                  <button class="btn btn-primary" type="button" (click)="hacerAdmin(u)" [disabled]="ocupado">Confirmar admin</button>
                }
                @if (creadosDe === u.id) {
                  <h2 style="margin:14px 0 8px;font-size:15px">Usuarios de este dueño</h2>
                  @if (!creados.length) {
                    <p class="meta">No creó empleados ni socios.</p>
                  }
                  @for (c of creados; track c.id) {
                    <div class="row" style="margin-bottom:8px">
                      <span>{{ c.nombre }} · {{ c.nombreUsuario }} · {{ c.rol }}</span>
                      @if (!c.activo) {
                        <span class="badge badge-vencido">Bloqueado</span>
                      } @else {
                        <button class="btn" type="button" (click)="abrirAccion('bloquear', c.id)">Bloquear</button>
                      }
                      <button class="btn" type="button" (click)="abrirClave(c.id)">Cambiar clave</button>
                      <button class="btn" type="button" (click)="cerrarSesiones(c.id, c.nombre)">Cerrar sesiones</button>
                      <button class="btn btn-danger" type="button" (click)="abrirAccion('eliminar', c.id)">Eliminar</button>
                    </div>
                    <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'bloquear', id: c.id }" />
                    <ng-container *ngTemplateOutlet="maestra; context: { tipo: 'eliminar', id: c.id }" />
                    @if (cambiaClave === c.id) {
                      <label class="field">
                        Nueva clave (mínimo 8)
                        <input class="wide" type="password" [(ngModel)]="nuevaClave" autocomplete="new-password" />
                      </label>
                      <label class="field">
                        Clave maestra
                        <input class="wide" type="password" [(ngModel)]="claveMaestra" autocomplete="off" />
                      </label>
                      <button class="btn btn-primary" type="button" (click)="guardarClave(c.id)" [disabled]="ocupado">Guardar clave</button>
                    }
                  }
                }
              </div>
            }
          </article>
        }
        }
      </div>
    </div>
    <ng-template #maestra let-tipo="tipo" let-id="id">
      @if (accion === tipo && accionId === id) {
        @if (tipo === 'pago') {
          <label class="field">
            Cómo pagó
            <select [(ngModel)]="canal">
              <option value="transferencia">Transferencia</option>
              <option value="efectivo">Efectivo</option>
              <option value="ventas">Hablé con ventas</option>
            </select>
          </label>
        }
        @if (tipo === 'vence') {
          <label class="field">
            Vencimiento
            <input class="wide" type="datetime-local" [(ngModel)]="vence" />
          </label>
        }
        @if (tipo === 'gestion') {
          <label class="field">
            Importe por pedido ($)
            <input class="wide" type="number" min="0" max="100000" step="1" [(ngModel)]="importeGestion" />
          </label>
          <label class="field" style="display:flex;align-items:center;gap:8px">
            <input type="checkbox" [(ngModel)]="exentoGestion" />
            No cobrar gestión a este local
          </label>
        }
        <label class="field">
          Clave maestra
          <input class="wide" type="password" [(ngModel)]="claveAccion" autocomplete="off" />
        </label>
        <button class="btn btn-primary" type="button" (click)="confirmarAccion()" [disabled]="ocupado">Confirmar</button>
      }
    </ng-template>
  `
})
export class AdminComponent implements OnInit {
  usuarios: UsuarioAdminDto[] = [];
  locales: LocalPlataformaDto[] = [];
  vista: 'usuarios' | 'locales' | 'contacto' | 'gestion' | 'arrepentimiento' | 'cortes' = 'usuarios';
  arrepentimientos: ArrepentimientoAdminDto[] = [];
  cortes: CorteAdminDto[] = [];
  corteInicio = '';
  corteFin = '';
  corteDescripcion = '';
  claveCorte = '';
  mensajes: MensajeContactoDto[] = [];
  formularioActivo = true;
  totalMes = 0;
  precioMensual = 20000;
  planes: PlanPublico[] = [];
  promoNombre = '';
  promoPrecio = 15000;
  promoMeses = 1;
  promoDespues = 20000;
  precioDominioPropio = 5000;
  textoGestion = '';
  dominioHabilitado = false;
  clavePlanes = '';
  localesPagos = 0;
  telefono = '';
  emailContacto = '';
  claveTelefono = '';
  crearDueno = false;
  nombreDueno = '';
  emailDueno = '';
  usuarioDueno = '';
  claveDueno = '';
  canal = 'transferencia';
  vence = '';
  importeGestion = 500;
  exentoGestion = false;
  creados: UsuarioCreadoDto[] = [];
  abierto = 0;
  creadosDe = 0;
  pideClave = 0;
  cambiaClave = 0;
  accion = '';
  accionId = 0;
  idDueno = 0;
  idLocalOrigen = 0;
  nombreLocal = '';
  clave = '';
  nuevaClave = '';
  claveMaestra = '';
  claveAccion = '';
  error = '';
  erroresCampo: Record<string, string> = {};
  aviso = '';
  ocupado = false;

  constructor(
    private readonly api: ApiService,
    private readonly sesion: SesionService,
    private readonly router: Router,
    private readonly dialogo: DialogoService
  ) {}

  ngOnInit(): void {
    this.cargar();
    this.cargarPlanes();
  }

  alternar(id: number): void {
    this.abierto = this.abierto === id ? 0 : id;
    this.creadosDe = 0;
    this.pideClave = 0;
    this.cambiaClave = 0;
    this.accion = '';
    this.clave = '';
    this.nuevaClave = '';
    this.claveMaestra = '';
    this.claveAccion = '';
    this.error = '';
    this.aviso = '';
  }

  abrirAccion(tipo: string, id: number): void {
    if (this.accion === tipo && this.accionId === id) {
      this.accion = '';
      this.claveAccion = '';
      return;
    }
    this.accion = tipo;
    this.accionId = id;
    this.claveAccion = '';
    this.cambiaClave = 0;
    this.pideClave = 0;
    this.error = '';
    this.aviso = '';
  }

  abrirGestion(local: LocalPlataformaDto): void {
    if (this.accion === 'gestion' && this.accionId === local.idLocal) {
      this.accion = '';
      this.claveAccion = '';
      return;
    }
    this.accion = 'gestion';
    this.accionId = local.idLocal;
    this.importeGestion = local.importeGestion ?? 500;
    this.exentoGestion = local.exentoGestion;
    this.claveAccion = '';
    this.cambiaClave = 0;
    this.pideClave = 0;
    this.error = '';
    this.aviso = '';
  }

  abrirDominio(local: LocalPlataformaDto): void {
    if (this.accion === 'dominio' && this.accionId === local.idLocal) {
      this.accion = '';
      this.claveAccion = '';
      return;
    }
    this.accion = 'dominio';
    this.accionId = local.idLocal;
    this.dominioHabilitado = !local.dominioPropioHabilitado;
    this.claveAccion = '';
    this.cambiaClave = 0;
    this.pideClave = 0;
    this.error = '';
    this.aviso = '';
  }

  guardarTextoGestion(): void {
    this.ocupado = true;
    this.error = '';
    this.aviso = '';
    this.api.guardarTextoGestionAdmin(this.textoGestion, this.clavePlanes).subscribe({
      next: (r) => {
        this.ocupado = false;
        this.textoGestion = r.texto;
        this.clavePlanes = '';
        this.aviso = 'Texto de la gestión guardado.';
      },
      error: (e) => {
        this.ocupado = false;
        this.error = mensajeError(e ?? {}, 'No se pudo guardar el texto.');
      }
    });
  }

  guardarPrecioDominioPropio(): void {
    this.ocupado = true;
    this.error = '';
    this.aviso = '';
    this.api.guardarPrecioDominioPropioAdmin(Number(this.precioDominioPropio), this.clavePlanes).subscribe({
      next: (r) => {
        this.ocupado = false;
        this.precioDominioPropio = r.precioDominioPropio;
        this.clavePlanes = '';
        this.aviso = 'Precio del extra guardado.';
      },
      error: (e) => {
        this.ocupado = false;
        this.error = mensajeError(e ?? {}, 'No se pudo guardar el precio.');
      }
    });
  }

  confirmarAccion(): void {
    const tipo = this.accion;
    const id = this.accionId;
    const clave = this.claveAccion;
    this.ocupado = true;
    const pedido = tipo === 'pago' ? this.api.marcarPagoAdmin(id, clave, this.canal)
      : tipo === 'anular' ? this.api.anularPagoAdmin(id, clave)
      : tipo === 'vence' ? this.api.cambiarVencimientoAdmin(id, this.vence, clave)
      : tipo === 'baja' ? this.api.desactivarLocal(id, clave)
      : tipo === 'activar' ? this.api.activarLocal(id, clave)
      : tipo === 'gestion' ? this.api.configurarGestionAdmin(id, this.importeGestion, this.exentoGestion, clave)
      : tipo === 'dominio' ? this.api.habilitarDominioPropioAdmin(id, this.dominioHabilitado, clave)
      : tipo === 'bloquear' ? this.api.bloquearUsuario(id, clave)
      : this.api.eliminarUsuario(id, clave);
    pedido.subscribe({
      next: () => {
        this.ocupado = false;
        this.accion = '';
        this.claveAccion = '';
        this.error = '';
        if (tipo === 'eliminar' && id === this.abierto) {
          this.abierto = 0;
          this.creadosDe = 0;
        }
        this.cargar();
        if (this.creadosDe) this.recargarCreados();
      },
      error: (err) => this.fallo(err)
    });
  }

  abrirClave(id: number): void {
    this.cambiaClave = this.cambiaClave === id ? 0 : id;
    this.accion = '';
    this.pideClave = 0;
    this.nuevaClave = '';
    this.claveMaestra = '';
    this.clave = '';
    this.error = '';
    this.aviso = '';
  }

  async cerrarSesiones(id: number, nombre: string): Promise<void> {
    if (!await this.dialogo.confirmar(`¿Cerrar las sesiones de ${nombre}?`)) return;
    this.ocupado = true;
    this.api.cerrarSesionesAdmin(id).subscribe({
      next: () => {
        this.ocupado = false;
        this.error = '';
        this.aviso = 'Sesiones cerradas.';
      },
      error: (err) => this.fallo(err)
    });
  }

  guardarClave(id: number): void {
    this.ocupado = true;
    this.api.cambiarClaveAdmin(id, this.nuevaClave, this.claveMaestra).subscribe({
      next: () => {
        this.nuevaClave = '';
        this.claveMaestra = '';
        this.cambiaClave = 0;
        this.ocupado = false;
        this.error = '';
        this.aviso = 'Clave actualizada.';
      },
      error: (err) => this.fallo(err)
    });
  }

  get localesDelDueno(): LocalAdminDto[] {
    return this.usuarios.find((u) => u.id === this.idDueno)?.locales ?? [];
  }

  async crearLocal(): Promise<void> {
    if (!this.nombreLocal.trim() || (!this.crearDueno && !this.idDueno)) {
      this.error = this.crearDueno ? 'Completá el nombre del local y los datos del dueño.' : 'Elegí un dueño y el nombre del local.';
      return;
    }
    const origen = this.crearDueno ? 0 : this.idLocalOrigen;
    let copiarStock = false;
    if (origen > 0) {
      const nombre = this.localesDelDueno.find((l) => l.idLocal === origen)?.nombre ?? 'el otro';
      copiarStock = await this.dialogo.confirmar(
        `¿Desea poner el stock igual que en el local ${nombre}? Si no, se pondrá en 0.`,
        'Sí, igual',
        'No, en 0'
      );
    }
    this.ocupado = true;
    this.api.altaLocalConDueno({
      nombre: this.nombreLocal.trim(),
      idDueno: this.crearDueno ? 0 : this.idDueno,
      nombreDueno: this.nombreDueno.trim(),
      email: this.emailDueno.trim(),
      nombreUsuario: this.usuarioDueno.trim(),
      claveDueno: this.claveDueno,
      idLocalOrigen: origen,
      copiarStock
    }).subscribe({
      next: (r) => {
        this.nombreLocal = '';
        this.nombreDueno = '';
        this.emailDueno = '';
        this.usuarioDueno = '';
        this.claveDueno = '';
        this.idLocalOrigen = 0;
        this.ocupado = false;
        this.error = '';
        this.aviso = r.cantidadProductos > 0
          ? `Local dado de alta. Se copiaron ${r.cantidadProductos} productos.`
          : 'Local dado de alta.';
        this.cargar();
      },
      error: (err) => this.fallo(err)
    });
  }

  abrirVence(local: LocalPlataformaDto): void {
    this.abrirAccion('vence', local.idLocal);
    this.vence = this.fechaLocal(local.vence);
  }

  guardarTelefono(): void {
    this.ocupado = true;
    this.api.guardarTelefonoVentas(this.telefono, this.emailContacto, this.claveTelefono).subscribe({
      next: (r) => {
        this.telefono = r.telefono;
        this.emailContacto = r.email;
        this.claveTelefono = '';
        this.ocupado = false;
        this.error = '';
        this.aviso = 'Contacto de ventas actualizado.';
      },
      error: (err) => this.fallo(err)
    });
  }

  verContacto(): void {
    this.vista = 'contacto';
    this.cargarMensajes();
  }

  verCortes(): void {
    this.vista = 'cortes';
    this.ocupado = true;
    this.api.cortesAdmin().subscribe({
      next: (items) => {
        this.cortes = items;
        this.ocupado = false;
      },
      error: (err) => this.fallo(err)
    });
  }

  crearCorte(): void {
    const inicio = this.aIso(this.corteInicio);
    const fin = this.aIso(this.corteFin);
    if (!inicio || !fin) {
      this.error = 'Completá inicio y fin del corte.';
      return;
    }
    this.ocupado = true;
    this.error = '';
    this.api.crearCorte({ inicio, fin, descripcion: this.corteDescripcion.trim(), clave: this.claveCorte }).subscribe({
      next: (r) => {
        this.claveCorte = '';
        this.aviso = `Corte cargado: ${r.porcentaje} % en ${r.locales} ${r.locales === 1 ? 'local' : 'locales'}.`;
        this.verCortes();
      },
      error: (err) => this.fallo(err)
    });
  }

  verArrepentimiento(): void {
    this.vista = 'arrepentimiento';
    this.ocupado = true;
    this.api.arrepentimientosAdmin().subscribe({
      next: (items) => {
        this.arrepentimientos = items;
        this.ocupado = false;
      },
      error: (err) => this.fallo(err)
    });
  }

  plazo(a: ArrepentimientoAdminDto): string {
    if (a.dentroDePlazo === true) {
      if (a.diasRestantes == null) return 'Dentro de plazo';
      if (a.diasRestantes === 0) return 'Dentro de plazo · vence hoy';
      return a.diasRestantes === 1 ? 'Dentro de plazo · queda 1 día' : `Dentro de plazo · quedan ${a.diasRestantes} días`;
    }
    return a.dentroDePlazo === false ? 'Fuera de plazo' : 'Sin plazo calculado';
  }

  async reintegrar(item: ArrepentimientoAdminDto): Promise<void> {
    const modo = await this.dialogo.elegir('¿Cómo reintegrás este pago?', 'Por Mercado Pago', 'A mano');
    if (!modo) return;
    const aMano = modo === 'otro';
    let nota = '';
    if (aMano) {
      const pedida = await this.dialogo.pedir('Nota del reintegro a mano');
      if (!pedida?.trim()) return;
      nota = pedida.trim();
    }
    const clave = await this.dialogo.pedir('Clave maestra', '', true);
    if (!clave) return;
    this.resolverArrepentimiento(item.codigo, { accion: 'reintegrar', nota, aMano, clave });
  }

  async rechazar(item: ArrepentimientoAdminDto): Promise<void> {
    const motivo = await this.dialogo.pedir('Motivo del rechazo');
    if (!motivo?.trim()) return;
    const clave = await this.dialogo.pedir('Clave maestra', '', true);
    if (!clave) return;
    this.resolverArrepentimiento(item.codigo, { accion: 'rechazar', motivo: motivo.trim(), clave });
  }

  private resolverArrepentimiento(codigo: string, body: ResolverArrepentimientoDto): void {
    this.ocupado = true;
    this.error = '';
    this.api.resolverArrepentimientoAdmin(codigo, body).subscribe({
      next: () => this.verArrepentimiento(),
      error: (err) => this.fallo(err)
    });
  }

  marcarLeido(mensaje: MensajeContactoDto): void {
    this.ocupado = true;
    this.api.marcarContactoLeido(mensaje.id).subscribe({
      next: (r) => {
        mensaje.leido = r.leido;
        mensaje.vence = r.vence;
        this.ocupado = false;
        this.error = '';
      },
      error: (err) => this.fallo(err)
    });
  }

  async alternarFormulario(): Promise<void> {
    const clave = await this.dialogo.pedir('Clave maestra para cambiar el formulario', '', true);
    if (!clave) return;
    this.ocupado = true;
    this.api.guardarFormularioContacto(!this.formularioActivo, clave).subscribe({
      next: (r) => {
        this.formularioActivo = r.activo;
        this.ocupado = false;
        this.error = '';
        this.aviso = r.activo ? 'Formulario de contacto activado.' : 'Formulario de contacto desactivado.';
      },
      error: (err) => this.fallo(err)
    });
  }

  pesos(n: number): string {
    return Math.trunc(n).toLocaleString('es-AR');
  }

  verCreados(usuario: UsuarioAdminDto): void {
    if (this.creadosDe === usuario.id) {
      this.creadosDe = 0;
      return;
    }
    this.ocupado = true;
    this.api.usuariosDelDueno(usuario.id).subscribe({
      next: (lista) => {
        this.creados = lista;
        this.creadosDe = usuario.id;
        this.ocupado = false;
      },
      error: (err) => this.fallo(err)
    });
  }

  hacerAdmin(usuario: UsuarioAdminDto): void {
    this.ocupado = true;
    this.api.hacerAdmin(usuario.id, this.clave).subscribe({
      next: () => {
        this.clave = '';
        this.pideClave = 0;
        this.ocupado = false;
        this.cargar();
      },
      error: (err) => this.fallo(err)
    });
  }

  async salir(): Promise<void> {
    if (!await this.dialogo.confirmar('¿Cerrar la sesión?')) return;
    this.sesion.salir();
    void this.router.navigateByUrl('/login');
  }

  private cargarMensajes(): void {
    this.api.mensajesContacto().subscribe({
      next: (r) => {
        this.mensajes = r.items;
        this.formularioActivo = r.activo;
        this.error = '';
      },
      error: () => (this.error = 'No se pudieron cargar los mensajes.')
    });
  }

  guardarPlan(plan: PlanPublico): void {
    this.ocupado = true;
    this.api.guardarPlan(plan.id, {
      nombre: plan.nombre,
      precioMes: Number(plan.precioMes),
      precioDespues: Number(plan.precioDespues),
      meses: Number(plan.meses),
      activo: plan.activo,
      clave: this.clavePlanes
    }).subscribe({
      next: () => {
        this.ocupado = false;
        this.clavePlanes = '';
        this.aviso = 'Precio guardado.';
        this.cargarPlanes();
        this.cargar();
      },
      error: (err) => this.fallo(err)
    });
  }

  crearPromo(): void {
    this.ocupado = true;
    this.api.crearPromo({
      nombre: this.promoNombre,
      precioMes: Number(this.promoPrecio),
      precioDespues: Number(this.promoDespues),
      meses: Number(this.promoMeses),
      clave: this.clavePlanes
    }).subscribe({
      next: () => {
        this.ocupado = false;
        this.clavePlanes = '';
        this.promoNombre = '';
        this.aviso = 'Promo publicada.';
        this.cargarPlanes();
      },
      error: (err) => this.fallo(err)
    });
  }

  private cargarPlanes(): void {
    this.api.planesAdmin().subscribe({
      next: (planes) => (this.planes = planes),
      error: () => (this.error = 'No se pudieron cargar los precios.')
    });
    this.api.precioDominioPropioAdmin().subscribe({
      next: (r) => (this.precioDominioPropio = r.precioDominioPropio),
      error: () => {}
    });
    this.api.textoGestion().subscribe({
      next: (r) => (this.textoGestion = r.texto),
      error: () => {}
    });
  }

  private cargar(): void {
    this.api.usuariosAdmin().subscribe({
      next: (lista) => {
        this.usuarios = lista;
        this.error = '';
      },
      error: () => (this.error = 'No se pudo cargar el panel.')
    });
    this.api.localesAdmin().subscribe({
      next: (r) => {
        this.locales = r.items;
        this.totalMes = r.totalMes;
        this.precioMensual = r.precioMensual;
        this.localesPagos = r.localesPagos;
        this.telefono = r.telefono;
        this.emailContacto = r.email;
      },
      error: () => (this.error = 'No se pudo cargar el listado de locales.')
    });
  }

  private aIso(valor: string): string {
    if (!valor) return '';
    const d = new Date(valor);
    return Number.isNaN(d.getTime()) ? '' : d.toISOString();
  }

  private fechaLocal(iso: string | null): string {
    if (!iso) return '';
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return '';
    const p = (n: number) => String(n).padStart(2, '0');
    return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:${p(d.getMinutes())}`;
  }

  private recargarCreados(): void {
    this.api.usuariosDelDueno(this.creadosDe).subscribe({
      next: (lista) => (this.creados = lista),
      error: (err) => this.fallo(err)
    });
  }

  private fallo(err: HttpErrorResponse): void {
    this.ocupado = false;
    this.erroresCampo = mapaErrores(err);
    this.error = errorRestante(err, 'No se pudo completar.', ['nombre', 'nombreDueno', 'email', 'nombreUsuario', 'claveDueno']);
  }
}
