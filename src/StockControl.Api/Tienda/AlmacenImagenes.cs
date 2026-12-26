using System.Text.RegularExpressions;
using StockControl.Dominio;

namespace StockControl.Api.Tienda;

/// <summary>
/// Imágenes en un volumen fuera de git y fuera de la base. El nombre es el hash: nunca hay dos archivos iguales.
/// Las de la API (Open Food Facts) son un caché compartido, nombradas por el hash de su dirección.
/// Las que sube un dueño van aparte, por local, nombradas por el hash de su contenido.
/// </summary>
public sealed partial class AlmacenImagenes
{
    [GeneratedRegex("^[0-9a-f]{32,64}\\.webp$")]
    private static partial Regex FormatoNombre();

    private const string CarpetaApi = "api";
    private const string CarpetaPropias = "propias";
    private const string CarpetaDemo = "demo";

    private readonly string _raiz;

    public AlmacenImagenes(string raiz)
    {
        _raiz = Path.GetFullPath(raiz);
        Directory.CreateDirectory(_raiz);
    }

    /// <summary>Nombre del archivo ya descargado de esa dirección, o null si hay que bajarlo.</summary>
    public string? DeApi(string url)
    {
        var nombre = ServicioImagenesTienda.NombreDeUrl(url);
        return File.Exists(RutaDe(CarpetaApi, nombre)) ? nombre : null;
    }

    public async Task<string> GuardarDeApi(string url, byte[] datos, CancellationToken cancelar)
    {
        var nombre = ServicioImagenesTienda.NombreDeUrl(url);
        await Escribir(RutaDe(CarpetaApi, nombre), datos, cancelar);
        return nombre;
    }

    public async Task<string> GuardarPropia(int idLocal, byte[] datos, CancellationToken cancelar)
    {
        var nombre = ServicioImagenesTienda.NombreDeContenido(datos);
        await Escribir(RutaDe(Path.Combine(CarpetaPropias, idLocal.ToString()), nombre), datos, cancelar);
        return nombre;
    }

    public string? RutaPropia(int idLocal, string? archivo)
    {
        if (archivo == null || !FormatoNombre().IsMatch(archivo)) return null;
        var ruta = RutaDe(Path.Combine(CarpetaPropias, idLocal.ToString()), archivo);
        return File.Exists(ruta) ? ruta : null;
    }

    public string? RutaDemo(string? archivo)
    {
        if (archivo == null || !FormatoNombre().IsMatch(archivo)) return null;
        var ruta = RutaDe(CarpetaDemo, archivo);
        return File.Exists(ruta) ? ruta : null;
    }

    public string CarpetaDemoAbsoluta => Path.Combine(_raiz, CarpetaDemo);

    public void BorrarPropia(int idLocal, string? archivo)
    {
        var ruta = RutaPropia(idLocal, archivo);
        if (ruta != null) File.Delete(ruta);
    }

    /// <summary>Null si el nombre no tiene el formato que genera el servidor (nada de rutas ajenas).</summary>
    public string? Ruta(ImagenProducto imagen)
    {
        if (!FormatoNombre().IsMatch(imagen.Archivo)) return null;
        var ruta = RutaDe(CarpetaDe(imagen), imagen.Archivo);
        if (File.Exists(ruta)) return ruta;
        var anterior = Path.Combine(_raiz, imagen.Archivo);
        return File.Exists(anterior) ? anterior : null;
    }

    /// <summary>Vuelve a dejar los bytes en el archivo que ya nombra la fila. El nombre no cambia.</summary>
    public async Task<string?> Reponer(ImagenProducto imagen, byte[] datos, CancellationToken cancelar)
    {
        if (datos.Length == 0 || !FormatoNombre().IsMatch(imagen.Archivo)) return null;
        var ruta = RutaDe(CarpetaDe(imagen), imagen.Archivo);
        await Escribir(ruta, datos, cancelar);
        return File.Exists(ruta) ? ruta : null;
    }

    /// <summary>Solo se borra lo propio y sin uso: el caché de la API se queda para la próxima vez.</summary>
    public void BorrarPropia(ImagenProducto imagen)
    {
        if (imagen.Origen != ServicioImagenesTienda.OrigenPropia) return;
        var ruta = Ruta(imagen);
        if (ruta != null) File.Delete(ruta);
    }

    private static string CarpetaDe(ImagenProducto imagen) =>
        imagen.Origen == ServicioImagenesTienda.OrigenDemo
            ? CarpetaDemo
            : imagen.Origen == ServicioImagenesTienda.OrigenPropia
                ? Path.Combine(CarpetaPropias, imagen.IdLocal.ToString())
                : CarpetaApi;

    private string RutaDe(string carpeta, string nombre) => Path.Combine(_raiz, carpeta, nombre);

    private static async Task Escribir(string ruta, byte[] datos, CancellationToken cancelar)
    {
        if (File.Exists(ruta)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        await File.WriteAllBytesAsync(ruta, datos, cancelar);
    }
}
