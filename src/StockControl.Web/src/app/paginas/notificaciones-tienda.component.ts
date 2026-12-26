import { ChangeDetectionStrategy, Component } from '@angular/core';
import { PreferenciasAvisosComponent } from './preferencias-avisos.component';

@Component({
  selector: 'sc-notificaciones-tienda',
  imports: [PreferenciasAvisosComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="topbar">
      <h1>Notificaciones</h1>
    </div>
    <sc-preferencias-avisos />
  `
})
export class NotificacionesTiendaComponent {}
