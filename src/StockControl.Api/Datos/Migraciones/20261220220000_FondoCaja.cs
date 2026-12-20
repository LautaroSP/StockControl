using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using StockControl.Api.Datos;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261220220000_FondoCaja")]
    public partial class FondoCaja : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AperturasCaja",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdLocal = table.Column<int>(type: "integer", nullable: false),
                    NroCaja = table.Column<int>(type: "integer", nullable: false),
                    IdUsuario = table.Column<int>(type: "integer", nullable: true),
                    NombreUsuario = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, defaultValue: ""),
                    Fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IdCierre = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_AperturasCaja", x => x.Id));

            migrationBuilder.CreateTable(
                name: "FondosCajaLineas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdLocal = table.Column<int>(type: "integer", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "apertura"),
                    IdAperturaCaja = table.Column<int>(type: "integer", nullable: true),
                    IdCierre = table.Column<int>(type: "integer", nullable: true),
                    NroCaja = table.Column<int>(type: "integer", nullable: false),
                    IdMetodoPago = table.Column<int>(type: "integer", nullable: false),
                    DescripcionMetodoPago = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false, defaultValue: ""),
                    Importe = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_FondosCajaLineas", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_AperturasCaja_IdLocal_NroCaja_IdCierre",
                table: "AperturasCaja",
                columns: new[] { "IdLocal", "NroCaja", "IdCierre" });

            migrationBuilder.CreateIndex(
                name: "IX_FondosCajaLineas_IdLocal_IdAperturaCaja",
                table: "FondosCajaLineas",
                columns: new[] { "IdLocal", "IdAperturaCaja" });

            migrationBuilder.CreateIndex(
                name: "IX_FondosCajaLineas_IdLocal_IdCierre",
                table: "FondosCajaLineas",
                columns: new[] { "IdLocal", "IdCierre" });

            foreach (var tabla in new[] { "AperturasCaja", "FondosCajaLineas" })
            {
                migrationBuilder.Sql($"""
                    ALTER TABLE "{tabla}" ENABLE ROW LEVEL SECURITY;
                    DROP POLICY IF EXISTS aislamiento_local ON "{tabla}";
                    CREATE POLICY aislamiento_local ON "{tabla}"
                    USING (
                      current_setting('app.alcance', true) = 'todo'
                      OR "IdLocal" = NULLIF(current_setting('app.id_local', true), '')::int
                      OR "IdLocal" = ANY (COALESCE(string_to_array(NULLIF(current_setting('app.locales', true), ''), ','), ARRAY[]::text[])::int[])
                    )
                    WITH CHECK (
                      current_setting('app.alcance', true) = 'todo'
                      OR "IdLocal" = NULLIF(current_setting('app.id_local', true), '')::int
                    );
                    DO $$
                    BEGIN
                      IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'stockcontrol_app') THEN
                        GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE "{tabla}" TO stockcontrol_app;
                        GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO stockcontrol_app;
                      END IF;
                    END $$;
                    """);
            }
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "FondosCajaLineas");
            migrationBuilder.DropTable(name: "AperturasCaja");
        }
    }
}
