namespace StockControl.Dominio;

public class PlanAbono
{
    public const string Mensual = "mensual";
    public const string Anual = "anual";
    public const string Promo = "promo";

    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Tipo { get; set; } = Mensual;
    public decimal PrecioMes { get; set; }
    public decimal PrecioDespues { get; set; }
    public int Meses { get; set; } = 1;
    public bool Activo { get; set; } = true;
    public int Orden { get; set; }
}

public sealed record VistaPlan(
    int Id,
    string Nombre,
    string Tipo,
    decimal PrecioMes,
    decimal PrecioDespues,
    int Meses,
    decimal Importe,
    string Bajada,
    bool Activo);

public sealed record OpcionPlan(int Id, string Nombre, string Tipo, decimal Precio, int Meses, string Bajada, bool PorMes);
