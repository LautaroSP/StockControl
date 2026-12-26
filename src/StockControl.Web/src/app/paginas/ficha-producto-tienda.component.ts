import { Component, OnDestroy, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Meta } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService, CotizacionTiendaDto, PackTiendaDto, ProductoTiendaDto, TiendaPublicaDto } from '../servicios/api.service';
import { CarritoTiendaService, MAXIMO_POR_PRODUCTO } from '../servicios/carrito-tienda.service';
import { TemaComponent } from '../tema.component';
import { TemaService } from '../servicios/tema.service';
import { colorSiClaro, tintaDe, tintaDeFicha } from '../servicios/paleta';
import { NoEncontradaComponent } from './no-encontrada.component';
import { PieTiendaComponent } from '../pie-tienda.component';
import { IconoComponent } from '../icono.component';
import { ContactoTiendaComponent } from '../contacto-tienda.component';
import { PanelCarritoTiendaComponent } from '../panel-carrito-tienda.component';
import { BarraAvisoTiendaComponent } from '../barra-aviso-tienda.component';
import { MedicionTiendaService } from '../servicios/medicion-tienda.service';
import { descripcionProducto, ponerDescripcion } from '../servicios/meta-tienda';
import { Subscription } from 'rxjs';

const RECOMENDADOS_EN_FICHA = 4;

