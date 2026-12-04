namespace StockControl.Dominio;

public class CambioPrecio
{
    public int Id { get; set; }
    public int IdPlan { get; set; }
    public decimal PrecioMesAntes { get; set; }
    public decimal PrecioMes { get; set; }
    public decimal PrecioDespuesAntes { get; set; }
    public decimal PrecioDespues { get; set; }
    public DateTimeOffset Fecha { get; set; }
}

public class PrecioPactado
{
    public int Id { get; set; }
    public int IdLocal { get; set; }
    public int IdCambio { get; set; }
    public int IdPlan { get; set; }
    public decimal Importe { get; set; }
    public DateTimeOffset HastaVence { get; set; }
}

public class LecturaCambioPrecio
{
    public int Id { get; set; }
    public int IdCambio { get; set; }
    public int IdUsuario { get; set; }
    public int IdLocal { get; set; }
    public DateTimeOffset Fecha { get; set; }
}
