import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { PiePublicoComponent } from '../pie-publico.component';
import { EntradaIndice, renderizarMarkdown } from '../servicios/markdown';
import { TemaComponent } from '../tema.component';

@Component({
  selector: 'sc-manual',
  imports: [RouterLink, TemaComponent, PiePublicoComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: [`
    .manual-wrap {
      max-width: 1120px;
      margin: 0 auto;
      padding: 72px 20px 48px;
    }
    .manual-top {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 12px;
      margin-bottom: 20px;
    }
    .manual-layout {
      display: grid;
      grid-template-columns: 260px minmax(0, 1fr);
      gap: 24px;
      align-items: start;
    }
    .manual-indice {
      position: sticky;
      top: 20px;
      max-height: calc(100vh - 40px);
      overflow-y: auto;
      padding: 16px;
      background: var(--panel);
      border: 1px solid var(--line);
      border-radius: 10px;
      box-shadow: var(--shadow);
    }
    .manual-indice h2 {
      margin: 0 0 10px;
      font-size: 0.85rem;
      text-transform: uppercase;
      letter-spacing: 0.04em;
      color: var(--ink-soft);
    }
    .manual-indice ul {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-direction: column;
      gap: 4px;
    }
    .manual-indice a {
      display: block;
      padding: 4px 8px;
      border-radius: 6px;
      color: var(--ink);
      text-decoration: none;
      font-size: 0.9rem;
      line-height: 1.35;
    }
    .manual-indice a:hover {
      background: var(--table-hover);
      color: var(--moss);
    }
    .manual-indice .sub a {
      padding-left: 20px;
      font-size: 0.84rem;
      color: var(--ink-soft);
    }
    .manual-cuerpo {
      padding: 28px 32px;
      background: var(--panel);
      border: 1px solid var(--line);
      border-radius: 10px;
      box-shadow: var(--shadow);
      min-width: 0;
    }
    :host ::ng-deep .manual-md h1 {
      margin: 0 0 12px;
      font-size: 1.8rem;
      line-height: 1.2;
    }
    :host ::ng-deep .manual-md h2 {
      margin: 28px 0 10px;
      padding-bottom: 6px;
      border-bottom: 1px solid var(--line);
      font-size: 1.3rem;
      scroll-margin-top: 20px;
    }
    :host ::ng-deep .manual-md h3 {
      margin: 20px 0 8px;
      font-size: 1.05rem;
      scroll-margin-top: 20px;
    }
    :host ::ng-deep .manual-md p,
    :host ::ng-deep .manual-md li {
      line-height: 1.6;
      color: var(--ink);
    }
    :host ::ng-deep .manual-md ul,
    :host ::ng-deep .manual-md ol {
      padding-left: 22px;
      margin: 8px 0 14px;
    }
    :host ::ng-deep .manual-md li { margin-bottom: 4px; }
    :host ::ng-deep .manual-md hr {
      border: 0;
      border-top: 1px solid var(--line);
      margin: 24px 0;
    }
    :host ::ng-deep .manual-md code {
      font-family: var(--mono);
      font-size: 0.88em;
      padding: 1px 5px;
      border-radius: 4px;
      background: var(--table-head);
      border: 1px solid var(--line);
    }
    :host ::ng-deep .manual-md pre {
      padding: 12px 14px;
      border-radius: 8px;
      background: var(--table-head);
      border: 1px solid var(--line);
      overflow-x: auto;
    }
    :host ::ng-deep .manual-md pre code {
      padding: 0;
      border: 0;
      background: transparent;
    }
    :host ::ng-deep .manual-md blockquote {
      margin: 12px 0;
      padding: 8px 14px;
      border-left: 3px solid var(--moss);
      background: var(--table-head);
      border-radius: 0 6px 6px 0;
    }
    :host ::ng-deep .manual-md a {
      color: var(--moss);
    }
    :host ::ng-deep .manual-md .manual-tabla {
      overflow-x: auto;
      margin: 14px 0;
    }
    :host ::ng-deep .manual-md table {
      width: 100%;
      border-collapse: collapse;
      font-size: 0.92rem;
    }
    :host ::ng-deep .manual-md th,
    :host ::ng-deep .manual-md td {
      padding: 8px 10px;
      border: 1px solid var(--line);
      text-align: left;
    }
    :host ::ng-deep .manual-md th {
      background: var(--table-head);
      font-weight: 600;
    }
    @media (max-width: 860px) {
      .manual-layout {
        grid-template-columns: 1fr;
      }
      .manual-indice {
        position: static;
        max-height: none;
      }
      .manual-cuerpo {
        padding: 20px;
      }
    }
  `],
  template: `
    <sc-tema />
    <div class="manual-wrap">
      <div class="manual-top">
        <div class="brand" style="border:0;padding:0">
          <strong>TiendaCaja</strong>
          <span>Manual de usuario</span>
        </div>
        <a routerLink="/" class="btn">Volver al inicio</a>
      </div>

      @if (error) {
        <div class="panel" style="padding:20px">{{ error }}</div>
      } @else if (cargando) {
        <div class="panel" style="padding:20px">Cargando manual…</div>
      } @else {
        <div class="manual-layout">
          <nav class="manual-indice" aria-label="Índice del manual">
            <h2>Índice</h2>
            <ul>
              @for (item of indice; track item.id) {
                <li [class.sub]="item.nivel === 3">
                  <a href="#{{ item.id }}" (click)="irA($event, item.id)">{{ item.texto }}</a>
                </li>
              }
            </ul>
          </nav>

          <article class="manual-cuerpo">
            <div class="manual-md" [innerHTML]="contenido" (click)="alHacerClick($event)"></div>
          </article>
        </div>
      }
    </div>
    <sc-pie-publico />
  `
})
export class ManualComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly cdr = inject(ChangeDetectorRef);

  cargando = true;
  error = '';
  indice: EntradaIndice[] = [];
  contenido: SafeHtml = '';

  ngOnInit(): void {
    document.title = 'TiendaCaja — manual de usuario';
    this.http.get('/manual-de-usuario.md', { responseType: 'text' }).subscribe({
      next: (md) => {
        const res = renderizarMarkdown(md);
        this.indice = res.indice;
        this.contenido = this.sanitizer.bypassSecurityTrustHtml(res.html);
        this.cargando = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.error = 'No se pudo cargar el manual.';
        this.cargando = false;
        this.cdr.markForCheck();
      }
    });
  }

  irA(ev: Event, id: string): void {
    ev.preventDefault();
    const el = document.getElementById(id);
    if (el) el.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  alHacerClick(ev: Event): void {
    const target = ev.target as HTMLElement | null;
    const link = target?.closest('a[href^="#"]') as HTMLAnchorElement | null;
    if (!link) return;
    const id = link.getAttribute('href')?.slice(1);
    if (!id) return;
    const el = document.getElementById(id);
    if (el) {
      ev.preventDefault();
      el.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
  }
}