@Component({
    selector: 'sc-ficha-producto-tienda',
    imports: [RouterLink, TemaComponent, NoEncontradaComponent, PieTiendaComponent, IconoComponent, ContactoTiendaComponent, PanelCarritoTiendaComponent, BarraAvisoTiendaComponent],
    template: `
    @if (noEncontrado) {
      <sc-no-encontrada />
    }
    @if (error) { <p class="error">{{ error }}</p> }
    @if (tienda; as t) {
      <div class="tienda" [class.tienda-con-carrito]="t.vista === 'catalogo' && carritoAbierto" [class.tienda-marca]="!!propio(t.colorMarca)" [class.tienda-fondo]="!!propio(t.colorFondo)" [class.tienda-ficha]="!!propio(t.colorFicha)" [style.--acento]="propio(t.colorMarca)" [style.--fondo]="propio(t.colorFondo)" [style.--tinta]="propio(t.colorFondo) ? tinta(t) : null" [style.--ficha]="propio(t.colorFicha)" [style.--tinta-ficha]="propio(t.colorFicha) ? tintaFicha(t) : null">
        <sc-barra-aviso-tienda [barra]="t.barra" />
        <header class="tienda-cabecera">
          <h1><a class="tienda-nombre" [routerLink]="['/tienda', alias]">{{ t.nombre }}</a></h1>
          <div class="row">
            @if (t.vista === 'catalogo') {
              <button class="btn btn-primary" type="button" [attr.aria-expanded]="carritoAbierto" (click)="carritoAbierto = !carritoAbierto">
                <sc-icono nombre="carrito" /> {{ precio(totalCarrito) }}
              </button>
            }
            @if (!tienda.soloPaleta) { <sc-tema [fijo]="false" /> }
          </div>
        </header>

        @if (producto; as p) {
          <a class="btn" [routerLink]="['/tienda', alias]">Volver a la tienda</a>
          <article class="panel pad tienda-ficha-producto">
            <div>
              @if (fotoActual(); as foto) {
                <img class="tienda-foto" [src]="urlFoto(foto.id)" [alt]="p.nombre" />
                @if (p.imagenes.length > 1) {
                  <span class="tienda-miniaturas">
                    @for (i of p.imagenes; track i.id; let n = $index) {
                      <button type="button" [class.activa]="n === elegida" [attr.aria-label]="'Ver imagen ' + (n + 1)" (click)="elegida = n">{{ n + 1 }}</button>
                    }
                  </span>
                }
                @if (foto.origen === 'openfoodfacts') {
                  <span class="tienda-atribucion">Foto: <a [href]="foto.enlace" target="_blank" rel="noopener">{{ foto.fuente }}</a> · {{ foto.licencia }}</span>
                }
              } @else {
                <span class="tienda-foto tienda-foto-vacia">Sin imagen</span>
              }
            </div>
            <div class="tienda-ficha-datos">
              <h2>{{ p.nombre }}</h2>
              <p class="tienda-precio">
                @if (p.precioLista > p.precio) { <s class="precio-tachado">{{ precio(p.precioLista) }}</s> }
                {{ precio(p.precio) }}
              </p>
              @if (p.oferta) {
                <p class="row">
                  <span class="badge badge-oferta"><sc-icono nombre="promocion" /> Promociones!</span>
                  <span class="badge badge-oferta">{{ p.oferta }}</span>
                </p>
              }
              <p><span [class]="p.hayStock ? 'badge' : 'badge badge-vencido'">{{ p.hayStock ? 'Hay stock' : 'Sin stock' }}</span></p>
              @if (p.claves?.length) {
                <ul class="tienda-claves">
                  @for (c of p.claves; track $index) {
                    <li><sc-icono nombre="check" /> {{ c }}</li>
                  }
                </ul>
              }
              @if (p.descripcion) { <p class="tienda-ficha-descripcion">{{ p.descripcion }}</p> }
              @if (p.esIndumentaria) {
                <p class="meta">{{ p.etiquetaTalle || 'Talle' }}:</p>
                <div class="row">
                  @for (t of p.talles ?? []; track t.id) {
                    <button class="btn" type="button" [class.btn-primary]="talleElegidoId === t.id" [disabled]="!t.hayStock" (click)="elegirTalle(t.id)">{{ t.talle }}</button>
                  }
                </div>
              }
              @if (p.packs && p.packs.length > 0) {
                <div class="tienda-packs" role="group" aria-label="Elegí cuánto llevar">
                  @for (pack of p.packs; track pack.cantidad) {
                    <button
                      type="button"
                      class="tienda-pack"
                      [class.activo]="enCarrito === pack.cantidad"
                      [attr.aria-pressed]="enCarrito === pack.cantidad"
                      [disabled]="!packHabilitado(pack)"
                      (click)="poner(pack.cantidad)"
                    >
                      <span class="tienda-pack-texto">
                        <strong>{{ pack.etiqueta }}</strong>
                        @if (pack.ahorro > 0) {
                          <span class="tienda-pack-ahorro">Ahorrás {{ precio(pack.ahorro) }}</span>
                        }
                      </span>
                      <span class="tienda-pack-importe">{{ precio(pack.importe) }}</span>
                    </button>
                  }
                </div>
              }
              @if (enCarrito > 0) {
                <span class="row tienda-cantidad">
                  <button class="btn" type="button" aria-label="Restar" (click)="poner(enCarrito - 1)">−</button>
                  <span aria-live="polite">{{ enCarrito }}</span>
                  <button class="btn" type="button" aria-label="Sumar" [disabled]="enCarrito >= maximo" (click)="poner(enCarrito + 1)">+</button>
                </span>
              } @else {
                <button class="btn btn-primary" type="button" [disabled]="!p.hayStock || (p.esIndumentaria && talleElegidoId === null)" (click)="poner(1)">Agregar</button>
              }
              <sc-contacto-tienda
                class="tienda-ficha-consulta"
                titulo="¿Tenés dudas sobre este producto?"
                textoWhatsApp="Contactá a la tienda"
                [whatsApp]="t.whatsApp"
                [correo]="t.correo"
                [instagram]="t.instagram"
                [producto]="p.nombre"
              />
            </div>
          </article>
          @if (recomendados().length > 0) {
            <section class="tienda-recomendados" aria-label="También te puede interesar">
              <h2>También te puede interesar</h2>
              <ul class="tienda-productos">
                @for (r of recomendados(); track r.id) {
                  <li class="panel">
                    <a class="tienda-foto-link" [routerLink]="['/tienda', alias, 'producto', r.id]" [attr.aria-label]="'Ver ' + r.nombre">
                      @if (r.imagenes[0]; as foto) {
                        <img class="tienda-foto" [src]="urlFoto(foto.id)" [alt]="r.nombre" width="250" height="300" loading="lazy" />
                      } @else {
                        <span class="tienda-foto tienda-foto-vacia">Sin imagen</span>
                      }
                    </a>
                    <a class="tienda-nombre" [routerLink]="['/tienda', alias, 'producto', r.id]">{{ r.nombre }}</a>
                    <span class="tienda-precio">
                      @if (r.precioLista > r.precio) { <s class="precio-tachado">{{ precio(r.precioLista) }}</s> }
                      {{ precio(r.precio) }}
                    </span>
                    @if (r.oferta) { <span class="badge badge-oferta">{{ r.oferta }}</span> }
                    @if (r.esIndumentaria) {
                      <a class="btn btn-primary" [routerLink]="['/tienda', alias, 'producto', r.id]">Elegir talle</a>
                    } @else if (enCarritoDe(r.id)) {
                      <span class="badge">En el carrito</span>
                    } @else {
                      <button class="btn btn-primary" type="button" [disabled]="!r.hayStock" (click)="cambiarLinea(r.id, 1)">Agregar</button>
                    }
                  </li>
                }
              </ul>
            </section>
          }
        }

        <sc-pie-tienda [alias]="alias" [nombre]="t.nombre" [direccion]="t.direccion" [horario]="t.horario" [cuit]="t.cuit" [tienePoliticas]="!!t.politicasDevolucion" />

        @if (t.vista === 'catalogo') {
          <sc-panel-carrito-tienda
            [alias]="alias"
            [cotizacion]="cotizacion"
            [unidades]="unidades"
            [total]="totalCarrito"
            [pedidoMinimo]="t.pedidoMinimo"
            [minutosPreparacion]="t.minutosPreparacion"
            [abierto]="carritoAbierto"
            (abiertoChange)="carritoAbierto = $event"
            (cambiar)="cambiarLinea($event.idProducto, $event.cantidad, $event.idTalleProducto)"
          />
        }
      </div>
    }
  `,
    changeDetection: ChangeDetectionStrategy.Eager,
    styles: `
    .tienda-ficha-consulta {
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
      margin-top: 1.25rem;
      padding-top: 1rem;
      border-top: 1px solid color-mix(in srgb, var(--tinta-ficha, var(--tinta, currentColor)) 18%, transparent);
    }
    .tienda-packs {
      display: grid;
      gap: 8px;
      margin: 12px 0;
    }
    .tienda-pack {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 12px;
      width: 100%;
      padding: 10px 12px;
      border-radius: 8px;
      border: 1.5px solid color-mix(in srgb, var(--tinta-ficha, var(--tinta, currentColor)) 22%, transparent);
      background: transparent;
      color: inherit;
      text-align: left;
      cursor: pointer;
      font: inherit;
    }
    .tienda-pack:hover:not(:disabled) {
      border-color: var(--acento, var(--forest-mid));
    }
    .tienda-pack.activo {
      border-color: var(--acento, var(--forest-mid));
      background: color-mix(in srgb, var(--acento, var(--forest-mid)) 12%, transparent);
    }
    .tienda-pack:disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }
    .tienda-pack-texto {
      display: flex;
      flex-direction: column;
      gap: 2px;
    }
    .tienda-pack-ahorro {
      font-size: 13px;
      color: var(--acento, var(--forest-mid));
      font-weight: 600;
    }
    .tienda-pack-importe {
      font-weight: 700;
      font-variant-numeric: tabular-nums;
      white-space: nowrap;
    }
  `
})
export class FichaProductoTiendaComponent implements OnInit, OnDestroy {
  alias = '';
  tienda: TiendaPublicaDto | null = null;
  producto: ProductoTiendaDto | null = null;
  noEncontrado = false;
  error = '';
  elegida = 0;
  enCarrito = 0;
  talleElegidoId: number | null = null;
  unidades = 0;
  cotizacion: CotizacionTiendaDto | null = null;
  carritoAbierto = !window.matchMedia('(max-width: 800px)').matches;
  readonly maximo = MAXIMO_POR_PRODUCTO;
  readonly tinta = tintaDe;
  readonly tintaFicha = tintaDeFicha;
  private readonly tituloAnterior = document.title;
  private descripcionAnterior = '';
  private metaLista = false;
  private rutaProducto?: Subscription;
  private idsEnCarrito = new Set<number>();

