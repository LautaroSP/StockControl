using Microsoft.EntityFrameworkCore;
using StockControl.Api.Contratos;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Tienda;

/// <summary>Claves del producto para la ficha de la tienda: las carga el dueño o el socio, aparte del alta.</summary>
public static class EndpointsClavesProducto
{
    public static void MapClavesProducto(this WebApplication app)
    {
        app.MapGet("/productos/{id:int}/claves", Leer).RequireAuthorization().RequireRateLimiting("api");
        app.MapPut("/productos/{id:int}/claves", Guardar).RequireAuthorization().RequireRateLimiting("api");
    }

    private static async Task<IResult> Leer(int id, AppDbContext db, SesionActual sesion)
    {
        if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
        if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
        var producto = await db.Productos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (producto == null) return Results.NotFound();
        return Results.Ok(new { claves = ServicioClavesProducto.Leer(producto) });
    }

    private static async Task<IResult> Guardar(int id, ClavesProductoPedido pedido, AppDbContext db, SesionActual sesion)
    {
        if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
        if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
        var producto = await db.Productos.FirstOrDefaultAsync(p => p.Id == id);
        if (producto == null) return Results.NotFound();
        try
        {
            ServicioClavesProducto.Asignar(producto, pedido.Claves);
        }
        catch (ErrorNegocio ex)
        {
            return Results.BadRequest(ex.Message);
        }
        await db.SaveChangesAsync();
        return Results.Ok(new { claves = ServicioClavesProducto.Leer(producto) });
    }
}
