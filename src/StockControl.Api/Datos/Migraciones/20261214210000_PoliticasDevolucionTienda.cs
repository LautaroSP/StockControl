using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>Texto opcional de políticas de devolución del local para la tienda pública.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261214210000_PoliticasDevolucionTienda")]
    public partial class PoliticasDevolucionTienda : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PoliticasDevolucion",
                table: "Locales",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PoliticasDevolucion",
                table: "Locales");
        }
    }
}
