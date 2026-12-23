using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>Mensaje y color de la barra de aviso arriba de la tienda pública.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261221230000_BarraAvisoTienda")]
    public partial class BarraAvisoTienda : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MensajeBarraTienda",
                table: "Locales",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ColorBarraTienda",
                table: "Locales",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MensajeBarraTienda",
                table: "Locales");

            migrationBuilder.DropColumn(
                name: "ColorBarraTienda",
                table: "Locales");
        }
    }
}
