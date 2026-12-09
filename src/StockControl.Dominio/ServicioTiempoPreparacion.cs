namespace StockControl.Dominio;

/// <summary>Estimado de preparación de la tienda. 0: no se muestra ni se precarga. El aviso por WhatsApp no se guarda en el pedido.</summary>
public static class ServicioTiempoPreparacion
{
    public const int Maximo = 999;

    public static void Asignar(Local local, int minutos)
    {
        if (minutos < 0 || minutos > Maximo)
            throw new ErrorNegocio("El tiempo de preparación es un entero de 0 a 999 minutos.");
        local.MinutosPreparacion = minutos;
    }

    /// <summary>Null si minutos ≤ 0. El texto aclara que es aproximado.</summary>
    public static string? TextoAviso(
        string nombreLocal,
        string nombreComprador,
        int numeroPedido,
        int minutos,
        string modalidad)
    {
        if (minutos <= 0) return null;
        var para = modalidad == ServicioEnvioTienda.Envio ? "enviar" : "retirar";
        return $"Hola {nombreComprador}, tu pedido N° {numeroPedido} de {nombreLocal} va a estar listo para {para} en aprox. {minutos} minutos.";
    }
}
