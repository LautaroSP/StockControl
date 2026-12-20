using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StockControl.Api.Datos;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261220230000_PreciosDolares")]
    public partial class PreciosDolares : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "UsaPreciosDolares",
                table: "Locales",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "CotizacionDolar",
                table: "Locales",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "EnDolares",
                table: "Productos",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "CostoUsd",
                table: "Productos",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PrecioUsd",
                table: "Productos",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "UsaPreciosDolares", table: "Locales");
            migrationBuilder.DropColumn(name: "CotizacionDolar", table: "Locales");
            migrationBuilder.DropColumn(name: "EnDolares", table: "Productos");
            migrationBuilder.DropColumn(name: "CostoUsd", table: "Productos");
            migrationBuilder.DropColumn(name: "PrecioUsd", table: "Productos");
        }
    }
}
