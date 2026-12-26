namespace StockControl.Dominio;

/// <summary>Copia de un local de ejemplo para probar sin cuenta. Vence a las 4 horas.</summary>
public static class ServicioDemo
{
    public const int HorasVigencia = 4;
    public const int MaximoPorIp = 1;
    public const int MaximoCopias = 80;
    public const string PrefijoUsuario = "demo-";
    public const string CuitEjemplo = "20401337679";

    public static DateTimeOffset Vence(DateTimeOffset ahora) => ahora.AddHours(HorasVigencia);

    public static void Marcar(Local local, DateTimeOffset ahora, string ip)
    {
        local.EsDemo = true;
        local.VenceDemo = Vence(ahora);
        local.IpDemo = ip.Length <= 45 ? ip : ip[..45];
        local.Activo = true;
        local.EstadoAbono = ServicioAbono.AlDia;
        local.Vence = ahora.AddYears(1);
        local.ConfiguracionGuardada = true;
        local.AparecerEnTiendas = false;
        local.ExentoGestion = true;
        local.ImporteGestion = 0;
    }

    public static bool EstaViva(Local local, DateTimeOffset ahora) =>
        local.EsDemo && local.Activo && local.VenceDemo is DateTimeOffset vence && vence > ahora;

    public static bool HayCupo(int activasGlobales, int activasDeIp, int maxGlobales, int maxPorIp) =>
        activasGlobales < maxGlobales && activasDeIp < maxPorIp;

    public static bool OperacionExternaBloqueada(Local local) => local.EsDemo;

    public static string Alias(int idLocal) => "demo-" + idLocal;

    public static string NombreUsuario(string sufijo) => PrefijoUsuario + sufijo;

    public static bool EsUsuarioDemo(string? nombreUsuario) =>
        nombreUsuario != null && nombreUsuario.StartsWith(PrefijoUsuario, StringComparison.Ordinal);
}
