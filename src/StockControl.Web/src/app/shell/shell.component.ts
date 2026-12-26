import { DatePipe } from '@angular/common';
import { Component, DestroyRef, OnDestroy, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { AvisoConexionComponent } from '../aviso-conexion.component';
import { AvisoPrecioComponent } from '../aviso-precio.component';
import { ApiService } from '../servicios/api.service';
import { AvisosService } from '../servicios/avisos.service';
import { ColaVentasService } from '../servicios/cola-ventas.service';
import { DialogoService } from '../servicios/dialogo.service';
import { PushService } from '../servicios/push.service';
import { SesionService } from '../servicios/sesion.service';
import { CampanitaComponent } from '../campanita.component';
import { IconoComponent } from '../icono.component';
import { TemaComponent } from '../tema.component';

type Grupo = 'reportes' | 'tienda' | 'administracion' | 'configuracion' | 'ayuda';

const CLAVE_GRUPOS = 'sc-barra-grupos';

const RUTAS_GRUPO: Record<Grupo, string[]> = {
  reportes: ['/informes', '/cajas', '/estadisticas'],
  tienda: ['/mi-tienda'],
  administracion: ['/proveedores', '/usuarios'],
  configuracion: ['/configuracion', '/medios-pago', '/activar', '/abono'],
  ayuda: ['/manual', '/contacto', '/preguntas']
};

function leerGrupos(): Record<Grupo, boolean> {
  const cerrados = { reportes: false, tienda: false, administracion: false, configuracion: false, ayuda: false };
  try {
    return { ...cerrados, ...JSON.parse(localStorage.getItem(CLAVE_GRUPOS) ?? '{}') };
  } catch {
    return cerrados;
  }
}

@Component({
    selector: 'sc-shell',
    imports: [RouterOutlet, RouterLink, RouterLinkActive, DatePipe, IconoComponent, TemaComponent, CampanitaComponent, AvisoConexionComponent, AvisoPrecioComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <div class="app">
      <aside class="sidebar" [class.abierto]="menuAbierto">
        <sc-tema [fijo]="false" />
        <div class="brand">
          <strong>TiendaCaja</strong>
          <span>{{ sesion.nombreLocal() }}</span>
          @if (sesion.hayCaja()) {
            <span>Caja {{ sesion.nroCaja() }}</span>
          }
        </div>
        @if (avisos.puedeVerPedidos()) {
          <sc-campanita />
        }
        <button class="menu-btn" type="button" (click)="menuAbierto = !menuAbierto" [attr.aria-expanded]="menuAbierto" aria-label="Menú">
          <span></span><span></span><span></span>
        </button>
        <nav class="nav" (click)="cerrarMenu()">
          <a routerLink="/caja" routerLinkActive="active"><sc-icono nombre="caja" /> Caja</a>
          <a routerLink="/productos" routerLinkActive="active"><sc-icono nombre="productos" /> Productos</a>
          @if (puedeFiar) {
            <a routerLink="/cuentas" routerLinkActive="active"><sc-icono nombre="tickets" /> Cuentas</a>
          }
          @if (sesion.esDueno()) {
            <a routerLink="/grupos" routerLinkActive="active"><sc-icono nombre="grupos" /> Grupos</a>
            <a routerLink="/categorias" routerLinkActive="active"><sc-icono nombre="categorias" /> Categorías</a>
            <a routerLink="/ofertas" routerLinkActive="active"><sc-icono nombre="precios" /> Ofertas</a>
            <a routerLink="/combos" routerLinkActive="active"><sc-icono nombre="precios" /> Combos</a>
          }

          <button class="nav-grupo" type="button" [attr.aria-expanded]="abierto('reportes')" (click)="alternar('reportes', $event)">
            Reportes <span class="flecha">▸</span>
          </button>
          @if (abierto('reportes')) {
            <div class="nav-sub">
              <a routerLink="/informes" routerLinkActive="active"><sc-icono nombre="informes" /> Informes</a>
              <a routerLink="/cajas" routerLinkActive="active"><sc-icono nombre="cajas" /> Cajas</a>
              @if (sesion.esDueno()) {
                <a routerLink="/estadisticas" routerLinkActive="active"><sc-icono nombre="estadisticas" /> Estadísticas</a>
              }
            </div>
          }

          @if (sesion.puedeConfigurarLocal() || avisos.puedeVerPedidos()) {
            <button class="nav-grupo" type="button" [attr.aria-expanded]="abierto('tienda')" (click)="alternar('tienda', $event)">
              Tienda <span class="flecha">▸</span>
            </button>
            @if (abierto('tienda')) {
              <div class="nav-sub">
                @if (sesion.puedeConfigurarLocal()) {
                  <a routerLink="/mi-tienda" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }"><sc-icono nombre="tienda" /> Tienda online</a>
                }
                @if (avisos.puedeVerPedidos()) {
                  <a routerLink="/mi-tienda/pedidos" routerLinkActive="active"><sc-icono nombre="pedidos" /> Pedidos
                    @if (avisos.noLeidos()) { <span class="badge badge-aviso">{{ avisos.noLeidos() }}</span> }
                  </a>
                  <a routerLink="/mi-tienda/notificaciones" routerLinkActive="active"><sc-icono nombre="campana" /> Notificaciones</a>
                }
                @if (sesion.puedeConfigurarLocal()) {
                  <a routerLink="/mi-tienda/configuracion" routerLinkActive="active"><sc-icono nombre="configuracion" /> Configuración</a>
                  <a routerLink="/mi-tienda/imagenes" routerLinkActive="active"><sc-icono nombre="imagenes" /> Imágenes de productos</a>
                  <a routerLink="/mi-tienda/claves" routerLinkActive="active"><sc-icono nombre="check" /> Claves de productos</a>
                  <a routerLink="/mi-tienda/qr" routerLinkActive="active"><sc-icono nombre="qr" /> QR de la tienda</a>
                }
              </div>
            }
          }

          @if (sesion.puedeGestionarProveedores() || sesion.puedeGestionarUsuarios()) {
            <button class="nav-grupo" type="button" [attr.aria-expanded]="abierto('administracion')" (click)="alternar('administracion', $event)">
              Administración <span class="flecha">▸</span>
            </button>
            @if (abierto('administracion')) {
              <div class="nav-sub">
                @if (sesion.puedeGestionarProveedores()) {
                  <a routerLink="/proveedores" routerLinkActive="active"><sc-icono nombre="proveedores" /> Proveedores</a>
                }
                @if (sesion.puedeGestionarUsuarios() && !sesion.esDemo()) {
                  <a routerLink="/usuarios" routerLinkActive="active"><sc-icono nombre="usuarios" /> Usuarios</a>
                }
              </div>
            }
          }

          @if (sesion.esDueno() || sesion.puedeConfigurarLocal()) {
            <button class="nav-grupo" type="button" [attr.aria-expanded]="abierto('configuracion')" (click)="alternar('configuracion', $event)">
              Configuración <span class="flecha">▸</span>
            </button>
            @if (abierto('configuracion')) {
              <div class="nav-sub">
                @if (sesion.puedeConfigurarLocal()) {
                  <a routerLink="/configuracion" routerLinkActive="active"><sc-icono nombre="configuracion" /> Local</a>
                }
                @if (sesion.esDueno()) {
                  <a routerLink="/medios-pago" routerLinkActive="active"><sc-icono nombre="medios" /> Medios de pago</a>
                }
                @if (sesion.puedeConfigurarLocal() && !sesion.esDemo()) {
                  <a routerLink="/activar" routerLinkActive="active"><sc-icono nombre="abono" /> Abono</a>
                }
              </div>
            }
          }

          <button class="nav-grupo" type="button" [attr.aria-expanded]="abierto('ayuda')" (click)="alternar('ayuda', $event)">
            Ayuda <span class="flecha">▸</span>
          </button>
          @if (abierto('ayuda')) {
            <div class="nav-sub">
              <a href="/manual" target="_blank" rel="noopener noreferrer"><sc-icono nombre="manual" /> Manual de usuario</a>
              <a href="/contacto" target="_blank" rel="noopener noreferrer"><sc-icono nombre="correo" /> Contacto</a>
              <a href="/preguntas" target="_blank" rel="noopener noreferrer"><sc-icono nombre="informes" /> Preguntas frecuentes</a>
            </div>
          }
        </nav>
        <div class="sidebar-foot">
          <div class="foot-links" (click)="cerrarMenu()">
            <a routerLink="/elegir-caja"><sc-icono nombre="cambiar" /> Cambiar caja</a>
            @if (!sesion.esDemo()) {
              <a routerLink="/locales"><sc-icono nombre="locales" /> Cambiar local</a>
            }
          </div>
          <div>{{ sesion.nombre() }} · {{ sesion.rol() }}</div>
          <button class="btn btn-ghost" type="button" (click)="salir()">Salir</button>
        </div>
      </aside>
      <main class="main">
        <sc-aviso-conexion />
        @if (sesion.esDemo()) {
          <div class="aviso-demo">
            Estás en la demo. Los datos se borran al salir.
            <button class="btn btn-primary" type="button" (click)="crearCuenta()">Crear mi cuenta</button>
            <button class="btn" type="button" (click)="empezarDeNuevo()">Empezar de nuevo</button>
          </div>
        }
        @if (sesion.abono(); as abono) {
          @if (abono.enGracia) {
            <div class="aviso-abono aviso-abono-vencido">
              No pudimos cobrar el débito. La caja se bloquea el {{ abono.limite | date: 'dd/MM' }} a las {{ abono.limite | date: 'HH:mm' }}.
              @if (sesion.puedeConfigurarLocal()) {
                <a class="btn btn-primary" routerLink="/activar">Abono</a>
              }
            </div>
          } @else {
            @switch (abono.estado) {
              @case ('trial') {
                <div class="aviso-abono aviso-abono-prueba">
                  Prueba: te {{ abono.diasRestantes === 1 ? 'queda' : 'quedan' }} {{ abono.diasRestantes }} {{ abono.diasRestantes === 1 ? 'día' : 'días' }}.
                  @if (sesion.puedeConfigurarLocal()) {
                    <a routerLink="/activar">Actualizá tu suscripción para seguir usando TiendaCaja.</a>
                  }
                </div>
              }
              @case ('por_vencer') {
                @if (abono.debito !== 'activa') {
                  <div class="aviso-abono">
                    Tu abono vence el {{ abono.vence | date: 'dd/MM' }} a las {{ abono.vence | date: 'HH:mm' }}
                    ({{ abono.diasRestantes }} {{ abono.diasRestantes === 1 ? 'día' : 'días' }}).
                    @if (sesion.puedeConfigurarLocal()) {
                      <a class="btn btn-primary" routerLink="/activar">Pagar</a>
                    }
                  </div>
                }
              }
              @case ('vencido') {
                <div class="aviso-abono aviso-abono-vencido">
                  Local vencido: no se puede cobrar.
                  @if (sesion.puedeConfigurarLocal()) {
                    <a class="btn btn-primary" routerLink="/activar">Pagar</a>
                  } @else {
                    <a routerLink="/contacto">Contactá a ventas</a>
                  }
                </div>
              }
            }
          }
        }
        <router-outlet />
      </main>
      @if (sesion.puedeConfigurarLocal()) {
        <sc-aviso-precio />
      }
    </div>
  `
})
export class ShellComponent implements OnInit, OnDestroy {
  menuAbierto = false;
  puedeFiar = false;
  private grupos: Record<Grupo, boolean> = leerGrupos();

  constructor(
    readonly sesion: SesionService,
    readonly avisos: AvisosService,
    private readonly cola: ColaVentasService,
    private readonly api: ApiService,
    private readonly push: PushService,
    private readonly router: Router,
    private readonly dialogo: DialogoService,
    private readonly destruir: DestroyRef
  ) {}

  ngOnInit(): void {
    this.api.abonoActual().subscribe({ next: (a) => this.sesion.abono.set(a) });
    this.api.permisosCuentas().subscribe({ next: (p) => (this.puedeFiar = p.puedeFiar) });
    this.avisos.iniciar();
    this.cola.iniciar();
    this.push.escucharClics();
    this.abrirGrupoDe(this.router.url);
    this.router.events
      .pipe(filter((e) => e instanceof NavigationEnd), takeUntilDestroyed(this.destruir))
      .subscribe((e) => this.abrirGrupoDe((e as NavigationEnd).urlAfterRedirects));
  }

  ngOnDestroy(): void {
    this.avisos.detener();
    this.cola.detener();
  }

  abierto(grupo: Grupo): boolean {
    return this.grupos[grupo];
  }

  cerrarMenu(): void {
    this.menuAbierto = false;
  }

  alternar(grupo: Grupo, e: Event): void {
    e.stopPropagation();
    this.grupos = { ...this.grupos, [grupo]: !this.grupos[grupo] };
    localStorage.setItem(CLAVE_GRUPOS, JSON.stringify(this.grupos));
  }

  private abrirGrupoDe(url: string): void {
    const grupo = (Object.keys(RUTAS_GRUPO) as Grupo[]).find((g) => RUTAS_GRUPO[g].some((r) => url.startsWith(r)));
    if (grupo && !this.grupos[grupo]) this.grupos = { ...this.grupos, [grupo]: true };
  }

  async salir(): Promise<void> {
    if (!await this.dialogo.confirmar('¿Cerrar la sesión?')) return;
    if (this.sesion.esDemo()) {
      this.api.salirDemo().subscribe({ error: () => undefined });
      this.sesion.salirDemo();
      void this.router.navigateByUrl('/login');
      return;
    }
    this.sesion.salir();
    void this.router.navigateByUrl('/login');
  }

  crearCuenta(): void {
    this.api.salirDemo().subscribe({ error: () => undefined });
    this.sesion.salirDemo();
    void this.router.navigateByUrl('/registro');
  }

  empezarDeNuevo(): void {
    this.api.salirDemo().subscribe({
      next: () => this.entrarDeNuevo(),
      error: () => this.entrarDeNuevo()
    });
  }

  private entrarDeNuevo(): void {
    this.sesion.salirDemo();
    this.api.entrarDemo().subscribe({
      next: (r) => {
        this.sesion.guardarLogin(r.token, r.rol, r.nombre, r.terminosVigentes);
        this.sesion.guardarLocal(r.token, r.idLocal, r.nombreLocal, r.configuracionGuardada);
        this.sesion.guardarCaja(r.token, r.nroCaja);
        void this.router.navigateByUrl('/caja');
      },
      error: () => void this.router.navigateByUrl('/login')
    });
  }
}
