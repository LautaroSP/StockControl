using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>Minutos estimados de preparación de la tienda. 0: sin estimado.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261209203000_TiempoPreparacion")]
    public partial class TiempoPreparacion : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MinutosPreparacion",
                table: "Locales",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MinutosPreparacion",
                table: "Locales");
        }
    }
}
