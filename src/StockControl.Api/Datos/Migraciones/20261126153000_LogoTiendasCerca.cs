using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>El listado público incluye el archivo del logo para la ficha.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261126153000_LogoTiendasCerca")]
    public partial class LogoTiendasCerca : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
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
                $fn$;

                GRANT EXECUTE ON FUNCTION tiendas_publicas(timestamp with time zone) TO PUBLIC;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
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
                    "GestionVencida" boolean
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
                    )
                  FROM "Locales" l
                  WHERE l."AparecerEnTiendas"
                    AND l."Activo"
                    AND l."AliasTienda" IS NOT NULL
                    AND l."Latitud" IS NOT NULL
                    AND l."Longitud" IS NOT NULL
                $fn$;

                GRANT EXECUTE ON FUNCTION tiendas_publicas(timestamp with time zone) TO PUBLIC;
                """);
        }
    }
}
