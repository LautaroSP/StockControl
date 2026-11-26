using System.Globalization;

namespace StockControl.Dominio;

public record AvisoPedidoMinimo(string Mensaje, int PedidoMinimo);

public class PedidoMinimoInsuficiente : ErrorNegocio
{
    public int PedidoMinimo { get; }

    public PedidoMinimoInsuficiente(string mensaje, int pedidoMinimo) : base(mensaje)
    {
        PedidoMinimo = pedidoMinimo;
    }
}

/// <summary>Mínimo del pedido online. Se compara con el subtotal de productos: el envío y la gestión no entran.</summary>
public static class ServicioPedidoMinimo
{
    public const int Maximo = 1_000_000;
    private static readonly CultureInfo Ar = new("es-AR");

    public static void Asignar(Local local, decimal importe)
    {
        if (importe != decimal.Truncate(importe) || importe < 0 || importe > Maximo)
            throw new ErrorNegocio("El pedido mínimo es un importe entero de 0 a 1.000.000.");
        local.PedidoMinimo = (int)importe;
    }

    /// <summary>Cuánto falta. 0 si no hay mínimo o el subtotal ya alcanza.</summary>
    public static decimal Falta(int minimo, decimal subtotal)
    {
        if (minimo <= 0) return 0;
        var falta = minimo - subtotal;
        return falta > 0 ? falta : 0;
    }

    /// <summary>Null si alcanza. El visto solo arma el mensaje: el mínimo que decide es el del local.</summary>
    public static AvisoPedidoMinimo? Aviso(int minimo, decimal subtotal, int? visto)
    {
        var falta = Falta(minimo, subtotal);
        if (falta <= 0) return null;
        var cambio = visto is int anterior && anterior != minimo;
        var mensaje = cambio
            ? $"El pedido mínimo cambió. Ahora es $ {minimo.ToString("N0", Ar)}."
            : $"Te faltan $ {falta.ToString("N2", Ar)} para el pedido mínimo.";
        return new AvisoPedidoMinimo(mensaje, minimo);
    }
}
