using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StockControl.Api.Auth;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Demo;

public static class EndpointsDemo
{
    public static void MapDemo(this WebApplication app)
    {
        app.MapPost("/demo/entrar", Entrar).RequireRateLimiting("demo");
        app.MapPost("/demo/salir", Salir).RequireAuthorization().RequireRateLimiting("api");
    }

    static async Task<IResult> Entrar(HttpContext http, AppDbContext db, AlcanceDatos alcance, PasswordHasher<Usuario> hasher, JwtServicio jwt, IConfiguration config)
    {
        var ahora = DateTimeOffset.UtcNow;
        var ip = http.Connection.RemoteIpAddress?.ToString() ?? "";
        var maxIp = config.GetValue("Demo:MaximoPorIp", ServicioDemo.MaximoPorIp);
        var maxCopias = config.GetValue("Demo:MaximoCopias", ServicioDemo.MaximoCopias);
        alcance.AbrirTodo();
        var vivas = db.Locales.Where(l => l.EsDemo && l.Activo && l.VenceDemo != null && l.VenceDemo > ahora);
        var globales = await vivas.CountAsync();
        var deIp = await vivas.CountAsync(l => l.IpDemo == ip);
        if (!ServicioDemo.HayCupo(globales, deIp, maxCopias, maxIp))
            return Results.Content("Intentá más tarde.", "text/plain; charset=utf-8", statusCode: StatusCodes.Status429TooManyRequests);

        await using var tx = await db.Database.BeginTransactionAsync();
        var clave = hasher.HashPassword(new Usuario(), Guid.NewGuid().ToString("N"));
        var (dueno, local) = await SembrarDemo.Crear(db, ahora, ip, clave);
        await tx.CommitAsync();

        var token = jwt.Emitir(dueno, local.IdLocal, 1, local.VenceDemo?.UtcDateTime, demo: true);
        return Results.Ok(new
        {
            token,
            rol = dueno.Rol,
            nombre = dueno.Nombre,
            idLocal = local.IdLocal,
            nombreLocal = local.Nombre,
            nroCaja = 1,
            configuracionGuardada = true,
            aliasTienda = local.AliasTienda,
            demo = true,
            vence = local.VenceDemo,
            terminosVigentes = true
        });
    }

    static async Task<IResult> Salir(AppDbContext db, SesionActual sesion, AlcanceDatos alcance)
    {
        if (sesion.IdLocal is not int idLocal || sesion.IdUsuario is not int idUsuario)
            return Results.BadRequest("Elegí un local.");
        alcance.AbrirTodo();
        var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == idLocal);
        var usuario = await db.Usuarios.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == idUsuario);
        if (local == null || usuario == null || !local.EsDemo)
            return Results.BadRequest("Esta sesión no es una demo.");
        ServicioLimpiezaDemo.Vencer(local, usuario, DateTimeOffset.UtcNow);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
