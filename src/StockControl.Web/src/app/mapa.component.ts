import { AfterViewInit, Component, ElementRef, EventEmitter, Input, OnChanges, OnDestroy, Output, ViewChild, ViewEncapsulation, ChangeDetectionStrategy } from '@angular/core';
import type { Map as MapaLeaflet, Marker } from 'leaflet';

export interface Ubicacion {
  latitud: number;
  longitud: number;
}

export interface MarcadorMapa {
  latitud: number;
  longitud: number;
  titulo: string;
  alias: string;
}

const ATRIBUCION = '© <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a> contributors';

@Component({
  selector: 'sc-mapa',
  standalone: true,
  encapsulation: ViewEncapsulation.None,
  styleUrl: '../../node_modules/leaflet/dist/leaflet.css',
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `<div #contenedor class="mapa" [class.mapa-cerca]="amplio" role="region" [attr.aria-label]="etiqueta"></div>`
})
export class MapaComponent implements AfterViewInit, OnChanges, OnDestroy {
  @Input({ required: true }) latitud!: number;
  @Input({ required: true }) longitud!: number;
  @Input() editable = false;
  @Input() etiqueta = 'Ubicación del local';
  @Input() zoom = 16;
  @Input() amplio = false;
  @Input() mostrarCentro = true;
  @Input() centroComprador = false;
  @Input() encuadrar = false;
  @Input() marcadores: MarcadorMapa[] = [];
  @Output() readonly movido = new EventEmitter<Ubicacion>();
  @Output() readonly elegido = new EventEmitter<string>();
  @ViewChild('contenedor', { static: true }) private readonly contenedor!: ElementRef<HTMLDivElement>;

  private mapa?: MapaLeaflet;
  private marcador?: Marker;
  private tiendas: Marker[] = [];
  private L?: typeof import('leaflet');
  private zoomAplicado = 0;

  async ngAfterViewInit(): Promise<void> {
    const modulo = await import('leaflet') as typeof import('leaflet') & { default?: typeof import('leaflet') };
    this.L = typeof modulo.map === 'function' ? modulo : modulo.default!;
    const L = this.L;
    const punto: [number, number] = [this.latitud, this.longitud];
    this.mapa = L.map(this.contenedor.nativeElement, { scrollWheelZoom: false }).setView(punto, this.zoom);
    this.zoomAplicado = this.zoom;
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 19,
      attribution: ATRIBUCION,
      referrerPolicy: 'strict-origin-when-cross-origin'
    }).addTo(this.mapa);
    this.dibujar();
    requestAnimationFrame(() => this.mapa?.invalidateSize());
  }

  ngOnChanges(): void {
    if (!this.mapa) return;
    this.dibujar();
  }

  ngOnDestroy(): void {
    this.mapa?.remove();
  }

  private dibujar(): void {
    const L = this.L;
    const mapa = this.mapa;
    if (!L || !mapa) return;
    this.dibujarCentro(L, mapa);
    this.dibujarTiendas(L, mapa);
    if (!this.encuadrar) return;
    const puntos: [number, number][] = [];
    if (this.mostrarCentro) puntos.push([this.latitud, this.longitud]);
    for (const m of this.marcadores) puntos.push([m.latitud, m.longitud]);
    if (puntos.length === 1) mapa.setView(puntos[0], 14);
    else if (puntos.length > 1) mapa.fitBounds(puntos, { padding: [24, 24], maxZoom: 15 });
  }

  private dibujarCentro(L: typeof import('leaflet'), mapa: MapaLeaflet): void {
    if (!this.mostrarCentro) {
      this.marcador?.remove();
      this.marcador = undefined;
      return;
    }
    const punto: [number, number] = [this.latitud, this.longitud];
    if (!this.marcador) {
      const comprador = this.centroComprador;
      const icono = L.divIcon({
        className: comprador ? 'marcador-comprador' : 'marcador-tienda',
        html: '<span></span>',
        iconSize: comprador ? [16, 16] : [22, 22],
        iconAnchor: comprador ? [8, 8] : [11, 22]
      });
      this.marcador = L.marker(punto, { icon: icono, draggable: this.editable, title: this.etiqueta }).addTo(mapa);
      if (this.editable) {
        this.marcador.on('dragend', () => this.avisar());
        mapa.on('click', (e) => {
          this.marcador?.setLatLng(e.latlng);
          this.avisar();
        });
      }
    } else {
      const actual = this.marcador.getLatLng();
      if (actual.lat !== this.latitud || actual.lng !== this.longitud)
        this.marcador.setLatLng(punto);
    }
    if (this.encuadrar) return;
    if (this.zoomAplicado !== this.zoom) {
      mapa.setView(punto, this.zoom);
      this.zoomAplicado = this.zoom;
      return;
    }
    const puesto = this.marcador.getLatLng();
    if (puesto.lat !== this.latitud || puesto.lng !== this.longitud)
      mapa.setView(punto, mapa.getZoom());
  }

  private dibujarTiendas(L: typeof import('leaflet'), mapa: MapaLeaflet): void {
    for (const m of this.tiendas) m.remove();
    this.tiendas = [];
    const icono = L.divIcon({ className: 'marcador-tienda', html: '<span></span>', iconSize: [22, 22], iconAnchor: [11, 22] });
    for (const punto of this.marcadores) {
      const marca = L.marker([punto.latitud, punto.longitud], { icon: icono, title: punto.titulo }).addTo(mapa);
      const alias = punto.alias;
      marca.on('click', () => this.elegido.emit(alias));
      this.tiendas.push(marca);
    }
  }

  private avisar(): void {
    const p = this.marcador!.getLatLng();
    this.movido.emit({ latitud: redondear(p.lat), longitud: redondear(p.lng) });
  }
}

function redondear(valor: number): number {
  return Math.round(valor * 1e6) / 1e6;
}
