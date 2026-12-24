using Microsoft.EntityFrameworkCore;
using StockControl.Api.Contratos;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Tienda;

/// <summary>Texto de la gestión por pedido: lo edita el admin y lo leen las páginas públicas.</summary>
public static class EndpointsTextoGestion
{
    public static void MapTextoGestion(this WebApplication app)
    {
        app.MapGet("/textos/gestion", Leer).RequireRateLimiting("api");
        app.MapPut("/admin/textos/gestion", Guardar).RequireAuthorization().RequireRateLimiting("api");
    }

    private static async Task<IResult> Leer(AppDbContext db) =>
        Results.Ok(new { texto = ServicioTextoGestion.Mostrar(await LocalesTienda.AjustePublico(db, Ajuste.TextoGestion)) });

    private static async Task<IResult> Guardar(TextoGestionPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config)
    {
        if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
        try
        {
            ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
            var texto = ServicioTextoGestion.Validar(pedido.Texto);
            var ajuste = await db.Ajustes.FirstOrDefaultAsync(a => a.Clave == Ajuste.TextoGestion);
            if (ajuste == null) db.Ajustes.Add(new Ajuste { Clave = Ajuste.TextoGestion, Valor = texto });
            else ajuste.Valor = texto;
            await db.SaveChangesAsync();
            return Results.Ok(new { texto });
        }
        catch (ErrorNegocio ex)
        {
            return Results.BadRequest(ex.Message);
        }
    }
}
