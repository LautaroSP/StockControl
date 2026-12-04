namespace StockControl.Dominio;

public record ConstanciaAbono(
    int Id,
    string Titular,
    string Identificacion,
    string NombreLocal,
    string Plan,
    decimal Importe,
    decimal Descuento,
    DateTimeOffset? Fecha,
    string IdPagoMp,
    string Origen);

public static class ServicioConstanciaAbono
{
    public const string Titular = "Lautaro Parandelli";
    public const string Identificacion = "23-40133767-9";

    public static ConstanciaAbono Armar(Abono abono, Local local, PlanAbono? plan)
    {
        if (abono.IdLocal != local.IdLocal)
            throw new ErrorNegocio("Ese pago es de otro local.");
        if (abono.Estado is not (Abono.Aprobado or Abono.Reembolsado))
            throw new ErrorNegocio("Ese pago no tiene constancia.");
        return new ConstanciaAbono(
            abono.Id,
            Titular,
            Identificacion,
            local.Nombre,
            plan?.Nombre ?? (abono.Meses >= 12 ? "Anual" : "Mensual"),
            abono.Importe,
            abono.Descuento,
            abono.FechaAcreditacion ?? abono.FechaCreacion,
            abono.IdPagoMp ?? "",
            abono.Origen);
    }
}
