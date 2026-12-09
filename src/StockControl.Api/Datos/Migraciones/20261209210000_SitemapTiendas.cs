using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockControl.Api.Datos.Migraciones
{
    /// <summary>Tiendas candidatas al sitemap: activas con alias, sin exigir mapa ni AparecerEnTiendas.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261209210000_SitemapTiendas")]
    public partial class SitemapTiendas : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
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
                $fn$;

                GRANT EXECUTE ON FUNCTION tiendas_sitemap(timestamp with time zone) TO PUBLIC;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP FUNCTION IF EXISTS tiendas_sitemap(timestamp with time zone);""");
        }
    }
}
