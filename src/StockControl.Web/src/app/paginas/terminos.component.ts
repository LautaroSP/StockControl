import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TemaComponent } from '../tema.component';
import { PiePublicoComponent } from '../pie-publico.component';

@Component({
    selector: 'sc-terminos',
    imports: [RouterLink, TemaComponent, PiePublicoComponent],
    changeDetection: ChangeDetectionStrategy.Eager,
    template: `
    <sc-tema />
    <div class="auth" style="padding-top:72px;align-items:start">
      <article class="panel legal">
        <div class="brand" style="border:0;padding:0 0 8px">
          <strong>StockControl</strong>
          <span>Versión 2 · 3 de diciembre de 2026</span>
        </div>
        <h1>Términos y condiciones</h1>
        <p>StockControl lo presta Lautaro Parandelli, persona física, identificación 23-40133767-9, con domicilio en Avenida Rivadavia 15240, 4.º D, Haedo, Partido de Morón, Provincia de Buenos Aires. Mail para temas legales y de datos personales: <a href="mailto:lautaroparandelli&#64;gmail.com">lautaroparandelli&#64;gmail.com</a>.</p>
        <p>StockControl es el servicio de caja y stock. Al crear la cuenta hay una prueba de 7 días, en un local. En la prueba se pueden cargar productos y cobrar. Pasados los 7 días, el local sigue si se abona el plan publicado en el inicio: el mes, con débito automático, o el año pago de una vez, que no se renueva solo. Una promo, si está publicada, se elige al pagar.</p>
        <p>El abono se cobra con Mercado Pago: un pago del mes o el débito automático. Ese cobro es el servicio, no las ventas del mostrador. La baja y la cancelación del débito se hacen desde Abono, en la cuenta. Con débito activo hay 3 días de gracia después del vencimiento. Cada local se abona por separado. Un local nuevo que contrata el dueño no tiene prueba: no opera hasta el pago. Los empleados no tienen un cargo aparte.</p>
        <p>Si el abono está vencido o pendiente, ese local no puede cobrar. La tienda, si estaba publicada, muestra que está temporalmente cerrada.</p>
        <p>Una suba de precio no cambia el período ya pagado: rige desde el próximo cobro. Al entrar, el dueño o el socio ve un aviso («A partir del próximo mes…») y confirma la lectura. Si no quiere seguir, se da de baja desde Abono y el mes pagado sigue. Una baja de precio rige desde el próximo cobro, sin aviso. El local con el año pago no ve ese aviso: el año no se toca y no se renueva solo.</p>
        <p>Si el servicio se corta, el próximo abono de cada local que estaba al día tiene un descuento: más de 48 horas, 25 %; más de 72 horas, 50 %; más de 5 días, 75 %; más de 7 días, ese mes es gratis.</p>
        <p>Los productos, las ventas y los clientes son del local. El dueño responde por sus empleados y por lo que cargan. Al darse de baja puede pedir una copia de esos datos al mail legal. Se borran cuando el local ya no está activo, salvo lo que haga falta guardar mientras haya un reclamo abierto.</p>
        <p>Mercado Pago es un tercero. El dinero del mostrador y de la tienda entra en la cuenta de Mercado Pago del local, no en la de StockControl. El ticket no es factura. La factura la emite el local, si corresponde.</p>
        <p>La tienda online tiene términos propios: hay un cargo de gestión por pedido a cargo del local. El detalle, el plazo y qué pasa si no se paga están en <a routerLink="/terminos-tienda-online">términos de la tienda online</a>. Hay que aceptarlos para activar la tienda.</p>
        <p>No está permitido copiar el sitio ni el sistema, ni republicarlos para armar otro. Ver la página no autoriza a hacer una copia. StockControl puede suspender la cuenta por un uso que perjudique el servicio o a otros locales.</p>
        <p>Los reclamos del servicio se rigen por la ley argentina. La jurisdicción es la Provincia de Buenos Aires.</p>
        <p class="meta"><a routerLink="/privacidad">Política de privacidad</a> · <a routerLink="/arrepentimiento">Arrepentimiento</a></p>
        <p class="meta"><a routerLink="/registro">Registrate</a> · <a routerLink="/login">Entrar</a> · <a routerLink="/">Inicio</a></p>
      </article>
    </div>
    <sc-pie-publico />
  `
})
export class TerminosComponent implements OnInit {
  ngOnInit(): void {
    document.title = 'StockControl — términos';
  }
}
