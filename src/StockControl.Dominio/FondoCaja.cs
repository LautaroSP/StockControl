namespace StockControl.Dominio;

/// <summary>Registro de apertura de un puesto de caja con el dinero inicial por medio de pago.</summary>
public class AperturaCaja
{
    public int Id { get; set; }
    public int IdLocal { get; set; }
    public int NroCaja { get; set; }
    public int? IdUsuario { get; set; }
    public string NombreUsuario { get; set; } = "";
    public DateTimeOffset Fecha { get; set; } = DateTimeOffset.UtcNow;
    /// <summary>Null mientras el turno está abierto; al cerrar se vincula al IdCierre.</summary>
    public int? IdCierre { get; set; }
}

/// <summary>Monto declarado por medio de pago al abrir o al cerrar una caja. No altera ventas ni ganancias.</summary>
public class FondoCajaLinea
{
    public int Id { get; set; }
    public int IdLocal { get; set; }
    /// <summary>apertura o cierre.</summary>
    public string Tipo { get; set; } = ServicioFondoCaja.Apertura;
    public int? IdAperturaCaja { get; set; }
    public int? IdCierre { get; set; }
    public int NroCaja { get; set; }
    public int IdMetodoPago { get; set; }
    public string DescripcionMetodoPago { get; set; } = "";
    public decimal Importe { get; set; }
}

public static class ServicioFondoCaja
{
    public const string Apertura = "apertura";
    public const string Cierre = "cierre";

    public static List<(int IdMetodoPago, string Descripcion, decimal Importe)> Validar(
        IEnumerable<(int IdMetodoPago, string Descripcion, decimal Importe)> lineas)
    {
        var resultado = new List<(int IdMetodoPago, string Descripcion, decimal Importe)>();
        var vistos = new HashSet<int>();
        foreach (var l in lineas)
        {
            if (l.IdMetodoPago <= 0)
                throw new ErrorNegocio("Elegí un medio de pago válido.");
            if (l.Importe < 0)
                throw new ErrorNegocio("El importe no puede ser negativo.");
            if (!vistos.Add(l.IdMetodoPago))
                throw new ErrorNegocio("No repitas el mismo medio de pago.");
            resultado.Add((l.IdMetodoPago, l.Descripcion.Trim(), Math.Round(l.Importe, 2, MidpointRounding.AwayFromZero)));
        }
        return resultado;
    }

    public static (AperturaCaja Apertura, List<FondoCajaLinea> Lineas) CrearApertura(
        int idLocal,
        int nroCaja,
        int? idUsuario,
        string nombreUsuario,
        DateTimeOffset ahora,
        IEnumerable<(int IdMetodoPago, string Descripcion, decimal Importe)> lineas)
    {
        var validadas = Validar(lineas);
        var apertura = new AperturaCaja
        {
            IdLocal = idLocal,
            NroCaja = nroCaja,
            IdUsuario = idUsuario,
            NombreUsuario = nombreUsuario,
            Fecha = ahora
        };
        var items = validadas.Select(l => new FondoCajaLinea
        {
            IdLocal = idLocal,
            Tipo = Apertura,
            NroCaja = nroCaja,
            IdMetodoPago = l.IdMetodoPago,
            DescripcionMetodoPago = l.Descripcion,
            Importe = l.Importe
        }).ToList();
        return (apertura, items);
    }

    public static List<FondoCajaLinea> CrearCierre(
        int idLocal,
        int idCierre,
        int nroCaja,
        IEnumerable<(int IdMetodoPago, string Descripcion, decimal Importe)> lineas) =>
        Validar(lineas).Select(l => new FondoCajaLinea
        {
            IdLocal = idLocal,
            Tipo = Cierre,
            IdCierre = idCierre,
            NroCaja = nroCaja,
            IdMetodoPago = l.IdMetodoPago,
            DescripcionMetodoPago = l.Descripcion,
            Importe = l.Importe
        }).ToList();
}
