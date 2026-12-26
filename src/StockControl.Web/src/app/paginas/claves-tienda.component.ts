import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, ProductoDto } from '../servicios/api.service';
import { IconoComponent } from '../icono.component';
import { mensajeError } from '../errores-api';

const MAXIMO_CLAVES = 3;
const LARGO_CLAVE = 60;

@Component({
    selector: 'sc-claves-tienda',
    imports: [FormsModule, IconoComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <div class="topbar">
      <h1>Claves de productos</h1>
    </div>
    <section class="panel config-form">
      <p class="hint">Hasta {{ maximo }} frases cortas por producto publicado. Salen con un tilde en la ficha de la tienda, entre el precio y Agregar. Ej.: «Tapa hermética: no gotea».</p>
      <input class="wide" type="search" maxlength="80" placeholder="Buscar producto publicado" aria-label="Buscar producto publicado"
             [(ngModel)]="busqueda" (ngModelChange)="buscarEnUnRato()" />

      @if (productos.length === 0 && !cargandoLista) {
        <p class="meta">No hay productos publicados{{ busqueda ? ' con esa búsqueda' : '. Se publican desde Productos' }}.</p>
      }
      <ul class="imagenes-lista">
        @for (p of productos; track p.id) {
          <li>
            <div class="row">
              <span class="grow"><strong>{{ p.nombre }}</strong><span class="meta imagenes-codigo">{{ p.codigo }}</span></span>
              <button class="btn" type="button" (click)="abrir(p.id)">{{ abierto === p.id ? 'Cerrar' : 'Claves' }}</button>
            </div>
            @if (abierto === p.id) {
              <div class="imagenes-apartado">
                @for (n of posiciones; track n) {
                  <label class="field">Clave {{ n + 1 }}
                    <input class="wide" type="text" [maxlength]="largo" [(ngModel)]="claves[n]" [name]="'clave-' + n" />
                  </label>
                  <p class="hint">{{ (claves[n] || '').length }} / {{ largo }}</p>
                }
                @if (vistaPrevia().length > 0) {
                  <ul class="tienda-claves claves-previa" aria-label="Vista previa">
                    @for (c of vistaPrevia(); track $index) {
                      <li><sc-icono nombre="check" /> {{ c }}</li>
                    }
                  </ul>
                } @else {
                  <p class="meta">Sin claves: la ficha no muestra nada.</p>
                }
                <div class="row">
                  <button class="btn btn-primary" type="button" [disabled]="trabajando" (click)="guardar(p.id)">{{ trabajando ? 'Guardando…' : 'Guardar' }}</button>
                </div>
                @if (error) { <p class="error">{{ error }}</p> }
                @if (mensaje) { <p class="meta">{{ mensaje }}</p> }
              </div>
            }
          </li>
        }
      </ul>
    </section>
  `,
    styles: `
    .claves-previa { margin: 8px 0 12px; padding: 10px 12px; border: 1px solid var(--line); border-radius: 8px; }
  `
})
export class ClavesTiendaComponent implements OnInit {
  readonly maximo = MAXIMO_CLAVES;
  readonly largo = LARGO_CLAVE;
  readonly posiciones = Array.from({ length: MAXIMO_CLAVES }, (_, i) => i);
  productos: ProductoDto[] = [];
  busqueda = '';
  cargandoLista = false;
  abierto: number | null = null;
  claves: string[] = ['', '', ''];
  trabajando = false;
  error = '';
  mensaje = '';
  private espera?: ReturnType<typeof setTimeout>;

  constructor(private readonly api: ApiService) {}

  ngOnInit(): void {
    this.cargarLista();
  }

  buscarEnUnRato(): void {
    clearTimeout(this.espera);
    this.espera = setTimeout(() => this.cargarLista(), 350);
  }

  abrir(id: number): void {
    this.error = '';
    this.mensaje = '';
    this.claves = ['', '', ''];
    if (this.abierto === id) {
      this.abierto = null;
      return;
    }
    this.abierto = id;
    this.api.clavesProducto(id).subscribe({
      next: (r) => {
        if (this.abierto === id) this.claves = this.completar(r.claves);
      },
      error: (e) => this.fallar(e, 'No se pudieron cargar las claves.')
    });
  }

  vistaPrevia(): string[] {
    return this.claves.map((c) => (c || '').trim()).filter((c) => c.length > 0);
  }

  guardar(id: number): void {
    this.trabajando = true;
    this.error = '';
    this.mensaje = '';
    this.api.guardarClavesProducto(id, this.vistaPrevia()).subscribe({
      next: (r) => {
        this.trabajando = false;
        this.claves = this.completar(r.claves);
        this.mensaje = 'Claves guardadas.';
      },
      error: (e) => this.fallar(e, 'No se pudieron guardar las claves.')
    });
  }

  private completar(claves: string[]): string[] {
    return this.posiciones.map((i) => claves[i] ?? '');
  }

  private fallar(error: { error?: unknown }, defecto: string): void {
    this.trabajando = false;
    this.mensaje = '';
    this.error = mensajeError(error, defecto);
  }

  private cargarLista(): void {
    this.cargandoLista = true;
    this.api.productos(this.busqueda.trim(), { publicado: true }).subscribe({
      next: (r) => {
        this.productos = r.items;
        this.cargandoLista = false;
      },
      error: () => (this.cargandoLista = false)
    });
  }
}
