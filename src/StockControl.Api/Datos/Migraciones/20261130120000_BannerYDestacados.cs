using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StockControl.Api.Datos;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261130120000_BannerYDestacados")]
    public partial class BannerYDestacados : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AjusteBanner",
                table: "Locales",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "centrado");

            migrationBuilder.AddColumn<string>(
                name: "BannerTienda",
                table: "Locales",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Destacado",
                table: "Productos",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "AjusteBanner", table: "Locales");
            migrationBuilder.DropColumn(name: "BannerTienda", table: "Locales");
            migrationBuilder.DropColumn(name: "Destacado", table: "Productos");
        }
    }
}
