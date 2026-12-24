import { Component, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
    selector: 'sc-pie-publico',
    imports: [RouterLink],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <footer class="site-foot">
      <div class="foot-row">
        <span>TiendaCaja · Argentina</span>
        <nav aria-label="Pie">
          <a routerLink="/">Inicio</a>
          <a routerLink="/preguntas">Preguntas frecuentes</a>
          <a routerLink="/manual">Manual</a>
          <a routerLink="/sobre-nosotros">Sobre nosotros</a>
          <a routerLink="/contacto">Contacto</a>
          <a routerLink="/terminos">Términos</a>
          <a routerLink="/privacidad">Privacidad</a>
          <a routerLink="/arrepentimiento">Botón de arrepentimiento</a>
          <a href="https://www.argentina.gob.ar/economia/industria-y-comercio/defensadelconsumidor" target="_blank" rel="noopener">Defensa del consumidor</a>
        </nav>
      </div>
    </footer>
  `
})
export class PiePublicoComponent {}
