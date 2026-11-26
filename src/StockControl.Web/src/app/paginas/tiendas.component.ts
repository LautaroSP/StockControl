import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MapaComponent, MarcadorMapa } from '../mapa.component';
import { ApiService, LugarEncontradoDto, TiendaCercaDto } from '../servicios/api.service';
import { TemaComponent } from '../tema.component';
import { PiePublicoComponent } from '../pie-publico.component';

const LUGAR = 'sc_lugar_cerca';
const RADIOS = [2, 5, 10, 25];
const CENTRO = { latitud: -38.4, longitud: -63.6 };
const PROVINCIAS = [
  'Buenos Aires', 'Catamarca', 'Chaco', 'Chubut', 'Ciudad Autónoma de Buenos Aires', 'Córdoba', 'Corrientes',
  'Entre Ríos', 'Formosa', 'Jujuy', 'La Pampa', 'La Rioja', 'Mendoza', 'Misiones', 'Neuquén', 'Río Negro',
  'Salta', 'San Juan', 'San Luis', 'Santa Cruz', 'Santa Fe', 'Santiago del Estero', 'Tierra del Fuego', 'Tucumán'
];

interface LugarGuardado {
  latitud: number;
  longitud: number;
  nombre: string;
  radio: number;
}

@Component({
  selector: 'sc-tiendas',
  imports: [FormsModule, RouterLink, MapaComponent, TemaComponent, PiePublicoComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <sc-tema />
    <main class="cerca">
      <header class="topbar">
        <div>
          <h1>Tiendas cerca</h1>
          <p class="meta">{{ lugar ? lugar.nombre : 'Elegí dónde estás para ver tiendas abiertas.' }}</p>
        </div>
        @if (lugar) {
          <button class="btn" type="button" (click)="abrirLugar()">Cambiar lugar</button>
        }
      </header>

      <sc-mapa
        [latitud]="centro.latitud"
        [longitud]="centro.longitud"
        [zoom]="lugar ? 13 : 4"
        [amplio]="true"
        [mostrarCentro]="!!lugar"
        [centroComprador]="true"
        [encuadrar]="tiendas.length > 0"
        [marcadores]="marcadores"
        etiqueta="Mapa de tiendas cerca"
        (elegido)="abrir($event)" />

      <input class="wide barra-producto" type="search" placeholder="Buscar un producto" aria-label="Buscar un producto" [(ngModel)]="busquedaProducto" [ngModelOptions]="{ standalone: true }" />

      @if (lugar) {
        <div class="radios" role="group" aria-label="Radio">
          @for (km of radios; track km) {
            <button class="btn" type="button" [class.btn-primary]="lugar.radio === km" (click)="elegirRadio(km)">{{ km }} km</button>
          }
        </div>
      }

      @if (error) { <p class="error">{{ error }}</p> }
      @if (hayMas) { <p class="meta">Mostramos las 30 más cercanas.</p> }
      @if (lugar && !cargando && tiendas.length === 0 && !error) {
        <p class="meta">No hay tiendas abiertas en ese radio.</p>
      }

      <div class="grilla-cerca">
        @for (t of tiendas; track t.alias) {
          <a class="panel ficha-cerca" [routerLink]="['/tienda', t.alias]">
            <span class="ficha-logo">
              @if (t.logo) {
                <img [src]="urlLogo(t)" alt="" />
              } @else {
                <span>{{ inicial(t.nombre) }}</span>
              }
            </span>
            <h2>{{ t.nombre }}</h2>
            <p class="ficha-km">{{ distancia(t.distanciaKm) }}</p>
            @if (t.direccion) { <p>{{ t.direccion }}</p> }
            @if (t.horario) { <p class="meta">{{ t.horario }}</p> }
            <p>{{ t.envia ? 'Envía' : 'Solo retiro' }}</p>
          </a>
        }
      </div>
    </main>

    @if (pidiendoLugar) {
      <div class="velo">
        <div class="panel popup-lugar" role="dialog" aria-modal="true" aria-labelledby="titulo-lugar">
          <h2 id="titulo-lugar">¿Dónde estás?</h2>
          <p>Así te mostramos las tiendas cerca. El permiso se pide solo si usás tu ubicación.</p>
          <button class="btn btn-primary wide" type="button" [disabled]="ubicando" (click)="usarUbicacion()">
            {{ ubicando ? 'Buscando...' : 'Usar mi ubicación' }}
          </button>
          <p class="meta">o indicá la dirección</p>
          <form (ngSubmit)="buscarDireccion()">
            <label class="field">
              Provincia
              <select class="wide" name="provincia" [(ngModel)]="provincia">
                <option value="">Elegí una provincia</option>
                @for (p of provincias; track p) {
                  <option [value]="p">{{ p }}</option>
                }
              </select>
            </label>
            <label class="field">
              Partido o barrio
              <input class="wide" name="localidad" maxlength="60" [(ngModel)]="localidad" />
            </label>
            <div class="calle-numero">
              <label class="field">
                Dirección
                <input class="wide" name="calle" maxlength="80" [(ngModel)]="calle" />
              </label>
              <label class="field numero">
                Número
                <input class="wide" name="numero" maxlength="12" [(ngModel)]="numero" />
              </label>
            </div>
            <button class="btn wide" type="submit" [disabled]="buscando">{{ buscando ? 'Buscando...' : 'Buscar' }}</button>
          </form>
          @if (lugares.length > 0) {
            <ul class="lista-lugares">
              @for (l of lugares; track $index) {
                <li><button class="btn" type="button" (click)="elegirLugar(l.latitud, l.longitud, l.nombre)">{{ l.nombre }}</button></li>
              }
            </ul>
          }
          @if (errorLugar) { <p class="error">{{ errorLugar }}</p> }
          <p class="meta">
            @if (lugar) { <button class="btn" type="button" (click)="pidiendoLugar = false">Cerrar</button> }
            <a routerLink="/">Inicio</a>
          </p>
        </div>
      </div>
    }
    <sc-pie-publico />
  `,
  styles: `
    .cerca { width: min(1100px, 100%); margin: 0 auto; padding: 72px 16px 32px; }
    .barra-producto { margin: 12px 0; }
    .radios { display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 12px; }
    .grilla-cerca { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
    .ficha-cerca {
      display: flex; flex-direction: column; align-items: center; text-align: center;
      gap: 6px; padding: 18px 14px; color: inherit; text-decoration: none;
    }
    .ficha-cerca h2, .ficha-cerca p { margin: 0; }
    .ficha-cerca h2 { font-size: 1.05rem; }
    .ficha-km { font-weight: 650; }
    .ficha-logo {
      width: 88px; height: 88px; margin-bottom: 4px; border-radius: 12px; overflow: hidden;
      display: grid; place-items: center;
      background: color-mix(in srgb, var(--moss) 16%, var(--panel));
      color: var(--forest-mid); font-size: 28px; font-weight: 650;
    }
    .ficha-logo img { width: 100%; height: 100%; object-fit: contain; }
    .calle-numero { display: grid; grid-template-columns: 1fr 96px; gap: 8px; }
    .calle-numero .field { margin-top: 0; }
    .velo {
      position: fixed; inset: 0; z-index: 2000; display: grid; place-items: center;
      padding: 16px; background: color-mix(in srgb, var(--ink) 45%, transparent);
    }
    .popup-lugar {
      width: min(440px, 100%); max-height: min(90vh, 640px); overflow: auto;
      padding: 22px 24px;
    }
    .popup-lugar h2 { margin: 0 0 8px; }
    .popup-lugar > p { margin: 0 0 16px; }
    .popup-lugar > .btn { margin: 0 0 16px; }
    .popup-lugar .field { margin: 8px 0 12px; }
    .popup-lugar .error { margin: 12px 0 0; }
    .lista-lugares { list-style: none; padding: 0; margin: 12px 0 0; display: grid; gap: 8px; }
    @media (min-width: 900px) { .grilla-cerca { grid-template-columns: repeat(4, 1fr); } }
  `
})
export class TiendasComponent implements OnInit {
  readonly radios = RADIOS;
  readonly provincias = PROVINCIAS;
  lugar: LugarGuardado | null = null;
  centro = CENTRO;
  tiendas: TiendaCercaDto[] = [];
  marcadores: MarcadorMapa[] = [];
  hayMas = false;
  cargando = false;
  error = '';
  pidiendoLugar = false;
  provincia = '';
  localidad = '';
  calle = '';
  numero = '';
  lugares: LugarEncontradoDto[] = [];
  buscando = false;
  ubicando = false;
  errorLugar = '';
  busquedaProducto = '';

  constructor(private readonly api: ApiService, private readonly router: Router) {
    document.title = 'Tiendas cerca — StockControl';
  }

  ngOnInit(): void {
    this.lugar = leerLugar();
    if (!this.lugar) {
      this.pidiendoLugar = true;
      return;
    }
    this.centro = this.lugar;
    this.cargar();
  }

  abrirLugar(): void {
    this.errorLugar = '';
    this.pidiendoLugar = true;
  }

  usarUbicacion(): void {
    this.errorLugar = '';
    if (!navigator.geolocation) {
      this.errorLugar = 'Este navegador no da la ubicación. Escribí una dirección.';
      return;
    }
    this.ubicando = true;
    navigator.geolocation.getCurrentPosition(
      (p) => {
        this.ubicando = false;
        this.elegirLugar(p.coords.latitude, p.coords.longitude, 'Tu ubicación');
      },
      () => {
        this.ubicando = false;
        this.errorLugar = 'No se pudo usar la ubicación. Escribí una dirección.';
      },
      { enableHighAccuracy: false, timeout: 10000, maximumAge: 60000 }
    );
  }

  buscarDireccion(): void {
    const provincia = this.provincia.trim();
    const localidad = this.localidad.trim();
    const calle = this.calle.trim();
    const numero = this.numero.trim();
    if (!provincia || !localidad || !calle || !numero) {
      this.errorLugar = 'Completá provincia, partido o barrio, calle y número.';
      return;
    }
    this.errorLugar = '';
    this.buscando = true;
    this.api.buscarLugarTiendas(provincia, localidad, calle, numero).subscribe({
      next: (lugares) => {
        this.buscando = false;
        this.lugares = lugares;
        if (lugares.length === 0) this.errorLugar = 'No encontramos esa dirección.';
      },
      error: (e) => {
        this.buscando = false;
        this.errorLugar = typeof e.error === 'string' ? e.error : 'No se pudo buscar la dirección.';
      }
    });
  }

  elegirLugar(latitud: number, longitud: number, nombre: string): void {
    const lugar: LugarGuardado = {
      latitud,
      longitud,
      nombre,
      radio: this.lugar?.radio ?? 5
    };
    this.lugar = lugar;
    this.centro = lugar;
    this.pidiendoLugar = false;
    this.lugares = [];
    this.errorLugar = '';
    guardarLugar(lugar);
    this.cargar();
  }

  elegirRadio(km: number): void {
    if (!this.lugar) return;
    this.lugar = { ...this.lugar, radio: km };
    guardarLugar(this.lugar);
    this.cargar();
  }

  abrir(alias: string): void {
    void this.router.navigate(['/tienda', alias]);
  }

  distancia(km: number): string {
    return `${km.toLocaleString('es-AR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })} km`;
  }

  urlLogo(tienda: TiendaCercaDto): string {
    return this.api.urlLogoTienda(tienda.alias, tienda.logo ?? '');
  }

  inicial(nombre: string): string {
    return (nombre.trim()[0] ?? '?').toLocaleUpperCase('es-AR');
  }

  private cargar(): void {
    if (!this.lugar) return;
    this.cargando = true;
    this.error = '';
    this.api.tiendasCerca(this.lugar.latitud, this.lugar.longitud, this.lugar.radio).subscribe({
      next: (r) => {
        this.cargando = false;
        this.tiendas = r.items;
        this.hayMas = r.hayMas;
        this.marcadores = r.items.map((t) => ({ latitud: t.latitud, longitud: t.longitud, titulo: t.nombre, alias: t.alias }));
      },
      error: (e) => {
        this.cargando = false;
        this.tiendas = [];
        this.marcadores = [];
        this.error = typeof e.error === 'string' ? e.error : 'No se pudieron cargar las tiendas.';
      }
    });
  }
}

function leerLugar(): LugarGuardado | null {
  try {
    const json = localStorage.getItem(LUGAR);
    if (!json) return null;
    const lugar = JSON.parse(json) as LugarGuardado;
    if (!Number.isFinite(lugar.latitud) || !Number.isFinite(lugar.longitud)) return null;
    if (!RADIOS.includes(lugar.radio)) lugar.radio = 5;
    return lugar;
  } catch {
    return null;
  }
}

function guardarLugar(lugar: LugarGuardado): void {
  localStorage.setItem(LUGAR, JSON.stringify(lugar));
}
