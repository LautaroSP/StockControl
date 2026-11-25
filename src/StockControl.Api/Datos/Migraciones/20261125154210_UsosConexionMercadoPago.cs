using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class UsosConexionMercadoPago : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UsosConexionMercadoPago",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdLocal = table.Column<int>(type: "integer", nullable: false),
                    IdUsuario = table.Column<int>(type: "integer", nullable: false),
                    Vence = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UsadoEn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsosConexionMercadoPago", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UsosConexionMercadoPago_Vence",
                table: "UsosConexionMercadoPago",
                column: "Vence");

            migrationBuilder.Sql("""
                ALTER TABLE "UsosConexionMercadoPago" ENABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS aislamiento_local ON "UsosConexionMercadoPago";
                CREATE POLICY aislamiento_local ON "UsosConexionMercadoPago"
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UsosConexionMercadoPago");
        }
    }
}
