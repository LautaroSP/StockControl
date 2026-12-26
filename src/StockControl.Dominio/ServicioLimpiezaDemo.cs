namespace StockControl.Dominio;

/// <summary>Vence y decide qué copia demo se puede borrar. Nunca un local real.</summary>
public static class ServicioLimpiezaDemo
{
    public static void Vencer(Local local, Usuario usuario, DateTimeOffset ahora)
    {
        if (!local.EsDemo) return;
        local.Activo = false;
        if (local.VenceDemo == null || local.VenceDemo > ahora)
            local.VenceDemo = ahora;
        ServicioUsuarios.Desactivar(usuario);
    }

    public static bool SePuedeBorrar(Local local, DateTimeOffset ahora) =>
        local.EsDemo && (!local.Activo || local.VenceDemo is not DateTimeOffset vence || vence <= ahora);
}
