using Microsoft.AspNetCore.Identity;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Tests;

public class SemillaDesarrolloTests
{
    [Fact]
    public void Semilla_crea_lautarosp_admin()
    {
        var admin = SemillaDesarrollo.CrearAdmin("clave-de-semilla");
        var hasher = new PasswordHasher<Usuario>();

        Assert.Equal("lautarosp", admin.NombreUsuario);
        Assert.Equal(Roles.Admin, admin.Rol);
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(admin, admin.HashClave, "clave-de-semilla"));
    }

    [Fact]
    public void Sin_SEED_CLAVE_no_hay_clave_fija()
    {
        Assert.Null(SemillaDesarrollo.Clave(null));
        Assert.Null(SemillaDesarrollo.Clave(""));
        Assert.Null(SemillaDesarrollo.Clave("   "));
    }
}
