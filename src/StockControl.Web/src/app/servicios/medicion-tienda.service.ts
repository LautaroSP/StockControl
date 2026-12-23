import { Injectable } from '@angular/core';

declare global {
  interface Window {
    fbq?: (...args: unknown[]) => void;
    _fbq?: unknown;
    dataLayer?: unknown[];
    gtag?: (...args: unknown[]) => void;
  }
}

/** Carga Meta Pixel y/o GA4 solo si la tienda los configuró, y dispara eventos sin datos personales. */
@Injectable({ providedIn: 'root' })
export class MedicionTiendaService {
  private pixelCargado = '';
  private gaCargado = '';

  configurar(metaPixelId?: string | null, googleAnalyticsId?: string | null): void {
    const pixel = (metaPixelId ?? '').trim();
    const ga = (googleAnalyticsId ?? '').trim();
    if (pixel && pixel !== this.pixelCargado) this.cargarMetaPixel(pixel);
    if (ga && ga !== this.gaCargado) this.cargarGa4(ga);
  }

  verProducto(id: number, nombre: string, precio: number): void {
    if (this.pixelCargado && window.fbq) {
      window.fbq('track', 'ViewContent', {
        content_ids: [String(id)],
        content_name: nombre,
        content_type: 'product',
        value: precio,
        currency: 'ARS'
      });
    }
    if (this.gaCargado && window.gtag) {
      window.gtag('event', 'view_item', {
        currency: 'ARS',
        value: precio,
        items: [{ item_id: String(id), item_name: nombre, price: precio }]
      });
    }
  }

  agregarCarrito(id: number, nombre: string, precio: number, cantidad = 1): void {
    if (this.pixelCargado && window.fbq) {
      window.fbq('track', 'AddToCart', {
        content_ids: [String(id)],
        content_name: nombre,
        content_type: 'product',
        value: precio * cantidad,
        currency: 'ARS'
      });
    }
    if (this.gaCargado && window.gtag) {
      window.gtag('event', 'add_to_cart', {
        currency: 'ARS',
        value: precio * cantidad,
        items: [{ item_id: String(id), item_name: nombre, price: precio, quantity: cantidad }]
      });
    }
  }

  iniciarCheckout(total: number, cantidad: number): void {
    if (this.pixelCargado && window.fbq) {
      window.fbq('track', 'InitiateCheckout', { value: total, num_items: cantidad, currency: 'ARS' });
    }
    if (this.gaCargado && window.gtag) {
      window.gtag('event', 'begin_checkout', { currency: 'ARS', value: total });
    }
  }

  compra(codigo: string, total: number): void {
    if (this.pixelCargado && window.fbq) {
      window.fbq('track', 'Purchase', { value: total, currency: 'ARS' });
    }
    if (this.gaCargado && window.gtag) {
      window.gtag('event', 'purchase', { transaction_id: codigo, currency: 'ARS', value: total });
    }
  }

  private cargarMetaPixel(id: string): void {
    this.pixelCargado = id;
    if (!window.fbq) {
      type FbqFn = ((...args: unknown[]) => void) & {
        callMethod?: (...a: unknown[]) => void;
        queue: unknown[];
        loaded: boolean;
        version: string;
        push: unknown;
      };
      const f: FbqFn = ((...args: unknown[]) => {
        if (f.callMethod) f.callMethod(...args);
        else f.queue.push(args);
      }) as FbqFn;
      f.queue = [];
      f.loaded = true;
      f.version = '2.0';
      f.push = f;
      window.fbq = f;
      window._fbq = f;
      const s = document.createElement('script');
      s.async = true;
      s.src = 'https://connect.facebook.net/en_US/fbevents.js';
      document.head.appendChild(s);
    }
    window.fbq('init', id);
    window.fbq('track', 'PageView');
  }

  private cargarGa4(id: string): void {
    this.gaCargado = id;
    window.dataLayer = window.dataLayer || [];
    if (!window.gtag) {
      window.gtag = function (...args: unknown[]) {
        window.dataLayer!.push(args);
      };
      const s = document.createElement('script');
      s.async = true;
      s.src = `https://www.googletagmanager.com/gtag/js?id=${encodeURIComponent(id)}`;
      document.head.appendChild(s);
      window.gtag('js', new Date());
    }
    window.gtag('config', id);
  }
}
