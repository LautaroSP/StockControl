using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using StockControl.Api.Datos;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261221000000_CuentaMercadoPagoPoint")]
    public partial class CuentaMercadoPagoPoint : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "App",
                table: "CuentasMercadoPago",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "mostrador");

            migrationBuilder.DropPrimaryKey(name: "PK_CuentasMercadoPago", table: "CuentasMercadoPago");
            migrationBuilder.AddPrimaryKey(
                name: "PK_CuentasMercadoPago",
                table: "CuentasMercadoPago",
                columns: new[] { "IdLocal", "App" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DELETE FROM "CuentasMercadoPago" WHERE "App" <> 'mostrador';""");
            migrationBuilder.DropPrimaryKey(name: "PK_CuentasMercadoPago", table: "CuentasMercadoPago");
            migrationBuilder.DropColumn(name: "App", table: "CuentasMercadoPago");
            migrationBuilder.AddPrimaryKey(name: "PK_CuentasMercadoPago", table: "CuentasMercadoPago", column: "IdLocal");
        }
    }
}
