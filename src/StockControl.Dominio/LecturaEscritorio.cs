namespace StockControl.Dominio;

public class LecturaEscritorio
{
    public List<GrupoProductos> Grupos { get; } = new();
    public List<Producto> Productos { get; } = new();
    public List<MetodoPago> Metodos { get; } = new();
    public List<InformeVenta> Ventas { get; } = new();
    public List<InformeVentaDetalle> Detalles { get; } = new();
    public List<Caja> Cajas { get; } = new();
    public List<Configuracion> Configuraciones { get; } = new();

    public void AsignarLocal(int idLocal)
    {
        foreach (var g in Grupos) g.IdLocal = idLocal;
        foreach (var p in Productos) p.IdLocal = idLocal;
        foreach (var m in Metodos) m.IdLocal = idLocal;
        foreach (var v in Ventas) v.IdLocal = idLocal;
        foreach (var d in Detalles) d.IdLocal = idLocal;
        foreach (var caja in Cajas) caja.IdLocal = idLocal;
        foreach (var c in Configuraciones) c.IdLocal = idLocal;
        PasarFechasAUtc();
    }

    public void PasarFechasAUtc()
    {
        foreach (var p in Productos)
        {
            if (p.FechaModificacion.HasValue)
                p.FechaModificacion = p.FechaModificacion.Value.ToUniversalTime();
        }

        foreach (var v in Ventas)
            v.Fecha = v.Fecha.ToUniversalTime();

        foreach (var caja in Cajas)
            caja.Fecha = caja.Fecha.ToUniversalTime();
    }

    /// <summary>Las claves de la base son de la tabla, no del .db: Postgres asigna nuevas. Antes cuelga cada detalle de su venta.</summary>
    public void QuitarIds()
    {
        var detallesPorVenta = Detalles.ToLookup(d => d.IdInformeVenta);
        foreach (var v in Ventas)
            v.Detalles.AddRange(detallesPorVenta[v.IdInformeVenta]);
        foreach (var p in Productos) p.Id = 0;
        foreach (var m in Metodos) m.Id = 0;
        foreach (var c in Configuraciones) c.Id = 0;
        foreach (var caja in Cajas) caja.IdCaja = 0;
        foreach (var v in Ventas) v.IdInformeVenta = 0;
        foreach (var d in Detalles)
        {
            d.IdInformeVentaDetalle = 0;
            d.IdInformeVenta = 0;
        }
    }

    public void ReasignarGrupos(IReadOnlyDictionary<int, int> idNuevoPorViejo)
    {
        foreach (var p in Productos)
            p.IdGrupoProducto = idNuevoPorViejo.GetValueOrDefault(p.IdGrupoProducto);
    }

    /// <summary>Pisa con el .db los productos del local que tienen el mismo código. Devuelve los que hay que agregar.</summary>
    public List<Producto> FusionarProductos(IEnumerable<Producto> existentes)
    {
        var porCodigo = existentes.ToDictionary(p => p.Codigo, StringComparer.OrdinalIgnoreCase);
        var nuevos = new List<Producto>();
        foreach (var p in Productos)
        {
            if (!porCodigo.TryGetValue(p.Codigo, out var actual))
            {
                nuevos.Add(p);
                continue;
            }
            actual.Nombre = p.Nombre;
            actual.Cantidad = p.Cantidad;
            actual.Costo = p.Costo;
            actual.Precio = p.Precio;
            actual.ProductoSector = p.ProductoSector;
            actual.PrecioPorKilo = p.PrecioPorKilo;
            actual.IdGrupoProducto = p.IdGrupoProducto;
            actual.GananciaIndividual = p.GananciaIndividual;
            actual.ValorGanancia = p.ValorGanancia;
            actual.FechaModificacion = p.FechaModificacion;
        }
        return nuevos;
    }

    public List<MetodoPago> MetodosNuevos(IEnumerable<MetodoPago> existentes)
    {
        var descripciones = existentes.Select(m => m.Descripcion.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Metodos.Where(m => !descripciones.Contains(m.Descripcion.Trim())).ToList();
    }

    /// <summary>Pisa el valor de las claves que ya están en el local. Devuelve las que hay que agregar.</summary>
    public List<Configuracion> FusionarConfiguracion(IEnumerable<Configuracion> existentes)
    {
        var porClave = existentes.ToDictionary(c => c.Clave, StringComparer.OrdinalIgnoreCase);
        var nuevas = new List<Configuracion>();
        foreach (var c in Configuraciones)
        {
            c.Valor = ValorConPunto(c.Valor);
            if (porClave.TryGetValue(c.Clave, out var actual))
                actual.Valor = c.Valor;
            else
                nuevas.Add(c);
        }
        return nuevas;
    }

    /// <summary>El escritorio guarda "1,4"; la web lee con cultura invariante, donde la coma es de miles.</summary>
    public static string ValorConPunto(string valor) =>
        System.Text.RegularExpressions.Regex.IsMatch(valor, @"^-?\d+,\d+$") ? valor.Replace(',', '.') : valor;

    public void ValidarCodigosUnicos()
    {
        var dup = Productos.GroupBy(p => p.Codigo, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(g => g.Count() > 1);
        if (dup != null)
            throw new ErrorNegocio($"Código duplicado en el .db: {dup.Key}");
    }
}
