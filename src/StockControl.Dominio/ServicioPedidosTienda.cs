using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace StockControl.Dominio;

public record DatosComprador(string? Nombre, string? Telefono, string? Email);

public record ItemPedidoTienda(int IdProducto, int Cantidad, int? IdTalleProducto = null);

/// <summary>Maximo tiene valor solo con stock rígido y si se pidió más de lo disponible.</summary>
public record LineaCotizada(int IdProducto, string Codigo, string Nombre, int Cantidad, decimal PrecioUnitario, decimal SubTotal, int? Maximo,
    decimal PrecioLista = 0, string Oferta = "", decimal Ahorro = 0, int? IdTalleProducto = null, string Talle = "");

public record CotizacionTienda(IReadOnlyList<LineaCotizada> Lineas, IReadOnlyList<int> NoDisponibles, decimal Total);

public record PedidoCreado(PedidoTienda Pedido, string Codigo);

public static class ServicioPedidosTienda
{
    public const string Nuevo = "nuevo";
    public const string Preparando = "preparando";
    public const string Listo = "listo";
    public const string Entregado = "entregado";
    public const string Cancelado = "cancelado";

    /// <summary>Estados que reservan stock: el pedido sigue abierto.</summary>
    public static readonly string[] Activos = [Nuevo, Preparando, Listo];

    private static readonly Dictionary<string, string[]> Transiciones = new()
    {
        [Nuevo] = [Preparando, Listo, Entregado, Cancelado],
        [Preparando] = [Listo, Entregado, Cancelado],
        [Listo] = [Entregado, Cancelado]
    };

    public const int MaximoLineas = 50;
    public const int MaximoCantidad = 99;
    public const int LargoMinimoNombre = 2;
    public const int LargoMaximoNombre = 80;
    public const int LargoMaximoEmail = 200;
    public const int LargoMaximoCodigo = 64;

    private static readonly Regex FormatoEmail = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    /// <summary>Precios de lista del servidor. Del cliente solo toma producto y cantidad.</summary>
    public static CotizacionTienda Cotizar(
        int idLocal,
        IReadOnlyList<ItemPedidoTienda> items,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyDictionary<int, decimal> reservado,
        bool stockRigido,
        IReadOnlyCollection<Oferta>? ofertas = null,
        DateOnly hoy = default,
        IReadOnlyDictionary<int, decimal>? reservadoPorTalle = null)
    {
        var lineas = new List<LineaCotizada>();
        var noDisponibles = new List<int>();
        var unificados = Unificar(items);
        // La oferta cuenta todas las unidades del producto, aunque sean de talles distintos.
        var totales = unificados.GroupBy(i => i.IdProducto).ToDictionary(g => g.Key, g => g.Sum(i => i.Cantidad));
        var cobradasRestantes = new Dictionary<int, decimal>();
        foreach (var item in unificados)
        {
            var producto = productos.FirstOrDefault(p => p.Id == item.IdProducto && EnTienda(p, idLocal));
            TalleProducto? talle = null;
            var disponible = 0m;
            if (producto != null && producto.EsIndumentaria)
            {
                talle = ServicioTalles.Buscar(producto, item.IdTalleProducto);
                if (talle != null)
                    disponible = ServicioTalles.Disponible(talle, reservadoPorTalle);
            }
            else if (producto != null && item.IdTalleProducto != null)
            {
                producto = null;
            }
            else if (producto != null)
            {
                disponible = Disponible(producto, reservado);
            }

            if (producto == null || (producto.EsIndumentaria && talle == null))
            {
                if (!noDisponibles.Contains(item.IdProducto))
                    noDisponibles.Add(item.IdProducto);
                continue;
            }
            var oferta = ServicioOfertas.AplicableEnTienda(ofertas ?? [], producto.Id, hoy);
            if (!cobradasRestantes.TryGetValue(producto.Id, out var restantes))
                restantes = ServicioOfertas.CantidadCobrada(oferta, totales.GetValueOrDefault(producto.Id));
            var cobradas = Math.Min((decimal)item.Cantidad, restantes);
            cobradasRestantes[producto.Id] = restantes - cobradas;
            lineas.Add(Cotizar(producto, talle, item.Cantidad, disponible, stockRigido, oferta, cobradas, totales.GetValueOrDefault(producto.Id)));
        }
        return new CotizacionTienda(lineas, noDisponibles, lineas.Sum(l => l.SubTotal));
    }

