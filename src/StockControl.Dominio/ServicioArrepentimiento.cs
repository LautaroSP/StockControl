using System.Security.Cryptography;

namespace StockControl.Dominio;

public static class ServicioArrepentimiento
{
    public const int DiasPlazo = 10;

    public static Arrepentimiento Nuevo(string nombre, string correo, string local, string mensaje, DateTimeOffset ahora, Abono? pago = null) =>
        Armar(null, nombre, correo, local, mensaje, ahora, pago, null);

    public static Arrepentimiento DeLaTienda(
        int idLocal,
        string nombreLocal,
        PedidoTienda pedido,
        string nombre,
        string correo,
        string mensaje,
        DateTimeOffset ahora)
    {
        if (pedido.IdLocal != idLocal)
            throw new ErrorNegocio("No encontramos ese pedido en esta tienda.");
        if (pedido.Estado == ServicioPedidosTienda.Cancelado)
            throw new ErrorNegocio("Ese pedido ya está cancelado.");
        var mail = correo.Trim().ToLowerInvariant();
        if (!string.Equals(pedido.Email, mail, StringComparison.OrdinalIgnoreCase))
            throw new ErrorNegocio("El mail no coincide con el del pedido.");
        return Armar(idLocal, nombre, correo, nombreLocal, mensaje, ahora, null, pedido);
    }

    public static Abono? PagoAsociado(IEnumerable<Abono> abonos)
    {
        return abonos
            .Where(a => a.Estado == Abono.Aprobado
                && a.Origen is Abono.OrigenMp or Abono.OrigenDebito
                && !string.IsNullOrEmpty(a.IdPagoMp))
            .OrderByDescending(a => a.FechaAcreditacion ?? a.FechaCreacion)
            .ThenByDescending(a => a.Id)
            .FirstOrDefault();
    }

    public static void Reintegrar(Arrepentimiento tramite, string? nota, bool aMano, DateTimeOffset ahora, string quien)
    {
        ExigirPendiente(tramite);
        var texto = (nota ?? "").Trim();
        if (aMano && texto.Length == 0)
            throw new ErrorNegocio("Para reintegrar a mano hace falta una nota.");
        if (texto.Length > 500)
            throw new ErrorNegocio("La nota es demasiado larga.");
        tramite.Estado = Arrepentimiento.Reintegrado;
        tramite.Nota = texto;
        tramite.Resuelto = ahora;
        tramite.ResueltoPor = quien.Trim();
    }

    public static void Rechazar(Arrepentimiento tramite, string motivo, DateTimeOffset ahora, string quien)
    {
        ExigirPendiente(tramite);
        var texto = (motivo ?? "").Trim();
        if (texto.Length < 5 || texto.Length > 500)
            throw new ErrorNegocio("El motivo tiene que tener entre 5 y 500 caracteres.");
        tramite.Estado = Arrepentimiento.Rechazado;
        tramite.Motivo = texto;
        tramite.Resuelto = ahora;
        tramite.ResueltoPor = quien.Trim();
    }

    public static int? DiasRestantes(Arrepentimiento tramite, DateTimeOffset ahora)
    {
        if (tramite.DentroDePlazo != true) return null;
        var limite = tramite.Creado.AddDays(DiasPlazo);
        var dias = (int)Math.Ceiling((limite - ahora).TotalDays);
        return Math.Max(0, dias);
    }

    private static void ExigirPendiente(Arrepentimiento tramite)
    {
        if (tramite.Estado != Arrepentimiento.Pendiente)
            throw new ErrorNegocio("Ese trámite ya está resuelto.");
    }

    private static Arrepentimiento Armar(
        int? idLocal,
        string nombre,
        string correo,
        string local,
        string mensaje,
        DateTimeOffset ahora,
        Abono? pago,
        PedidoTienda? pedido)
    {
        var limpio = nombre.Trim();
        var mail = correo.Trim().ToLowerInvariant();
        var lugar = local.Trim();
        var texto = mensaje.Trim();
        if (limpio.Length == 0 || mail.Length == 0)
            throw new ErrorNegocio("Completá nombre y mail.");
        if (limpio.Length > 120 || mail.Length > 200 || lugar.Length > 200 || texto.Length > 2000)
            throw new ErrorNegocio("El pedido es demasiado largo.");
        if (!ServicioRegistro.EsMail(mail))
            throw new ErrorNegocio("El mail no es válido.");

        bool? dentro = null;
        if (pago?.FechaAcreditacion is { } acreditado)
            dentro = ahora <= acreditado.AddDays(DiasPlazo);
        else if (pedido != null)
        {
            var inicio = pedido.Entregado ?? pedido.Creado;
            dentro = ahora <= inicio.AddDays(DiasPlazo);
        }

        return new Arrepentimiento
        {
            Codigo = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)),
            Nombre = limpio,
            Correo = mail,
            Local = lugar,
            Mensaje = texto,
            Estado = Arrepentimiento.Pendiente,
            Creado = ahora,
            IdLocal = idLocal,
            IdAbono = pago?.Id,
            IdPedidoTienda = pedido?.Id,
            DentroDePlazo = dentro
        };
    }
}
