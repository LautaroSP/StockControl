namespace StockControl.Dominio;

public class CorteServicio
{
    public int Id { get; set; }
    public DateTimeOffset Inicio { get; set; }
    public DateTimeOffset Fin { get; set; }
    public string Descripcion { get; set; } = "";
    public DateTimeOffset Creado { get; set; }
}

public class DescuentoAbono
{
    public const string Pendiente = "pendiente";
    public const string Usado = "usado";

    public int Id { get; set; }
    public int IdLocal { get; set; }
    public int IdCorte { get; set; }
    public int Porcentaje { get; set; }
    public string Estado { get; set; } = Pendiente;
    public int? IdAbono { get; set; }
    public DateTimeOffset Creado { get; set; }
    public DateTimeOffset? UsadoEn { get; set; }
}
