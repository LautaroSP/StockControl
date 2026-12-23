import { Injectable } from '@angular/core';

export interface DatosCompradorGuardados {
  nombre: string;
  telefono: string;
  email: string;
}

const CLAVE = 'sc-comprador';

@Injectable({ providedIn: 'root' })
export class CompradorTiendaService {
  leer(): DatosCompradorGuardados | null {
    try {
      const crudo = localStorage.getItem(CLAVE);
      if (!crudo) return null;
      const dato = JSON.parse(crudo) as Partial<DatosCompradorGuardados>;
      if (!dato || typeof dato !== 'object') return null;
      const nombre = typeof dato.nombre === 'string' ? dato.nombre : '';
      const telefono = typeof dato.telefono === 'string' ? dato.telefono : '';
      const email = typeof dato.email === 'string' ? dato.email : '';
      if (!nombre && !telefono && !email) return null;
      return { nombre, telefono, email };
    } catch {
      return null;
    }
  }

  guardar(datos: DatosCompradorGuardados): void {
    try {
      localStorage.setItem(CLAVE, JSON.stringify({
        nombre: datos.nombre.trim(),
        telefono: datos.telefono.trim(),
        email: datos.email.trim()
      }));
    } catch {
      // Sin almacenamiento disponible: el pedido sigue igual.
    }
  }

  olvidar(): void {
    try {
      localStorage.removeItem(CLAVE);
    } catch {
      // Sin almacenamiento disponible.
    }
  }
}
