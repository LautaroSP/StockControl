import { Injectable } from '@angular/core';
import { ItemCarritoTienda } from './api.service';

export const MAXIMO_POR_PRODUCTO = 99;

/** Carrito del comprador en el navegador, uno por tienda. Guarda producto, talle (si aplica) y cantidad. */
@Injectable({ providedIn: 'root' })
export class CarritoTiendaService {
  items(alias: string): ItemCarritoTienda[] {
    try {
      const guardado = JSON.parse(localStorage.getItem(this.clave(alias)) ?? '[]');
      return Array.isArray(guardado)
        ? guardado.filter((i) => Number.isInteger(i?.idProducto) && Number.isInteger(i?.cantidad) && i.cantidad > 0)
        : [];
    } catch {
      return [];
    }
  }

  poner(alias: string, idProducto: number, cantidad: number, idTalleProducto?: number | null): void {
    const idTalle = idTalleProducto ?? null;
    const resto = this.items(alias).filter((i) => !(i.idProducto === idProducto && (i.idTalleProducto ?? null) === idTalle));
    const valor = Math.min(MAXIMO_POR_PRODUCTO, Math.floor(cantidad));
    if (valor <= 0) {
      this.guardar(alias, resto);
      return;
    }
    const linea: ItemCarritoTienda = idTalle != null ? { idProducto, cantidad: valor, idTalleProducto: idTalle } : { idProducto, cantidad: valor };
    this.guardar(alias, [...resto, linea]);
  }

  /** Sin talle saca todas las líneas del producto; con talle, solo esa. */
  sacar(alias: string, idProducto: number, idTalleProducto?: number | null): void {
    const resto = idTalleProducto === undefined
      ? this.items(alias).filter((i) => i.idProducto !== idProducto)
      : this.items(alias).filter((i) => !(i.idProducto === idProducto && (i.idTalleProducto ?? null) === (idTalleProducto ?? null)));
    this.guardar(alias, resto);
  }

  vaciar(alias: string): void {
    localStorage.removeItem(this.clave(alias));
  }

  private guardar(alias: string, items: ItemCarritoTienda[]): void {
    if (items.length === 0) this.vaciar(alias);
    else localStorage.setItem(this.clave(alias), JSON.stringify(items));
  }

  private clave(alias: string): string {
    return `carrito-tienda:${alias}`;
  }
}