    /// <summary>Con Mercado Pago o transferencia congela la gestión y el vencimiento, y el pedido espera el pago.</summary>
    public static PedidoCreado Crear(
        Local local,
        DateTimeOffset ahora,
        int numero,
        DatosComprador datos,
        IReadOnlyList<ItemPedidoTienda> items,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyDictionary<int, decimal> reservado,
        bool stockRigido,
        string medioPago = ServicioPagoPedidoTienda.Coordinar,
        bool gestionVencida = false,
        DatosEnvio? envio = null,
        IReadOnlyCollection<Oferta>? ofertas = null,
        int? pedidoMinimoVisto = null,
        IReadOnlyDictionary<int, decimal>? reservadoPorTalle = null)
    {
        ExigirAbierta(local, ahora, gestionVencida);
        var pedido = new PedidoTienda
        {
            IdLocal = local.IdLocal,
            Numero = numero,
            Nombre = NormalizarNombre(datos.Nombre),
            Telefono = ServicioOrdenCompra.NormalizarTelefono(datos.Telefono),
            Email = NormalizarEmail(datos.Email),
            Creado = ahora
        };
        var cotizacion = Cotizar(local.IdLocal, items, productos, reservado, stockRigido, ofertas, DiaArgentina.Hoy(ahora), reservadoPorTalle);
        ExigirCompleta(cotizacion);
        pedido.Lineas.AddRange(cotizacion.Lineas.Select(l => ALinea(local.IdLocal, l)));
        pedido.Subtotal = cotizacion.Total;
        pedido.Total = cotizacion.Total;
        var avisoMinimo = ServicioPedidoMinimo.Aviso(local.PedidoMinimo, pedido.Subtotal, pedidoMinimoVisto);
        if (avisoMinimo != null)
            throw new PedidoMinimoInsuficiente(avisoMinimo.Mensaje, avisoMinimo.PedidoMinimo);
        if (medioPago == ServicioPagoPedidoTienda.MercadoPago)
            ConPagoPrevio(pedido, local, medioPago, ahora + ServicioPagoPedidoTienda.Plazo);
        else if (medioPago == ServicioPagoPedidoTienda.Transferencia)
            ConTransferencia(pedido, local, ahora);
        else if (medioPago == ServicioPagoPedidoTienda.Coordinar)
            ConCoordinar(pedido, local);
        else
            throw new ErrorNegocio("El medio de pago no es válido.");

        var entrega = envio ?? new DatosEnvio(ServicioEnvioTienda.Retiro, null, null, null, null);
        ServicioEnvioTienda.Aplicar(pedido, local, entrega.Modalidad, entrega.Direccion, entrega.Latitud, entrega.Longitud, entrega.KmRecorrido);
        pedido.Total += pedido.Envio;

        var codigo = GenerarCodigo();
        pedido.HashCodigo = HashDeCodigo(codigo);
        return new PedidoCreado(pedido, codigo);
    }

    public static void ExigirAbierta(Local local, DateTimeOffset ahora, bool gestionVencida = false)
    {
        if (ServicioTienda.Vista(local, ahora, gestionVencida) != ServicioTienda.VistaCatalogo)
            throw new ErrorNegocio("La tienda no está recibiendo pedidos en este momento.");
    }

    /// <summary>El comprador cancela solo un pedido nuevo y sin pagar. Cancelado deja de contar como reservado.</summary>
    public static void Cancelar(PedidoTienda pedido, DateTimeOffset ahora)
    {
        if (pedido.Estado == Cancelado)
            throw new ErrorNegocio("El pedido ya está cancelado.");
        if (pedido.EstadoPago == ServicioPagoPedidoTienda.Pagado)
            throw new ErrorNegocio("El pedido ya está pagado. Escribile al local para cancelarlo.");
        if (pedido.Estado != Nuevo)
            throw new ErrorNegocio("El pedido ya no se puede cancelar.");
        Anular(pedido, ahora);
    }

    public static bool PuedeCancelar(PedidoTienda pedido) =>
        pedido.Estado == Nuevo && pedido.EstadoPago != ServicioPagoPedidoTienda.Pagado;

    /// <summary>El local cancela mientras el pedido siga abierto. Pagado va con reembolso.</summary>
    public static void CancelarDelLocal(PedidoTienda pedido, DateTimeOffset ahora)
    {
        if (pedido.EstadoPago == ServicioPagoPedidoTienda.Pagado)
            throw new ErrorNegocio("El pedido está pagado: cancelalo con reembolso.");
        Anular(pedido, ahora);
    }

    internal static void Anular(PedidoTienda pedido, DateTimeOffset ahora)
    {
        CambiarEstado(pedido, Cancelado, ahora);
        pedido.Cancelado = ahora;
    }