  constructor(
    private readonly ruta: ActivatedRoute,
    private readonly api: ApiService,
    private readonly carrito: CarritoTiendaService,
    private readonly meta: Meta,
    private readonly medicion: MedicionTiendaService,
    readonly tema: TemaService
  ) {}

  ngOnInit(): void {
    this.alias = this.ruta.snapshot.paramMap.get('alias') ?? '';
    this.api.tienda(this.alias).subscribe({
      next: (t) => {
        this.tienda = t;
        this.medicion.configurar(t.metaPixelId, t.googleAnalyticsId);
        if (t.demo) this.meta.updateTag({ name: 'robots', content: 'noindex, nofollow' });
        this.leerCarrito();
        this.actualizarMeta();
      },
      error: (e) => {
        if (e.status === 404) this.noEncontrado = true;
        else this.error = e.status === 429 ? 'Demasiadas consultas. Esperá un minuto.' : 'No se pudo abrir la tienda.';
      }
    });
    this.rutaProducto = this.ruta.paramMap.subscribe((parametros) => this.cargarProducto(Number(parametros.get('id'))));
  }

  private cargarProducto(id: number): void {
    this.producto = null;
    this.noEncontrado = false;
    this.error = '';
    this.elegida = 0;
    this.talleElegidoId = null;
    window.scrollTo({ top: 0 });
    this.api.productoTienda(this.alias, id).subscribe({
      next: (p) => {
        this.producto = p;
        this.medicion.verProducto(p.id, p.nombre, p.precio);
        this.leerCarrito();
        this.actualizarMeta();
      },
      error: (e) => {
        if (e.status === 404) this.noEncontrado = true;
        else this.error = e.status === 429 ? 'Demasiadas consultas. Esperá un minuto.' : 'No se pudo abrir el producto.';
      }
    });
  }

