import { Component, ElementRef, HostListener, ViewChild, ChangeDetectionStrategy, effect } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { DialogoService } from './servicios/dialogo.service';
import { TemaService } from './servicios/tema.service';
import { VersionService } from './servicios/version.service';

@Component({
    selector: 'sc-root',
    imports: [RouterOutlet],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    @if (version.hayActualizacion()) {
      <div class="aviso-version" role="status">
        <span>Hay una actualización disponible.</span>
        <button class="btn btn-primary" type="button" (click)="version.actualizar()">Actualizar</button>
      </div>
    }
    <router-outlet />
    @if (dialogo.visible()) {
      <div class="dialogo-fondo">
        <div class="dialogo" role="dialog" aria-modal="true">
          <p>{{ dialogo.mensaje }}</p>
          @if (dialogo.conCampo) {
            <input #campoDialogo class="wide" [type]="dialogo.oculto ? 'password' : 'text'" [placeholder]="dialogo.placeholder" [value]="dialogo.valor" (input)="dialogo.escribir($event)" (keydown.enter)="dialogo.aceptar()" autofocus />
          }
          <div class="row dialogo-acciones">
            <button class="btn" type="button" (click)="dialogo.cancelar()">{{ dialogo.textoCancelar }}</button>
            @if (dialogo.textoOtro) {
              <button class="btn" type="button" (click)="dialogo.otro()">{{ dialogo.textoOtro }}</button>
            }
            <button class="btn btn-primary" type="button" (click)="dialogo.aceptar()" [attr.autofocus]="dialogo.conCampo ? null : ''">{{ dialogo.textoAceptar }}</button>
          </div>
        </div>
      </div>
    }
  `
})
export class AppComponent {
  @ViewChild('campoDialogo') campoDialogo?: ElementRef<HTMLInputElement>;

  constructor(tema: TemaService, readonly dialogo: DialogoService, readonly version: VersionService) {
    tema.aplicar();
    version.iniciar();
    effect(() => {
      const n = this.dialogo.apertura();
      if (n > 0 && this.dialogo.visible() && this.dialogo.conCampo) {
        setTimeout(() => this.campoDialogo?.nativeElement.focus());
      }
    });
  }

  @HostListener('document:keydown.escape')
  cancelar(): void {
    if (this.dialogo.visible()) this.dialogo.cancelar();
  }
}
