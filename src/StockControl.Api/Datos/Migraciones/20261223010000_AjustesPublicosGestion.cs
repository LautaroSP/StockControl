using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>ajuste_publico lee también el texto de la gestión y el precio del dominio propio.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261223010000_AjustesPublicosGestion")]
    public partial class AjustesPublicosGestion : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(Funcion("'TelefonoVentas', 'EmailVentas', 'FormularioContacto', 'PrecioDominioPropio', 'TextoGestion'"));
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(Funcion("'TelefonoVentas', 'EmailVentas', 'FormularioContacto'"));
        }

        private static string Funcion(string claves) => $"""
            CREATE OR REPLACE FUNCTION ajuste_publico(clave text)
            RETURNS text
            LANGUAGE sql
            STABLE
            SECURITY DEFINER
            SET search_path = public
            AS $$
              SELECT "Valor" FROM "Ajustes"
              WHERE "Clave" = clave
                AND clave IN ({claves})
            $$;
            """;
    }
}
