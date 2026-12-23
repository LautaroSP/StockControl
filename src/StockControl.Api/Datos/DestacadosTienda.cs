using Microsoft.EntityFrameworkCore;
using StockControl.Dominio;

namespace StockControl.Api.Datos;

/// <summary>Destacados del local ya armados para la tienda: precio con oferta, fotos y stock sin cantidad.</summary>
public static class DestacadosTienda
{
    public static async Task<List<ProductoTienda>> Cargar(AppDbContext db, int idLocal, DateOnly hoy, IReadOnlyCollection<Oferta> ofertasTienda)
    {
        var marcados = await ServicioCatalogoTienda.Destacados(db.Productos.AsNoTracking(), idLocal).ToListAsync();
        if (marcados.Count == 0) return [];
        var ids = marcados.Select(p => p.Id).ToList();
        var idsGrupo = marcados.Select(p => p.IdGrupoProducto).Where(id => id != 0).Distinct().ToList();
        var grupos = await db.GrupoProductos.AsNoTracking().Where(g => idsGrupo.Contains(g.IdGrupoProducto)).ToDictionaryAsync(g => g.IdGrupoProducto);
        var imagenes = await db.ImagenesProducto.AsNoTracking().Where(i => ids.Contains(i.IdProducto)).ToListAsync();
        var reservado = await ReservasTienda.DelLocal(db, idLocal);
        var reservadoPorTalle = await ReservasTienda.PorTalle(db, idLocal);
        var talles = await db.TallesProducto.AsNoTracking().Where(t => ids.Contains(t.IdProducto)).ToListAsync();
        var ofertas = ofertasTienda.Where(o => ids.Contains(o.IdProducto)).ToList();
        return marcados.Select(p => ServicioCatalogoTienda.AProductoTienda(
            p, grupos.GetValueOrDefault(p.IdGrupoProducto), imagenes, reservado, ofertas, hoy,
            talles.Where(t => t.IdProducto == p.Id), reservadoPorTalle)).ToList();
    }

    public static async Task<List<ProductoTienda>> Cargar(AppDbContext db, int idLocal, DateOnly hoy) =>
        await Cargar(db, idLocal, hoy, await OfertasVigentes.DeTienda(db, idLocal, hoy).ToListAsync());
}
