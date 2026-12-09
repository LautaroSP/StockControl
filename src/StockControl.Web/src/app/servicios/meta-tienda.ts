import { Meta } from '@angular/platform-browser';

/** Misma lógica que ServicioOpenGraphTienda.DescripcionTienda (sin el corte de 160). */
export function descripcionTienda(nombre: string, direccion: string | null | undefined): string {
  const dir = (direccion ?? '').trim();
  return dir ? `Pedí online en ${nombre}. ${dir}.` : `Pedí online en ${nombre}.`;
}

/** Misma lógica que ServicioOpenGraphTienda.DescripcionProducto. */
export function descripcionProducto(
  nombre: string,
  precio: number,
  nombreLocal: string,
  descripcion: string | null | undefined
): string {
  const propia = (descripcion ?? '').trim();
  if (propia) return propia;
  const pesos = precio.toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  return `${nombre} a $ ${pesos} en ${nombreLocal}. Pedí online.`;
}

/** Pone la meta description y devuelve la que había. */
export function ponerDescripcion(meta: Meta, texto: string): string {
  const anterior = meta.getTag('name="description"')?.content ?? '';
  meta.updateTag({ name: 'description', content: texto });
  return anterior;
}
