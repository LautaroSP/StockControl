using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StockControl.Api.Datos;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261220213000_RecargoMedioPago")]
    public partial class RecargoMedioPago : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RecargoPorcentaje",
                table: "MetodosPago",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RecargoMedioPorcentaje",
                table: "InformeVenta",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "RecargoPorcentaje", table: "MetodosPago");
            migrationBuilder.DropColumn(name: "RecargoMedioPorcentaje", table: "InformeVenta");
        }
    }
}
