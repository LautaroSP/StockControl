using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StockControl.Dominio;

namespace StockControl.Api.Datos;

public static class SemillaDesarrollo
{
    public const string UsuarioAdmin = "lautarosp";

    public static string? Clave(string? configurada) =>
        string.IsNullOrWhiteSpace(configurada) ? null : configurada;

    public static Usuario CrearAdmin(string clave)
    {
        if (string.IsNullOrWhiteSpace(clave))
            throw new InvalidOperationException("Falta SEED_CLAVE.");

        var admin = new Usuario
        {
            Nombre = UsuarioAdmin,
            NombreUsuario = UsuarioAdmin,
            Rol = Roles.Admin
        };
        admin.HashClave = new PasswordHasher<Usuario>().HashPassword(admin, clave);
        return admin;
    }

    public static async Task Ejecutar(AppDbContext db, string clave)
    {
        if (await db.Usuarios.IgnoreQueryFilters().AnyAsync())
            return;

        db.Usuarios.Add(CrearAdmin(clave));
        await db.SaveChangesAsync();
    }
}
