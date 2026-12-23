using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Importacion;

public static class ImportadorSqlite
{
    public static async Task<int> Importar(AppDbContext db, string ruta, string nombreLocal, string usuario, string clave)
    {
        var lectura = LectorSqliteEscritorio.Leer(ruta);
        var hasher = new PasswordHasher<Usuario>();

        var local = new Local
        {
            Nombre = nombreLocal,
            EstadoAbono = ServicioAbono.AlDia,
            Vence = ServicioAbono.VencePorPago(DateTimeOffset.UtcNow)
        };
        db.Locales.Add(local);
        await db.SaveChangesAsync();

        lectura.AsignarLocal(local.IdLocal);

        if (await db.Usuarios.IgnoreQueryFilters().AnyAsync(u => u.NombreUsuario == usuario))
            throw new ErrorNegocio($"Ya existe el usuario {usuario}.");

        var dueno = new Usuario { NombreUsuario = usuario, Rol = Roles.Dueno };
        dueno.HashClave = hasher.HashPassword(dueno, clave);
        db.Usuarios.Add(dueno);
        await db.SaveChangesAsync();
        db.UsuarioLocales.Add(new UsuarioLocal { IdUsuario = dueno.Id, IdLocal = local.IdLocal });

        foreach (var g in lectura.Grupos)
            db.GrupoProductos.Add(g);
        foreach (var p in lectura.Productos)
        {
            p.UsuarioModificacion = "import";
            db.Productos.Add(p);
        }
        foreach (var m in lectura.Metodos)
            db.MetodosPago.Add(m);
        foreach (var c in lectura.Configuraciones)
            db.Configuracion.Add(c);
        var clavesConfiguracion = lectura.Configuraciones.Select(c => c.Clave).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (claveConfig, valor) in ConfiguracionesPorDefecto())
        {
            if (!clavesConfiguracion.Contains(claveConfig))
                db.Configuracion.Add(new Configuracion { IdLocal = local.IdLocal, Clave = claveConfig, Valor = valor });
        }
        // El .db no vincula ventas a un nro de caja: se numeran por Fecha del cierre, sin sellar InformeVenta.
        AsignarNrosCajaImportadas(lectura.Cajas);
        foreach (var caja in lectura.Cajas)
            db.Cajas.Add(caja);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var detPorVenta = lectura.Detalles.ToLookup(d => d.IdInformeVenta);
        var lote = 0;
        foreach (var v in lectura.Ventas)
        {
            foreach (var d in detPorVenta[v.IdInformeVenta])
                v.Detalles.Add(d);
            db.InformeVenta.Add(v);
            lote++;
            if (lote % 250 == 0)
            {
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
            }
        }

