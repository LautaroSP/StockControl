using Microsoft.EntityFrameworkCore;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Demo;

/// <summary>Corta lo que una demo no puede hacer: pagos, mails, push, ARCA, archivos y abono.</summary>
public class RechazoDemo
{
    private readonly RequestDelegate _next;

    public RechazoDemo(RequestDelegate next) => _next = next;

    public async Task Invoke(HttpContext http, SesionActual sesion, AppDbContext db)
    {
        if (sesion.IdLocal is int idLocal && Bloqueada(http.Request))
        {
            var demo = await db.Locales.AsNoTracking()
                .Where(l => l.IdLocal == idLocal)
                .Select(l => l.EsDemo)
                .FirstOrDefaultAsync();
            if (demo)
            {
                http.Response.StatusCode = StatusCodes.Status403Forbidden;
                await http.Response.WriteAsync("Eso no está disponible en la demo.");
                return;
            }
        }

        await _next(http);
    }

    public static bool Bloqueada(HttpRequest req)
    {
        var path = req.Path.Value ?? "";
        var metodo = req.Method;
        if (path.StartsWith("/mercadopago", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.StartsWith("/ventas/mercadopago", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.StartsWith("/usuarios", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.StartsWith("/avisos/push", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.StartsWith("/fiscal", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.StartsWith("/tienda/dominio", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.StartsWith("/configuracion/tienda", StringComparison.OrdinalIgnoreCase) && !HttpMethods.IsGet(metodo)) return true;
        if (path.Contains("/abono", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.Contains("/contratar", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.Contains("/arrepentimiento", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.Contains("/imagenes", StringComparison.OrdinalIgnoreCase) && !HttpMethods.IsGet(metodo)) return true;
        if (path.Contains("/logo", StringComparison.OrdinalIgnoreCase) && !HttpMethods.IsGet(metodo)) return true;
        if (path.Contains("/banner", StringComparison.OrdinalIgnoreCase) && !HttpMethods.IsGet(metodo)) return true;
        if (path.Contains("/plantillas", StringComparison.OrdinalIgnoreCase) && HttpMethods.IsPut(metodo)) return true;
        if (path.Contains("/catalogo/", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.Contains("/lista/", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.StartsWith("/auth/recuperar", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}
