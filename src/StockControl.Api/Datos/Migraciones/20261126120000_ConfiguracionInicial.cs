using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>Los locales que ya operan quedan configurados. Uno nuevo espera el primer guardado.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261126120000_ConfiguracionInicial")]
    public partial class ConfiguracionInicial : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ConfiguracionGuardada",
                table: "Locales",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""UPDATE "Locales" SET "ConfiguracionGuardada" = TRUE;""");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConfiguracionGuardada",
                table: "Locales");
        }
    }
}
