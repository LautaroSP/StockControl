using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>Hasta 3 claves por producto para la ficha de la tienda.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261222000000_ClavesProducto")]
    public partial class ClavesProducto : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClavesTienda",
                table: "Productos",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClavesTienda",
                table: "Productos");
        }
    }
}
