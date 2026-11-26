using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>Pedido mínimo de la tienda, en pesos enteros. 0: sin mínimo.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261125235500_PedidoMinimo")]
    public partial class PedidoMinimo : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PedidoMinimo",
                table: "Locales",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PedidoMinimo",
                table: "Locales");
        }
    }
}
