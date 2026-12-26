using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>Locales demo: copia propia, vencimiento y fuera de /tiendas y del sitemap.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261226180000_ModoDemo")]
    public partial class ModoDemo : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EsDemo",
                table: "Locales",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "VenceDemo",
                table: "Locales",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IpDemo",
                table: "Locales",
                type: "character varying(45)",
                maxLength: 45,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Locales_EsDemo_VenceDemo",
                table: "Locales",
                columns: new[] { "EsDemo", "VenceDemo" },
                filter: "\"EsDemo\"");

            migrationBuilder.Sql(FuncionPublicas(demo: true));
            migrationBuilder.Sql(FuncionSitemap(demo: true));
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(FuncionPublicas(demo: false));
            migrationBuilder.Sql(FuncionSitemap(demo: false));
            migrationBuilder.DropIndex(name: "IX_Locales_EsDemo_VenceDemo", table: "Locales");
            migrationBuilder.DropColumn(name: "IpDemo", table: "Locales");
            migrationBuilder.DropColumn(name: "VenceDemo", table: "Locales");
            migrationBuilder.DropColumn(name: "EsDemo", table: "Locales");
        }

        private static string FiltroDemo(bool demo) => demo ? """ AND NOT l."EsDemo" """ : "";

        private static string FuncionPublicas(bool demo) => $"""
            DROP FUNCTION IF EXISTS tiendas_publicas(timestamp with time zone);
            CREATE FUNCTION tiendas_publicas(corte_gestion timestamp with time zone)
            RETURNS TABLE (
                "IdLocal" integer,
                "Alias" character varying(40),
                "Nombre" character varying(200),
                "Direccion" character varying(200),
                "Horario" character varying(200),
                "Latitud" numeric(9,6),
                "Longitud" numeric(9,6),
                "PedidoMinimo" integer,
                "HaceEnvios" boolean,
                "EnvioGratisSiempre" boolean,
                "PrecioEnvioKm" numeric(14,2),
                "RadioEnvioKm" numeric(6,2),
                "Activo" boolean,
                "EstadoTienda" character varying(20),
                "EstadoAbono" character varying(40),
                "Vence" timestamp with time zone,
                "EstadoSuscripcion" character varying(20),
                "AparecerEnTiendas" boolean,
                "GestionVencida" boolean,
                "Logo" character varying(100)
            )
            LANGUAGE sql
            STABLE
            SECURITY DEFINER
            SET search_path = public
            AS $fn$
              SELECT
                l."IdLocal",
                l."AliasTienda",
                l."Nombre",
                l."Direccion",
                l."Horario",
                l."Latitud",
                l."Longitud",
                l."PedidoMinimo",
                l."HaceEnvios",
                l."EnvioGratisSiempre",
                l."PrecioEnvioKm",
                l."RadioEnvioKm",
                l."Activo",
                l."EstadoTienda",
                l."EstadoAbono",
                l."Vence",
                l."EstadoSuscripcion",
                l."AparecerEnTiendas",
                EXISTS (
                  SELECT 1 FROM "GestionesTienda" g
                  WHERE g."IdLocal" = l."IdLocal"
                    AND g."Estado" = 'pendiente'
                    AND g."VencePeriodo" <= corte_gestion
                ),
                l."LogoTienda"
              FROM "Locales" l
              WHERE l."AparecerEnTiendas"
                AND l."Activo"
                AND l."AliasTienda" IS NOT NULL
                AND l."Latitud" IS NOT NULL
                AND l."Longitud" IS NOT NULL
                {FiltroDemo(demo)}
            $fn$;
            GRANT EXECUTE ON FUNCTION tiendas_publicas(timestamp with time zone) TO PUBLIC;
            """;

        private static string FuncionSitemap(bool demo) => $"""
            CREATE OR REPLACE FUNCTION tiendas_sitemap(corte_gestion timestamp with time zone)
            RETURNS TABLE (
                "IdLocal" integer,
                "Alias" character varying(40),
                "Nombre" character varying(200),
                "Direccion" character varying(200),
                "Horario" character varying(200),
                "Activo" boolean,
                "EstadoTienda" character varying(20),
                "EstadoAbono" character varying(40),
                "Vence" timestamp with time zone,
                "EstadoSuscripcion" character varying(20),
                "GestionVencida" boolean,
                "Logo" character varying(100)
            )
            LANGUAGE sql
            STABLE
            SECURITY DEFINER
            SET search_path = public
            AS $fn$
              SELECT
                l."IdLocal",
                l."AliasTienda",
                l."Nombre",
                l."Direccion",
                l."Horario",
                l."Activo",
                l."EstadoTienda",
                l."EstadoAbono",
                l."Vence",
                l."EstadoSuscripcion",
                EXISTS (
                  SELECT 1 FROM "GestionesTienda" g
                  WHERE g."IdLocal" = l."IdLocal"
                    AND g."Estado" = 'pendiente'
                    AND g."VencePeriodo" <= corte_gestion
                ),
                l."LogoTienda"
              FROM "Locales" l
              WHERE l."Activo"
                AND l."AliasTienda" IS NOT NULL
                AND l."EstadoTienda" <> 'inactiva'
                {FiltroDemo(demo)}
            $fn$;
            """;
    }
}
