using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using StockControl.Api.Datos;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261130213000_PlanesAbono")]
    public partial class PlanesAbono : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdPlan",
                table: "Abonos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Meses",
                table: "Abonos",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "PlanesAbono",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    Meses = table.Column<int>(type: "integer", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    PrecioDespues = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    PrecioMes = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanesAbono", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlanesAbono_Tipo",
                table: "PlanesAbono",
                column: "Tipo",
                unique: true,
                filter: "\"Tipo\" <> 'promo'");

            migrationBuilder.Sql("""
                INSERT INTO "PlanesAbono" ("Nombre", "Tipo", "PrecioMes", "PrecioDespues", "Meses", "Activo", "Orden")
                VALUES ('Mensual', 'mensual', 15000, 20000, 3, true, 1),
                       ('Anual', 'anual', 15000, 0, 12, true, 2);
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "PlanesAbono" ENABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS planes_leer ON "PlanesAbono";
                DROP POLICY IF EXISTS planes_cambiar ON "PlanesAbono";
                CREATE POLICY planes_leer ON "PlanesAbono"
                  FOR SELECT USING (true);
                CREATE POLICY planes_cambiar ON "PlanesAbono"
                  USING (current_setting('app.alcance', true) = 'todo')
                  WITH CHECK (current_setting('app.alcance', true) = 'todo');
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP POLICY IF EXISTS planes_leer ON "PlanesAbono";
                DROP POLICY IF EXISTS planes_cambiar ON "PlanesAbono";
                """);
            migrationBuilder.DropTable(name: "PlanesAbono");
            migrationBuilder.DropColumn(name: "IdPlan", table: "Abonos");
            migrationBuilder.DropColumn(name: "Meses", table: "Abonos");
        }
    }
}