        await db.SaveChangesAsync();
        await AjustarSeriales(db);
        return local.IdLocal;
    }

    /// <summary>Carga el .db en un local que ya existe. Borra sus ventas, pisa productos por código y configuración.</summary>
    public static async Task ImportarEnLocal(AppDbContext db, string ruta, int idLocal)
    {
        var lectura = LectorSqliteEscritorio.Leer(ruta);
        lectura.AsignarLocal(idLocal);
        lectura.QuitarIds();

        await using var tx = await db.Database.BeginTransactionAsync();
        if (!await db.Locales.IgnoreQueryFilters().AnyAsync(l => l.IdLocal == idLocal))
            throw new ErrorNegocio($"No existe el local {idLocal}.");

        await db.InformeVenta.IgnoreQueryFilters().Where(v => v.IdLocal == idLocal).ExecuteDeleteAsync();

        var idsViejos = lectura.Grupos.Select(g => g.IdGrupoProducto).ToList();
        foreach (var g in lectura.Grupos)
        {
            g.IdGrupoProducto = 0;
            db.GrupoProductos.Add(g);
        }
        await db.SaveChangesAsync();
        lectura.ReasignarGrupos(idsViejos.Zip(lectura.Grupos).ToDictionary(x => x.First, x => x.Second.IdGrupoProducto));

        var productos = await db.Productos.IgnoreQueryFilters().Where(p => p.IdLocal == idLocal).ToListAsync();
        foreach (var p in lectura.FusionarProductos(productos))
        {
            p.UsuarioModificacion = "import";
            db.Productos.Add(p);
        }
        var metodos = await db.MetodosPago.IgnoreQueryFilters().Where(m => m.IdLocal == idLocal).ToListAsync();
        db.MetodosPago.AddRange(lectura.MetodosNuevos(metodos));
        var configuraciones = await db.Configuracion.IgnoreQueryFilters().Where(c => c.IdLocal == idLocal).ToListAsync();
        db.Configuracion.AddRange(lectura.FusionarConfiguracion(configuraciones));

        var ultimoCierre = await db.Cajas.IgnoreQueryFilters().Where(c => c.IdLocal == idLocal).MaxAsync(c => (int?)c.IdCierre) ?? 0;
        AsignarNrosCajaImportadas(lectura.Cajas, ultimoCierre + 1);
        db.Cajas.AddRange(lectura.Cajas);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await GuardarVentas(db, lectura);
        await tx.CommitAsync();
    }

    private static async Task GuardarVentas(AppDbContext db, LecturaEscritorio lectura)
    {
        var lote = 0;
        foreach (var v in lectura.Ventas)
        {
            db.InformeVenta.Add(v);
            if (++lote % 250 == 0)
            {
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
            }
        }
        await db.SaveChangesAsync();
    }

    // Agrupa por Fecha (segundo): IdCierre correlativo; NroCaja = puesto 1 (historial).
    public static void AsignarNrosCajaImportadas(IEnumerable<Caja> cajas, int primerIdCierre = 1)
    {
        var idCierre = primerIdCierre;
        foreach (var grupo in cajas
            .GroupBy(c => new DateTimeOffset(c.Fecha.Year, c.Fecha.Month, c.Fecha.Day, c.Fecha.Hour, c.Fecha.Minute, c.Fecha.Second, TimeSpan.Zero))
            .OrderBy(g => g.Key))
        {
            foreach (var c in grupo)
            {
                c.IdCierre = idCierre;
                c.NroCaja = 1;
                c.TipoDesglose = TipoDesgloseCaja.Medio;
                if (string.IsNullOrWhiteSpace(c.NombreCierre))
                    c.NombreCierre = "import";
            }
            idCierre++;
        }
    }

    private static async Task AjustarSeriales(AppDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            SELECT setval(pg_get_serial_sequence('"Productos"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Productos"), 1));
            SELECT setval(pg_get_serial_sequence('"Usuarios"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Usuarios"), 1));
            SELECT setval(pg_get_serial_sequence('"GrupoProductos"', 'IdGrupoProducto'), COALESCE((SELECT MAX("IdGrupoProducto") FROM "GrupoProductos"), 1));
            SELECT setval(pg_get_serial_sequence('"InformeVenta"', 'IdInformeVenta'), COALESCE((SELECT MAX("IdInformeVenta") FROM "InformeVenta"), 1));
            SELECT setval(pg_get_serial_sequence('"InformeVentaDetalle"', 'IdInformeVentaDetalle'), COALESCE((SELECT MAX("IdInformeVentaDetalle") FROM "InformeVentaDetalle"), 1));
            SELECT setval(pg_get_serial_sequence('"MetodosPago"', 'Id'), COALESCE((SELECT MAX("Id") FROM "MetodosPago"), 1));
            SELECT setval(pg_get_serial_sequence('"Cajas"', 'IdCaja'), COALESCE((SELECT MAX("IdCaja") FROM "Cajas"), 1));
            SELECT setval(pg_get_serial_sequence('"Locales"', 'IdLocal'), COALESCE((SELECT MAX("IdLocal") FROM "Locales"), 1));
            """);
    }

    private static IReadOnlyDictionary<string, string> ConfiguracionesPorDefecto() => new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["CantidadCajas"] = "1",
        ["FactorGanancia"] = "1",
        ["IVA"] = "1.21",
        ["StockRigido"] = "0",
        ["UmbralStockBajo"] = "5",
        ["EmpleadoPuedeModificarPrecios"] = "0",
        ["FormatoTicket"] = "POS",
        ["ImprimirTicketAlCobrar"] = "1"
    };
}
