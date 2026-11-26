namespace StockControl.Dominio;

public static class ConfiguracionInicial
{
    public static bool Pendiente(Local local) => !local.ConfiguracionGuardada;

    public static void Marcar(Local local) => local.ConfiguracionGuardada = true;
}
