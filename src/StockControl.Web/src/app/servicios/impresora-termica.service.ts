import { Injectable, signal } from '@angular/core';
import type { TicketDto } from './api.service';

interface PuertoSerie {
  open(opciones: { baudRate: number }): Promise<void>;
  close(): Promise<void>;
  forget?(): Promise<void>;
  getInfo?(): { usbVendorId?: number; usbProductId?: number };
  readonly readable: ReadableStream<Uint8Array> | null;
  readonly writable: WritableStream<Uint8Array> | null;
}

interface NavegadorSerie {
  getPorts(): Promise<PuertoSerie[]>;
  requestPort(): Promise<PuertoSerie>;
}

const CLAVE_INSTANTANEA = 'sc_impresion_instantanea';

const CP850: Record<string, number> = {
  'á': 0xa0, 'é': 0x82, 'í': 0xa1, 'ó': 0xa2, 'ú': 0xa3, 'ñ': 0xa4, 'ü': 0x81,
  'Á': 0xb5, 'É': 0x90, 'Í': 0xd6, 'Ó': 0xe0, 'Ú': 0xe9, 'Ñ': 0xa5, 'Ü': 0x9a,
  '¡': 0xad, '¿': 0xa8, '°': 0xf8, '·': 0xfa, '×': 0x78, '−': 0x2d, '—': 0x2d
};

function serialApi(): NavegadorSerie | null {
  if (typeof navigator === 'undefined') return null;
  return (navigator as unknown as { serial?: NavegadorSerie }).serial ?? null;
}

function codificarCp850(texto: string): Uint8Array {
  const out: number[] = [];
  for (const ch of texto) {
    const mapeado = CP850[ch];
    if (mapeado !== undefined) {
      out.push(mapeado);
    } else {
      const code = ch.charCodeAt(0);
      out.push(code >= 0x20 && code <= 0x7e ? code : code === 0x0a ? 0x0a : 0x3f);
    }
  }
  return new Uint8Array(out);
}