  ngOnDestroy(): void {
    this.rutaProducto?.unsubscribe();
    document.title = this.tituloAnterior;
    if (this.metaLista) ponerDescripcion(this.meta, this.descripcionAnterior);
  }

  recomendados(): ProductoTiendaDto[] {
    if (!this.tienda || !this.producto) return [];
    return this.tienda.destacados.filter((d) => d.id !== this.producto!.id).slice(0, RECOMENDADOS_EN_FICHA);
  }

  enCarritoDe(idProducto: number): boolean {
    return this.idsEnCarrito.has(idProducto);
  }

  private actualizarMeta(): void {
    if (!this.tienda || !this.producto) return;
    document.title = `${this.producto.nombre} · ${this.tienda.nombre}`;
    const texto = descripcionProducto(this.producto.nombre, this.producto.precio, this.tienda.nombre, this.producto.descripcion);
    if (!this.metaLista) {
      this.descripcionAnterior = ponerDescripcion(this.meta, texto);
      this.metaLista = true;
    } else {
      ponerDescripcion(this.meta, texto);
    }
  }

  propio(color: string | null): string | null {
    return colorSiClaro(this.tema.tema(), color, !!this.tienda?.soloPaleta);
  }

  get totalCarrito(): number {
    return this.cotizacion?.total ?? 0;
  }

  fotoActual() {
    return this.producto?.imagenes[this.elegida] ?? this.producto?.imagenes[0];
  }

  urlFoto(idImagen: number): string {
    return this.api.urlImagenTienda(this.alias, idImagen);
  }

  elegirTalle(idTalle: number): void {
    this.talleElegidoId = idTalle;
    this.leerCarrito();
  }

  packHabilitado(pack: PackTiendaDto): boolean {
    if (!this.producto || !this.producto.hayStock) return false;
    if (this.producto.esIndumentaria) {
      if (this.talleElegidoId === null) return false;
      if (pack.tallesConStock) return pack.tallesConStock.includes(this.talleElegidoId);
    }
    return pack.hayStock;
  }

  poner(cantidad: number): void {
    if (!this.producto) return;
    if (cantidad > this.enCarrito) this.medicion.agregarCarrito(this.producto.id, this.producto.nombre, this.producto.precio, cantidad - this.enCarrito);
    this.carrito.poner(this.alias, this.producto.id, cantidad, this.producto.esIndumentaria ? this.talleElegidoId : null);
    this.leerCarrito();
  }

  cambiarLinea(idProducto: number, cantidad: number, idTalleProducto?: number | null): void {
    this.carrito.poner(this.alias, idProducto, cantidad, idTalleProducto ?? null);
    this.leerCarrito();
  }

  private cantidadDeEste(items: { idProducto: number; cantidad: number; idTalleProducto?: number | null }[]): number {
    if (!this.producto) return 0;
    const idTalle = this.producto.esIndumentaria ? this.talleElegidoId : null;
    return items.find((i) => i.idProducto === this.producto!.id && (i.idTalleProducto ?? null) === idTalle)?.cantidad ?? 0;
  }

  precio(n: number): string {
    return `$ ${Number(n).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
  }

  private leerCarrito(): void {
    const items = this.carrito.items(this.alias);
    this.enCarrito = this.cantidadDeEste(items);
    this.unidades = items.reduce((total, i) => total + i.cantidad, 0);
    this.idsEnCarrito = new Set(items.map((i) => i.idProducto));
    if (items.length === 0) {
      this.cotizacion = null;
      return;
    }
    this.api.cotizarCarritoTienda(this.alias, items).subscribe({
      next: (c) => {
        c.noDisponibles.forEach((id) => this.carrito.sacar(this.alias, id));
        const quedan = this.carrito.items(this.alias);
        this.enCarrito = this.cantidadDeEste(quedan);
        this.unidades = quedan.reduce((total, i) => total + i.cantidad, 0);
        this.idsEnCarrito = new Set(quedan.map((i) => i.idProducto));
        this.cotizacion = c;
      }
    });
  }
}
