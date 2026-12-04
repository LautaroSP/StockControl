import { Component, OnInit, signal, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService, AvisoPrecioDto } from './servicios/api.service';

@Component({
    selector: 'sc-aviso-precio',
    imports: [RouterLink],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    @if (!oculto()) {
      @if (avisos()[0]; as aviso) {
        <div class="dialogo-fondo">
          <div class="dialogo" role="dialog" aria-modal="true" aria-labelledby="aviso-precio-titulo">
            <p id="aviso-precio-titulo">A partir del próximo mes, el abono de {{ aviso.nombrePlan }} es $ {{ pesos(aviso.precioNuevo) }}. Hoy pagás $ {{ pesos(aviso.precioHoy) }}.</p>
            @if (aviso.tieneDebito) {
              <p>El débito automático va a cobrar $ {{ pesos(aviso.precioNuevo) }}.</p>
            }
            <p class="meta"><a routerLink="/activar">Dar de baja</a>. El mes pagado sigue.</p>
            @if (error()) { <p class="error">{{ error() }}</p> }
            <div class="row dialogo-acciones">
              <button class="btn" type="button" [disabled]="ocupado()" (click)="oculto.set(true)">Ahora no</button>
              <button class="btn btn-primary" type="button" [disabled]="ocupado()" (click)="confirmar(aviso)">Confirmar lectura</button>
            </div>
          </div>
        </div>
      }
    }
  `
})
export class AvisoPrecioComponent implements OnInit {
  readonly avisos = signal<AvisoPrecioDto[]>([]);
  readonly oculto = signal(false);
  readonly ocupado = signal(false);
  readonly error = signal('');

  constructor(private readonly api: ApiService) {}

  ngOnInit(): void {
    this.api.avisosPrecio().subscribe({
      next: (lista) => this.avisos.set(lista),
      error: () => this.avisos.set([])
    });
  }

  confirmar(aviso: AvisoPrecioDto): void {
    this.ocupado.set(true);
    this.error.set('');
    this.api.confirmarAvisoPrecio(aviso.idCambio).subscribe({
      next: () => {
        this.ocupado.set(false);
        this.avisos.update((lista) => lista.filter((a) => a.idCambio !== aviso.idCambio));
      },
      error: () => {
        this.ocupado.set(false);
        this.error.set('No se pudo confirmar la lectura.');
      }
    });
  }

  pesos(n: number): string {
    return Math.trunc(n).toLocaleString('es-AR');
  }
}
