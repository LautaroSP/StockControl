using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>Dominio propio (extra pago) y píxeles de publicidad por local.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261222180000_DominioPropioTienda")]
    public partial class DominioPropioTienda : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DominioTienda",
                table: "Locales",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DominioTiendaVerificado",
                table: "Locales",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "DominioPropioHabilitado",
                table: "Locales",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "MetaPixelId",
                table: "Locales",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "GoogleAnalyticsId",
                table: "Locales",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Locales_DominioTienda",
                table: "Locales",
                column: "DominioTienda",
                unique: true,
                filter: "\"DominioTienda\" IS NOT NULL");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Locales_DominioTienda",
                table: "Locales");

            migrationBuilder.DropColumn(
                name: "DominioTienda",
                table: "Locales");

            migrationBuilder.DropColumn(
                name: "DominioTiendaVerificado",
                table: "Locales");

            migrationBuilder.DropColumn(
                name: "DominioPropioHabilitado",
                table: "Locales");

            migrationBuilder.DropColumn(
                name: "MetaPixelId",
                table: "Locales");

            migrationBuilder.DropColumn(
                name: "GoogleAnalyticsId",
                table: "Locales");
        }
    }
}
