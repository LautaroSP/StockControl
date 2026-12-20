using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using StockControl.Api.Datos;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>Producto de indumentaria con talles: stock y código opcional por talle.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261220170000_IndumentariaTalles")]
    public partial class IndumentariaTalles : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EsIndumentaria",
                table: "Productos",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TipoTalle",
                table: "Productos",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "TallesProducto",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdLocal = table.Column<int>(type: "integer", nullable: false),
                    IdProducto = table.Column<int>(type: "integer", nullable: false),
                    Talle = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Cantidad = table.Column<decimal>(type: "numeric(14,3)", precision: 14, scale: 3, nullable: false),
                    Codigo = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false, defaultValue: "")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TallesProducto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TallesProducto_Productos_IdProducto",
                        column: x => x.IdProducto,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX "IX_TallesProducto_IdLocal_Codigo"
                  ON "TallesProducto" ("IdLocal", "Codigo") WHERE "Codigo" <> '';
                CREATE UNIQUE INDEX "IX_TallesProducto_IdProducto_Talle"
                  ON "TallesProducto" ("IdProducto", "Talle");
                CREATE INDEX "IX_TallesProducto_IdProducto"
                  ON "TallesProducto" ("IdProducto");
                """);

            AgregarTalle(migrationBuilder, "InformeVentaDetalle");
            AgregarTalle(migrationBuilder, "LineasPedidoTienda");
            AgregarTalle(migrationBuilder, "LineasCuenta");
            AgregarTalle(migrationBuilder, "LineasPedidoEspera");

            migrationBuilder.Sql("""
                ALTER TABLE "TallesProducto" ENABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS aislamiento_local ON "TallesProducto";
                CREATE POLICY aislamiento_local ON "TallesProducto"
                USING (
                  current_setting('app.alcance', true) = 'todo'
                  OR "IdLocal" = NULLIF(current_setting('app.id_local', true), '')::int
                  OR "IdLocal" = ANY (COALESCE(string_to_array(NULLIF(current_setting('app.locales', true), ''), ','), ARRAY[]::text[])::int[])
                )
                WITH CHECK (
                  current_setting('app.alcance', true) = 'todo'
                  OR "IdLocal" = NULLIF(current_setting('app.id_local', true), '')::int
                );
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            SacarTalle(migrationBuilder, "LineasPedidoEspera");
            SacarTalle(migrationBuilder, "LineasCuenta");
            SacarTalle(migrationBuilder, "LineasPedidoTienda");
            SacarTalle(migrationBuilder, "InformeVentaDetalle");
            migrationBuilder.DropTable(name: "TallesProducto");
            migrationBuilder.DropColumn(name: "TipoTalle", table: "Productos");
            migrationBuilder.DropColumn(name: "EsIndumentaria", table: "Productos");
        }

        private static void AgregarTalle(MigrationBuilder migrationBuilder, string tabla)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdTalleProducto",
                table: tabla,
                type: "integer",
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "Talle",
                table: tabla,
                type: "character varying(15)",
                maxLength: 15,
                nullable: false,
                defaultValue: "");
        }

        private static void SacarTalle(MigrationBuilder migrationBuilder, string tabla)
        {
            migrationBuilder.DropColumn(name: "Talle", table: tabla);
            migrationBuilder.DropColumn(name: "IdTalleProducto", table: tabla);
        }
    }
}
