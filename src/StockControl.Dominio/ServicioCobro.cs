namespace StockControl.Dominio;

public static class ServicioCobro
{
    public static ResultadoCobro Cobrar(PedidoCobro pedido)
    {
        if (pedido.Items.Count == 0)
            throw new ErrorNegocio("El carrito está vacío.");

        var resultado = new ResultadoCobro
        {
            MetodoPago = pedido.MetodoPago,
            Descuento = pedido.DescuentoPorcentaje,
            PrecioCosto = pedido.CobrarAlCosto ? "SI" : "NO"
        };

        // La oferta de un producto cuenta todas sus unidades juntas, aunque vengan en talles distintos.
        var totales = TotalesPorProducto(pedido);
        var cobradasRestantes = new Dictionary<int, decimal>();
        decimal CobradasPara(ItemCarrito item, Producto? producto, bool precioLibre)
        {
            if (item.Cantidad < 0 || precioLibre || producto == null || item.IdProducto == 0)
                return item.Cantidad;
            if (!cobradasRestantes.TryGetValue(producto.Id, out var restantes))
            {
                var oferta = ServicioOfertas.Aplicable(pedido, producto.Id);
                restantes = ServicioOfertas.CantidadCobrada(oferta, totales.GetValueOrDefault(producto.Id));
                cobradasRestantes[producto.Id] = restantes;
            }
            var cobradas = Math.Min(item.Cantidad, restantes);
            cobradasRestantes[producto.Id] = restantes - cobradas;
            return cobradas;
        }

        foreach (var item in pedido.Items)
        {
            var esGenerico = item.Codigo.StartsWith("GENERIC-", StringComparison.OrdinalIgnoreCase);
            Producto? producto = null;
            if (!esGenerico)
            {
                producto = pedido.ProductosDelLocal.FirstOrDefault(p => p.Id == item.IdProducto);
                if (producto == null)
                    throw new ErrorNegocio($"El producto {item.Nombre} no existe.");
            }

            item.Cantidad = CantidadDeSector(item, producto);
            if (item.Cantidad == 0)
                throw new ErrorNegocio("La cantidad tiene que ser distinta de 0.");
            if (item.Cantidad < 0 && !pedido.PermitirCantidadesNegativas)
                throw new ErrorNegocio("No se permiten cantidades negativas en el carrito.");

            var talle = TalleDe(item, producto);
            var precioLibre = producto == null || producto.ProductoSector || producto.EsGenerico || item.PorKilo;
            var linea = ArmarLinea(item, producto, pedido, talle, totales.GetValueOrDefault(item.IdProducto), CobradasPara(item, producto, precioLibre));
            if (DescontarStock(producto, talle, item.Cantidad, pedido))
                resultado.StockEnConflicto = true;
            resultado.Lineas.Add(linea);
        }

        ServicioCombos.Aplicar(pedido, resultado.Lineas);
        resultado.Subtotal = resultado.Lineas.Sum(l => l.SubTotal);
        resultado.Total = resultado.Subtotal;
        return resultado;
    }

    /// <summary>Unidades por producto sin contar sector, genérico ni por-kilo (esos no tienen oferta).</summary>
    private static Dictionary<int, decimal> TotalesPorProducto(PedidoCobro pedido)
    {
        var totales = new Dictionary<int, decimal>();
        foreach (var item in pedido.Items)
        {
            if (item.IdProducto == 0 || item.PorKilo || item.Cantidad <= 0)
                continue;
            var producto = pedido.ProductosDelLocal.FirstOrDefault(p => p.Id == item.IdProducto);
            if (producto == null || producto.ProductoSector || producto.EsGenerico)
                continue;
            totales[producto.Id] = totales.GetValueOrDefault(producto.Id) + item.Cantidad;
        }
        return totales;
    }

    private static TalleProducto? TalleDe(ItemCarrito item, Producto? producto)
    {
        if (producto == null)
            return null;
        if (!producto.EsIndumentaria)
        {
            if (item.IdTalleProducto > 0)
                throw new ErrorNegocio($"«{producto.Nombre}» no es de indumentaria.");
            return null;
        }
        if (item.PorKilo || producto.PrecioPorKilo > 0)
            throw new ErrorNegocio($"«{producto.Nombre}» es de indumentaria y no se vende por kilo.");
        return ServicioTalles.Buscar(producto, item.IdTalleProducto)
            ?? throw new ErrorNegocio($"Elegí un talle para «{producto.Nombre}».");
    }