function dinero(n: number): string {
  return `$ ${Number(n).toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
}

function cantidad(n: number): string {
  return Number(n).toLocaleString('es-AR', { maximumFractionDigits: 3 });
}

function fila(izq: string, der: string, ancho: number): string {
  const espacio = ancho - izq.length - der.length;
  if (espacio >= 1) return izq + ' '.repeat(espacio) + der;
  const maxIzq = Math.max(1, ancho - der.length - 1);
  return izq.slice(0, maxIzq) + ' ' + der;
}

function envolver(texto: string, ancho: number): string[] {
  if (texto.length <= ancho) return [texto];
  const lineas: string[] = [];
  let resto = texto;
  while (resto.length > ancho) {
    let corte = resto.lastIndexOf(' ', ancho);
    if (corte <= 0) corte = ancho;
    lineas.push(resto.slice(0, corte).trimEnd());
    resto = resto.slice(corte).trimStart();
  }
  if (resto) lineas.push(resto);
  return lineas;
}

function describirPuerto(puerto: PuertoSerie): string {
  const info = puerto.getInfo?.();
  if (info?.usbVendorId && info?.usbProductId) {
    const vid = info.usbVendorId.toString(16).toUpperCase().padStart(4, '0');
    const pid = info.usbProductId.toString(16).toUpperCase().padStart(4, '0');
    return `Puerto USB (VID ${vid} · PID ${pid})`;
  }
  return 'Puerto serie autorizado';
}

@Injectable({ providedIn: 'root' })
export class ImpresoraTermicaService {
  readonly soportada = serialApi() !== null;
  readonly conectada = signal(false);
  readonly etiqueta = signal('');
  readonly instantanea = signal(localStorage.getItem(CLAVE_INSTANTANEA) === '1');

  private puerto: PuertoSerie | null = null;

  fijarInstantanea(valor: boolean): void {
    this.instantanea.set(valor);
    localStorage.setItem(CLAVE_INSTANTANEA, valor ? '1' : '0');
  }

  async verificarPuertoGuardado(): Promise<boolean> {
    const api = serialApi();
    if (!api) return false;
    try {
      const puertos = await api.getPorts();
      if (puertos.length > 0) {
        this.puerto = puertos[0];
        this.conectada.set(true);
        this.etiqueta.set(describirPuerto(this.puerto));
        return true;
      }
    } catch {
      /* sin permisos previos */
    }
    this.puerto = null;
    this.conectada.set(false);
    this.etiqueta.set('');
    return false;
  }

  async elegirPuerto(): Promise<boolean> {
    const api = serialApi();
    if (!api) return false;
    try {
      const elegido = await api.requestPort();
      this.puerto = elegido;
      this.conectada.set(true);
      this.etiqueta.set(describirPuerto(elegido));
      return true;
    } catch {
      return false;
    }
  }

  async olvidarPuerto(): Promise<void> {
    try {
      if (this.puerto?.forget) await this.puerto.forget();
    } catch {
      /* ignorar si el navegador no soporta forget */
    }
    this.puerto = null;
    this.conectada.set(false);
    this.etiqueta.set('');
  }

  async imprimirPrueba(nombreLocal: string, formato: string): Promise<void> {
    const ancho = formato === 'POS-58' ? 32 : 48;
    const sep = '-'.repeat(ancho);
    const bloques: Uint8Array[] = [
      new Uint8Array([0x1b, 0x40, 0x1b, 0x74, 0x02]),
      new Uint8Array([0x1b, 0x61, 0x01, 0x1b, 0x45, 0x01]),
      codificarCp850(`${nombreLocal || 'TiendaCaja'}\n`),
      new Uint8Array([0x1b, 0x45, 0x00]),
      codificarCp850(`Ticket de prueba (${formato === 'POS-58' ? '58 mm' : '80 mm'})\n`),
      codificarCp850(`${sep}\n`),
      codificarCp850('Impresion instantanea lista.\n'),
      codificarCp850(`${new Date().toLocaleString('es-AR')}\n\n\n\n`),
      new Uint8Array([0x1d, 0x56, 0x42, 0x00])
    ];
    await this.enviar(bloques);
  }

  async imprimirTicket(ticket: TicketDto, nombreLocal: string, formato: string, pendiente: number | null = null): Promise<void> {
    const ancho = formato === 'POS-58' ? 32 : 48;
    const sep = '-'.repeat(ancho);
    const f = new Date(ticket.fecha);
    const fechaHora = `${f.toLocaleDateString('es-AR')} ${f.toLocaleTimeString('es-AR', { hour: '2-digit', minute: '2-digit' })}`;
    const cajaTxt = ticket.nroCaja ? ` · Caja ${ticket.nroCaja}` : '';

    const bloques: Uint8Array[] = [
      new Uint8Array([0x1b, 0x40, 0x1b, 0x74, 0x02]),
      new Uint8Array([0x1b, 0x61, 0x01, 0x1b, 0x45, 0x01]),
      codificarCp850(`${nombreLocal || 'Local'}\n`),
      new Uint8Array([0x1b, 0x45, 0x00]),
      codificarCp850(`${fechaHora}${cajaTxt}\n`),
      new Uint8Array([0x1b, 0x61, 0x00]),
      codificarCp850(`${sep}\n`)
    ];

    for (const l of ticket.lineas) {
      const titulo = l.recargoPorcentaje ? `${l.nombre} (+${l.recargoPorcentaje} %)` : l.nombre;
      for (const renglon of envolver(titulo, ancho)) {
        bloques.push(codificarCp850(`${renglon}\n`));
      }
      bloques.push(codificarCp850(`${fila(`${cantidad(l.cantidad)} x ${dinero(l.precio)}`, dinero(l.subTotal), ancho)}\n`));
      if (l.ahorro) {
        bloques.push(codificarCp850(`${fila(l.ahorro.descripcion, `-${dinero(l.ahorro.importe)}`, ancho)}\n`));
      }
      if (l.nota) {
        bloques.push(codificarCp850(`Oferta ${l.nota}\n`));
      }
    }

    if (ticket.ahorros.length) {
      bloques.push(codificarCp850(`${sep}\n`));
      for (const a of ticket.ahorros) {
        bloques.push(codificarCp850(`${fila(a.descripcion, `-${dinero(a.importe)}`, ancho)}\n`));
      }
    }

    bloques.push(codificarCp850(`${sep}\n`));
    bloques.push(new Uint8Array([0x1b, 0x45, 0x01]));
    bloques.push(codificarCp850(`${fila('TOTAL', dinero(ticket.total), ancho)}\n`));
    bloques.push(new Uint8Array([0x1b, 0x45, 0x00]));
    bloques.push(codificarCp850(`${sep}\n`));

    for (const m of ticket.medios) {
      bloques.push(codificarCp850(`${fila(m.descripcion, dinero(m.importe), ancho)}\n`));
    }
    if (pendiente !== null) {
      bloques.push(codificarCp850(`${fila('Pendiente de pago', dinero(pendiente), ancho)}\n`));
    }

    bloques.push(new Uint8Array([0x1b, 0x61, 0x01]));
    bloques.push(codificarCp850(`\n${cantidad(ticket.items)} ${ticket.items === 1 ? 'ítem' : 'ítems'}\n`));
    bloques.push(codificarCp850('¡Gracias por su compra!\n'));
    bloques.push(codificarCp850('Ticket no válido como factura\n\n\n\n'));
    bloques.push(new Uint8Array([0x1d, 0x56, 0x42, 0x00]));

    await this.enviar(bloques);
  }

  private async enviar(bloques: Uint8Array[]): Promise<void> {
    if (!this.puerto) await this.verificarPuertoGuardado();
    if (!this.puerto) throw new Error('No hay puerto de ticketera configurado.');

    const puerto = this.puerto;
    const yaAbierto = puerto.writable !== null;
    if (!yaAbierto) {
      await puerto.open({ baudRate: 9600 });
    }
    const writer = puerto.writable?.getWriter();
    if (!writer) throw new Error('No se pudo abrir la escritura en la ticketera.');
    try {
      for (const bloque of bloques) {
        await writer.write(bloque);
      }
    } finally {
      writer.releaseLock();
      if (!yaAbierto) {
        try {
          await puerto.close();
        } catch {
          /* ignorar error al cerrar */
        }
      }
    }
  }
}
