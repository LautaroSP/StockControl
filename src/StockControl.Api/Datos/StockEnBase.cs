using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using StockControl.Dominio;

namespace StockControl.Api.Datos;

public static class StockEnBase
{
    public static List<(int Id, decimal Restar)> Tomar(IEnumerable<EntityEntry<Producto>> entradas)
    {
        var restas = new List<(int Id, decimal Restar)>();
        foreach (var entrada in entradas)
        {
            var restar = AjusteStock.ARestar(
                entrada.Property(p => p.Cantidad).OriginalValue,
                entrada.Property(p => p.Cantidad).CurrentValue);
            entrada.Property(p => p.Cantidad).IsModified = false;
            if (restar > 0)
                restas.Add((entrada.Entity.Id, restar));
        }

        return restas;
    }

    public static async Task Restar(AppDbContext db, int idLocal, IReadOnlyList<(int Id, decimal Restar)> restas)
    {
        foreach (var (id, restar) in restas)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE "Productos"
                SET "Cantidad" = CASE WHEN "Cantidad" - {restar} < 0 THEN 0 ELSE "Cantidad" - {restar} END
                WHERE "Id" = {id} AND "IdLocal" = {idLocal}
                """);
        }
    }

    public static List<(int Id, decimal Restar)> TomarTalles(IEnumerable<EntityEntry<TalleProducto>> entradas)
    {
        var restas = new List<(int Id, decimal Restar)>();
        foreach (var entrada in entradas)
        {
            var restar = AjusteStock.ARestar(
                entrada.Property(t => t.Cantidad).OriginalValue,
                entrada.Property(t => t.Cantidad).CurrentValue);
            entrada.Property(t => t.Cantidad).IsModified = false;
            if (restar > 0)
                restas.Add((entrada.Entity.Id, restar));
        }

        return restas;
    }

    public static async Task RestarTalles(AppDbContext db, int idLocal, IReadOnlyList<(int Id, decimal Restar)> restas)
    {
        foreach (var (id, restar) in restas)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE "TallesProducto"
                SET "Cantidad" = CASE WHEN "Cantidad" - {restar} < 0 THEN 0 ELSE "Cantidad" - {restar} END
                WHERE "Id" = {id} AND "IdLocal" = {idLocal}
                """);
        }
    }
}
