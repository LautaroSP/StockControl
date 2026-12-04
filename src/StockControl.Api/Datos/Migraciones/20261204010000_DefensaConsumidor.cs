using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using StockControl.Api.Datos;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261204010000_DefensaConsumidor")]
    public partial class DefensaConsumidor : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Descuento",
                table: "Abonos",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "IdAbono",
                table: "Arrepentimientos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdPedidoTienda",
                table: "Arrepentimientos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DentroDePlazo",
                table: "Arrepentimientos",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Motivo",
                table: "Arrepentimientos",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Nota",
                table: "Arrepentimientos",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "Resuelto",
                table: "Arrepentimientos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResueltoPor",
                table: "Arrepentimientos",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "MailEnviado",
                table: "Arrepentimientos",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Arrepentimientos_IdPedidoTienda",
                table: "Arrepentimientos",
                column: "IdPedidoTienda");

            migrationBuilder.CreateTable(
                name: "CambiosPrecio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdPlan = table.Column<int>(type: "integer", nullable: false),
                    PrecioMesAntes = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    PrecioMes = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    PrecioDespuesAntes = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    PrecioDespues = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_CambiosPrecio", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_CambiosPrecio_IdPlan_Fecha",
                table: "CambiosPrecio",
                columns: new[] { "IdPlan", "Fecha" });

            migrationBuilder.CreateTable(
                name: "PreciosPactados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdLocal = table.Column<int>(type: "integer", nullable: false),
                    IdCambio = table.Column<int>(type: "integer", nullable: false),
                    IdPlan = table.Column<int>(type: "integer", nullable: false),
                    Importe = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    HastaVence = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_PreciosPactados", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_PreciosPactados_IdLocal_IdPlan",
                table: "PreciosPactados",
                columns: new[] { "IdLocal", "IdPlan" });

            migrationBuilder.CreateTable(
                name: "LecturasCambioPrecio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdCambio = table.Column<int>(type: "integer", nullable: false),
                    IdUsuario = table.Column<int>(type: "integer", nullable: false),
                    IdLocal = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_LecturasCambioPrecio", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_LecturasCambioPrecio_IdCambio_IdUsuario_IdLocal",
                table: "LecturasCambioPrecio",
                columns: new[] { "IdCambio", "IdUsuario", "IdLocal" },
                unique: true);

            migrationBuilder.CreateTable(
                name: "CortesServicio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Inicio = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Fin = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, defaultValue: ""),
                    Creado = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_CortesServicio", x => x.Id));

            migrationBuilder.CreateTable(
                name: "DescuentosAbono",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdLocal = table.Column<int>(type: "integer", nullable: false),
                    IdCorte = table.Column<int>(type: "integer", nullable: false),
                    Porcentaje = table.Column<int>(type: "integer", nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "pendiente"),
                    IdAbono = table.Column<int>(type: "integer", nullable: true),
                    Creado = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UsadoEn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_DescuentosAbono", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_DescuentosAbono_IdLocal_IdCorte",
                table: "DescuentosAbono",
                columns: new[] { "IdLocal", "IdCorte" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DescuentosAbono_IdLocal_Estado",
                table: "DescuentosAbono",
                columns: new[] { "IdLocal", "Estado" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "DescuentosAbono");
            migrationBuilder.DropTable(name: "CortesServicio");
            migrationBuilder.DropTable(name: "LecturasCambioPrecio");
            migrationBuilder.DropTable(name: "PreciosPactados");
            migrationBuilder.DropTable(name: "CambiosPrecio");
            migrationBuilder.DropIndex(name: "IX_Arrepentimientos_IdPedidoTienda", table: "Arrepentimientos");
            migrationBuilder.DropColumn(name: "Descuento", table: "Abonos");
            migrationBuilder.DropColumn(name: "IdAbono", table: "Arrepentimientos");
            migrationBuilder.DropColumn(name: "IdPedidoTienda", table: "Arrepentimientos");
            migrationBuilder.DropColumn(name: "DentroDePlazo", table: "Arrepentimientos");
            migrationBuilder.DropColumn(name: "Motivo", table: "Arrepentimientos");
            migrationBuilder.DropColumn(name: "Nota", table: "Arrepentimientos");
            migrationBuilder.DropColumn(name: "Resuelto", table: "Arrepentimientos");
            migrationBuilder.DropColumn(name: "ResueltoPor", table: "Arrepentimientos");
            migrationBuilder.DropColumn(name: "MailEnviado", table: "Arrepentimientos");
        }
    }
}
