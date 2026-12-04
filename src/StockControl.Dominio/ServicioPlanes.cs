using System.Globalization;

namespace StockControl.Dominio;

public static class ServicioPlanes
{
    public const decimal PrecioLanzamiento = 15_000m;
    public const decimal PrecioLista = 20_000m;
    public const int MesesLanzamiento = 3;
    public const int MesesAnual = 12;

    public static decimal Importe(PlanAbono plan, int mesesYaCobrados)
    {
        if (plan.Tipo == PlanAbono.Anual)
            return plan.PrecioMes * (plan.Meses < 1 ? 1 : plan.Meses);
        if (plan.PrecioDespues > 0 && plan.Meses > 0 && mesesYaCobrados >= plan.Meses)
            return plan.PrecioDespues;
        return plan.PrecioMes;
    }

    public static int MesesQueSuma(PlanAbono plan) =>
        plan.Tipo == PlanAbono.Anual ? (plan.Meses < 1 ? 1 : plan.Meses) : 1;

    public static bool SeOfrece(PlanAbono plan, int mesesYaCobrados)
    {
        if (!plan.Activo) return false;
        if (plan.Tipo != PlanAbono.Promo) return true;
        return mesesYaCobrados < plan.Meses;
    }

    public static bool PrecioIntroductorio(PlanAbono plan, int mesesYaCobrados) =>
        plan.Tipo != PlanAbono.Anual
        && plan.PrecioDespues > plan.PrecioMes
        && plan.Meses > 0
        && mesesYaCobrados < plan.Meses;

    /// <summary>El débito quedó en el precio de lanzamiento y este cobro fue el último a ese importe.</summary>
    public static bool CortarDebito(PlanAbono plan, int mesesYaIncluyendoEste, decimal importeCobrado) =>
        plan.Tipo == PlanAbono.Mensual
        && plan.PrecioDespues > plan.PrecioMes
        && plan.Meses > 0
        && importeCobrado == plan.PrecioMes
        && mesesYaIncluyendoEste >= plan.Meses;

    public static int MesesCobrados(IEnumerable<Abono> abonos, PlanAbono plan)
    {
        var aprobados = abonos.Where(a => a.Estado == Abono.Aprobado
            && a.Origen is not (Abono.OrigenGestion or Abono.OrigenGestionAdmin));
        if (plan.Tipo == PlanAbono.Promo)
            return aprobados.Count(a => a.IdPlan == plan.Id);
        if (plan.Tipo == PlanAbono.Mensual)
            return aprobados.Count(a => a.IdPlan == plan.Id || (a.IdPlan == null && a.Meses < 2));
        return 0;
    }

    public static PlanAbono Elegir(IReadOnlyList<PlanAbono> planes, int idPlan)
    {
        var activos = planes.Where(p => p.Activo).ToList();
        var elegido = idPlan > 0
            ? activos.FirstOrDefault(p => p.Id == idPlan)
            : activos.FirstOrDefault(p => p.Tipo == PlanAbono.Mensual);
        if (elegido == null)
            throw new ErrorNegocio(idPlan > 0 ? "Ese plan no está disponible." : "No hay un plan mensual.");
        return elegido;
    }

    public static decimal PrecioDeLista(IEnumerable<PlanAbono> planes)
    {
        var mensual = planes.FirstOrDefault(p => p.Tipo == PlanAbono.Mensual);
        if (mensual == null) return ServicioAbono.PrecioMensual;
        return mensual.PrecioDespues > 0 ? mensual.PrecioDespues : mensual.PrecioMes;
    }

    public static VistaPlan Vista(PlanAbono plan) => new(
        plan.Id,
        plan.Nombre,
        plan.Tipo,
        plan.PrecioMes,
        plan.PrecioDespues,
        plan.Meses,
        plan.Tipo == PlanAbono.Anual ? plan.PrecioMes * (plan.Meses < 1 ? 1 : plan.Meses) : plan.PrecioMes,
        Bajada(plan),
        plan.Activo);

    public static OpcionPlan Opcion(PlanAbono plan, int mesesYaCobrados) => new(
        plan.Id,
        plan.Nombre,
        plan.Tipo,
        Importe(plan, mesesYaCobrados),
        MesesQueSuma(plan),
        BajadaCobro(plan, mesesYaCobrados),
        plan.Tipo != PlanAbono.Anual);

    public static string Bajada(PlanAbono plan)
    {
        if (plan.Tipo == PlanAbono.Anual)
            return $"{Pesos(plan.PrecioMes * (plan.Meses < 1 ? 1 : plan.Meses))} por el año, un solo pago. No se renueva solo.";
        if (plan.PrecioDespues > 0 && plan.PrecioDespues != plan.PrecioMes && plan.Meses > 0)
            return $"Los primeros {plan.Meses} {Mes(plan.Meses)}. Después, {Pesos(plan.PrecioDespues)} por mes.";
        if (plan.Tipo == PlanAbono.Promo)
            return $"Durante {plan.Meses} {Mes(plan.Meses)}.";
        return "Por mes, por local. Se puede dejar el débito automático.";
    }

    public static string BajadaCobro(PlanAbono plan, int mesesYaCobrados)
    {
        if (plan.Tipo == PlanAbono.Anual)
            return Bajada(plan);
        if (plan.PrecioDespues > 0 && plan.Meses > 0 && mesesYaCobrados >= plan.Meses)
            return "A partir de ahora, este precio por mes.";
        if (plan.PrecioDespues > 0 && plan.PrecioDespues != plan.PrecioMes && plan.Meses > mesesYaCobrados)
        {
            var quedan = plan.Meses - mesesYaCobrados;
            return $"Te quedan {quedan} {Mes(quedan)} a este precio. Después, {Pesos(plan.PrecioDespues)}.";
        }
        return Bajada(plan);
    }

    public static void Validar(PlanAbono plan)
    {
        var nombre = plan.Nombre.Trim();
        if (nombre.Length < 2 || nombre.Length > 40)
            throw new ErrorNegocio("El nombre del plan tiene que tener entre 2 y 40 caracteres.");
        if (plan.Tipo is not (PlanAbono.Mensual or PlanAbono.Anual or PlanAbono.Promo))
            throw new ErrorNegocio("El tipo de plan no es válido.");
        if (plan.PrecioMes <= 0 || plan.PrecioMes > 10_000_000)
            throw new ErrorNegocio("El precio por mes no es válido.");
        if (plan.PrecioDespues < 0 || plan.PrecioDespues > 10_000_000)
            throw new ErrorNegocio("El precio de después no es válido.");
        if (plan.Meses < 1 || plan.Meses > 36)
            throw new ErrorNegocio("Los meses tienen que estar entre 1 y 36.");
        if (plan.Tipo == PlanAbono.Mensual && !plan.Activo)
            throw new ErrorNegocio("El plan mensual queda siempre publicado.");
        plan.Nombre = nombre;
        if (plan.Tipo == PlanAbono.Anual)
            plan.PrecioDespues = 0;
    }

    public static string Pesos(decimal valor)
    {
        var entero = decimal.ToInt64(decimal.Truncate(valor < 0 ? -valor : valor));
        var texto = entero.ToString(CultureInfo.InvariantCulture);
        var grupos = new List<string>();
        for (var i = texto.Length; i > 0; i -= 3)
        {
            var desde = Math.Max(0, i - 3);
            grupos.Add(texto[desde..i]);
        }
        grupos.Reverse();
        return $"{(valor < 0 ? "-" : "")}$ {string.Join(".", grupos)}";
    }

    private static string Mes(int meses) => meses == 1 ? "mes" : "meses";
}
