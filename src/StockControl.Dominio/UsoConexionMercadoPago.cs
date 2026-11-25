namespace StockControl.Dominio;

public class UsoConexionMercadoPago
{
    public const string Cookie = "mp_uso";
    public const int Minutos = 15;

    public Guid Id { get; set; }
    public int IdLocal { get; set; }
    public int IdUsuario { get; set; }
    public DateTimeOffset Vence { get; set; }
    public DateTimeOffset? UsadoEn { get; set; }

    public static UsoConexionMercadoPago Nuevo(int idLocal, int idUsuario, DateTimeOffset ahora) =>
        new()
        {
            Id = Guid.NewGuid(),
            IdLocal = idLocal,
            IdUsuario = idUsuario,
            Vence = ahora.AddMinutes(Minutos)
        };

    public bool PuedeCanjear(Guid? idCookie, DateTimeOffset ahora) =>
        idCookie == Id && UsadoEn == null && ahora <= Vence;
}