    /// <summary>Preparando o Listo. Entregar y cancelar tienen su propio paso.</summary>
    public static void Avanzar(PedidoTienda pedido, string? estado, DateTimeOffset ahora)
    {
        if (estado is not (Preparando or Listo))
            throw new ErrorNegocio("Ese estado no existe.");
        ServicioPagoPedidoTienda.ExigirSinPagoPendiente(pedido);
        CambiarEstado(pedido, estado, ahora);
    }

    public static IReadOnlyList<string> Siguientes(string estado) =>
        Transiciones.TryGetValue(estado, out var siguientes) ? siguientes : [];

    public static bool EsActivo(string estado) => Activos.Contains(estado);

    internal static void CambiarEstado(PedidoTienda pedido, string estado, DateTimeOffset ahora)
    {
        if (!Siguientes(pedido.Estado).Contains(estado))
            throw new ErrorNegocio(pedido.Estado switch
            {
                Cancelado => "El pedido ya está cancelado.",
                Entregado => "El pedido ya se entregó.",
                _ => "El pedido no puede pasar a ese estado."
            });
        pedido.Estado = estado;
        pedido.Actualizado = ahora;
    }

    /// <summary>Unidades que los pedidos abiertos tienen apartadas, por producto.</summary>
    public static Dictionary<int, decimal> Reservado(IEnumerable<PedidoTienda> pedidos) =>
        pedidos.Where(p => EsActivo(p.Estado))
            .SelectMany(p => p.Lineas)
            .GroupBy(l => l.IdProducto)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Cantidad));

    /// <summary>Unidades apartadas por talle en los pedidos abiertos.</summary>
    public static Dictionary<int, decimal> ReservadoPorTalle(IEnumerable<PedidoTienda> pedidos) =>
        pedidos.Where(p => EsActivo(p.Estado))
            .SelectMany(p => p.Lineas)
            .Where(l => l.IdTalleProducto is > 0)
            .GroupBy(l => l.IdTalleProducto!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Cantidad));

    public static decimal Disponible(Producto producto, IReadOnlyDictionary<int, decimal> reservado) =>
        producto.Cantidad - reservado.GetValueOrDefault(producto.Id);

    /// <summary>Tras cancelar se liberó el stock. Para reabrir un pago a tiempo hace falta que alcance de nuevo.</summary>
    public static bool PuedeVolverAReservar(
        PedidoTienda pedido,
        IReadOnlyCollection<Producto> productos,
        IReadOnlyDictionary<int, decimal> reservado,
        IReadOnlyDictionary<int, decimal>? reservadoPorTalle,
        bool stockRigido)
    {
        if (!stockRigido) return true;
        foreach (var linea in pedido.Lineas)
        {
            var producto = productos.FirstOrDefault(p => p.Id == linea.IdProducto);
            if (producto == null) return false;
            if (linea.IdTalleProducto is int idTalle)
            {
                var talle = producto.Talles.FirstOrDefault(t => t.Id == idTalle);
                if (talle == null) return false;
                var libre = talle.Cantidad - (reservadoPorTalle?.GetValueOrDefault(idTalle) ?? 0);
                if (linea.Cantidad > libre) return false;
            }
            else if (linea.Cantidad > Disponible(producto, reservado))
                return false;
        }
        return true;
    }

    public static string GenerarCodigo() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string HashDeCodigo(string? codigo)
    {
        var valor = (codigo ?? "").Trim();
        if (valor.Length > LargoMaximoCodigo) valor = valor[..LargoMaximoCodigo];
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(valor)));
    }

    private static bool EnTienda(Producto producto, int idLocal) =>
        producto.IdLocal == idLocal && producto.Publicado && ServicioCatalogoTienda.PuedePublicar(producto);

    private static List<ItemPedidoTienda> Unificar(IReadOnlyList<ItemPedidoTienda> items)
    {
        if (items.Count == 0)
            throw new ErrorNegocio("El carrito está vacío.");
        var lineas = items.GroupBy(i => (i.IdProducto, i.IdTalleProducto))
            .Select(g => new ItemPedidoTienda(g.Key.IdProducto, g.Sum(i => i.Cantidad), g.Key.IdTalleProducto))
            .ToList();
        if (lineas.Count > MaximoLineas)
            throw new ErrorNegocio($"Un pedido admite hasta {MaximoLineas} productos distintos.");
        return lineas;
    }

    private static LineaCotizada Cotizar(Producto producto, TalleProducto? talle, int cantidad, decimal disponibleDecimal, bool stockRigido, Oferta? oferta, decimal cobradas, int unidadesDelProducto)
    {
        if (cantidad < 1 || cantidad > MaximoCantidad)
            throw new ErrorNegocio($"La cantidad de «{producto.Nombre}» tiene que estar entre 1 y {MaximoCantidad}.");
        var disponible = Math.Max(0, (int)Math.Floor(disponibleDecimal));
        int? maximo = stockRigido && cantidad > disponible ? disponible : null;
        var totalUnidades = unidadesDelProducto;
        var unitario = ServicioOfertas.PrecioUnitarioConOferta(oferta, producto.Precio, totalUnidades);
        var subTotal = Math.Round(unitario * cobradas, 2, MidpointRounding.AwayFromZero);
        var ahorro = Math.Max(0, Math.Round(producto.Precio * cantidad, 2, MidpointRounding.AwayFromZero) - subTotal);
        var nombreOferta = ahorro > 0 ? ServicioOfertas.Descripcion(oferta) : "";
        return new LineaCotizada(producto.Id, producto.Codigo, producto.Nombre, cantidad, unitario, subTotal, maximo, producto.Precio, nombreOferta, ahorro,
            talle?.Id, talle?.Talle ?? "");
    }

    private static void ConTransferencia(PedidoTienda pedido, Local local, DateTimeOffset ahora)
    {
        if (!ServicioTransferenciaTienda.Acepta(local))
            throw new ErrorNegocio("Este local no recibe transferencias.");
        ConPagoPrevio(pedido, local, ServicioPagoPedidoTienda.Transferencia, ServicioTransferenciaTienda.VencePago(local, ahora));
    }

    /// <summary>Pago al retirar: congela la gestión igual que MP/transferencia. Si no va a cargo del comprador, el local la debe al entregar.</summary>
    private static void ConCoordinar(PedidoTienda pedido, Local local)
    {
        var desglose = ServicioGestionTienda.Desglose(local, pedido.Subtotal);
        pedido.MedioPago = ServicioPagoPedidoTienda.Coordinar;
        pedido.Gestion = desglose.Gestion;
        pedido.GestionACargoComprador = desglose.ACargoComprador;
        pedido.Total = desglose.Total;
    }

    private static void ConPagoPrevio(PedidoTienda pedido, Local local, string medio, DateTimeOffset? vencePago)
    {
        var desglose = ServicioGestionTienda.Desglose(local, pedido.Subtotal);
        pedido.MedioPago = medio;
        pedido.EstadoPago = ServicioPagoPedidoTienda.Pendiente;
        pedido.VencePago = vencePago;
        pedido.Gestion = desglose.Gestion;
        pedido.GestionACargoComprador = desglose.ACargoComprador;
        pedido.Total = desglose.Total;
    }

    private static void ExigirCompleta(CotizacionTienda cotizacion)
    {
        if (cotizacion.NoDisponibles.Count > 0)
            throw new ErrorNegocio("Un producto del carrito ya no está disponible en la tienda.");
        var sinStock = cotizacion.Lineas.FirstOrDefault(l => l.Maximo != null);
        if (sinStock != null)
        {
            var nombre = ServicioTalles.NombreConTalle(sinStock.Nombre, sinStock.Talle);
            throw new ErrorNegocio(sinStock.Maximo == 0
                ? $"«{nombre}» no tiene stock."
                : $"De «{nombre}» quedan {sinStock.Maximo}.");
        }
    }

    private static LineaPedidoTienda ALinea(int idLocal, LineaCotizada linea) => new()
    {
        IdLocal = idLocal,
        IdProducto = linea.IdProducto,
        Codigo = linea.Codigo,
        Nombre = linea.Nombre,
        Cantidad = linea.Cantidad,
        PrecioUnitario = linea.PrecioUnitario,
        SubTotal = linea.SubTotal,
        PrecioLista = linea.PrecioLista,
        Oferta = linea.Oferta.Length == 0 ? null : linea.Oferta,
        Ahorro = linea.Ahorro,
        IdTalleProducto = linea.IdTalleProducto,
        Talle = linea.Talle ?? ""
    };

    private static string NormalizarNombre(string? nombre)
    {
        var valor = (nombre ?? "").Trim();
        if (valor.Length < LargoMinimoNombre || valor.Length > LargoMaximoNombre)
            throw new ErrorNegocio($"El nombre tiene que tener entre {LargoMinimoNombre} y {LargoMaximoNombre} caracteres.");
        return valor;
    }

    private static string NormalizarEmail(string? email)
    {
        var valor = (email ?? "").Trim();
        if (valor.Length > LargoMaximoEmail || !FormatoEmail.IsMatch(valor))
            throw new ErrorNegocio("El mail no es válido.");
        return valor;
    }
}