    private static LineaVenta ArmarLinea(ItemCarrito item, Producto? producto, PedidoCobro pedido, TalleProducto? talle, decimal cantidadParaOferta, decimal cobradas)
    {
        decimal? costo = producto?.Costo;
        var precioLibre = producto == null || producto.ProductoSector || producto.EsGenerico || item.PorKilo;
        var oferta = precioLibre || item.Cantidad < 0 ? null : ServicioOfertas.Aplicable(pedido, producto!.Id);
        var precioOferta = ServicioOfertas.PrecioUnitarioConOferta(oferta, producto?.Precio ?? 0, cantidadParaOferta > 0 ? cantidadParaOferta : item.Cantidad);
        var costoOferta = pedido.CobrarAlCosto ? ServicioOfertas.PrecioConOferta(oferta, costo ?? 0) : costo ?? 0;
        var precio = PrecioVenta.PrecioUnitario(
            precioOferta,
            costoOferta,
            pedido.DescuentoPorcentaje,
            pedido.CobrarAlCosto,
            precioLibre,
            item.PrecioUnitario);
        var sub = Redondear(precio * cobradas);
        var precioBase = PrecioBase(producto, precioLibre, pedido.CobrarAlCosto, item.PrecioUnitario);
        var conOferta = precioLibre || pedido.CobrarAlCosto ? sub : Redondear(precioOferta * cobradas);
        var nombreBase = talle != null
            ? producto!.Nombre
            : string.IsNullOrWhiteSpace(item.Nombre) ? producto?.Nombre ?? "Producto" : item.Nombre;

        return new LineaVenta
        {
            IdProducto = producto?.Id ?? 0,
            Codigo = item.Codigo,
            Nombre = ServicioTalles.NombreConTalle(nombreBase, talle?.Talle),
            Cantidad = item.Cantidad,
            Precio = precio,
            Costo = costo,
            SubTotal = sub,
            DescripcionOferta = ServicioOfertas.Descripcion(oferta),
            PrecioBase = precioBase,
            AhorroOferta = Redondear(precioBase * item.Cantidad) - conOferta,
            AhorroDescuento = conOferta - sub,
            IdTalleProducto = talle?.Id ?? 0,
            Talle = talle?.Talle ?? ""
        };
    }

    /// <summary>Precio unitario antes de ofertas y descuento: lista, costo si se cobra al costo, o el de caja si es libre.</summary>
    private static decimal PrecioBase(Producto? producto, bool precioLibre, bool alCosto, decimal precioEnCaja)
    {
        if (precioLibre) return Redondear(precioEnCaja);
        return Redondear(alCosto ? producto!.Costo : producto!.Precio);
    }

    private static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);

    /// <summary>Devuelve true si el stock rígido no alcanzaba y la venta entró igual (solo sin conexión).</summary>
    private static bool DescontarStock(Producto? producto, TalleProducto? talle, decimal cantidad, PedidoCobro pedido)
    {
        if (producto == null || producto.ProductoSector || producto.EsGenerico)
            return false;

        if (talle != null)
        {
            var disponible = ServicioTalles.Disponible(talle, pedido.ReservadoPorTalle);
            var faltanteTalle = cantidad > 0 && pedido.StockRigido && disponible - cantidad < 0;
            if (faltanteTalle && !pedido.DesdeSinConexion)
                throw new ErrorNegocio($"El talle {talle.Talle} de «{producto.Nombre}» no tiene stock suficiente.");
            talle.Cantidad = Math.Max(0, talle.Cantidad - cantidad);
            producto.Cantidad = Math.Max(0, producto.Cantidad - cantidad);
            return faltanteTalle;
        }

        var faltante = cantidad > 0 && pedido.StockRigido && ServicioPedidosTienda.Disponible(producto, pedido.Reservado) - cantidad < 0;
        if (faltante && !pedido.DesdeSinConexion)
            throw new ErrorNegocio($"El producto {producto.Nombre} no tiene stock suficiente.");

        producto.Cantidad -= cantidad;
        if (producto.Cantidad < 0)
            producto.Cantidad = 0;
        return faltante;
    }

    /// <summary>Sector sin venta por kilo real: siempre 1, o −1 si vino una devolución.</summary>
    public static decimal CantidadDeSector(ItemCarrito item, Producto? producto)
    {
        if (producto is not { ProductoSector: true }) return item.Cantidad;
        if (item.PorKilo && Balanza.EnListado(producto.PrecioPorKilo)) return item.Cantidad;
        return item.Cantidad < 0 ? -1 : 1;
    }
}
