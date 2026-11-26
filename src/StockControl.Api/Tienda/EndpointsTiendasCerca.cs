using Microsoft.EntityFrameworkCore;
using StockControl.Api.Datos;
using StockControl.Dominio;

namespace StockControl.Api.Tienda;

public class FilaTiendaPublica
{
    public int IdLocal { get; set; }
    public string Alias { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Horario { get; set; } = "";
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
    public int PedidoMinimo { get; set; }
    public bool HaceEnvios { get; set; }
    public bool EnvioGratisSiempre { get; set; }
    public decimal? PrecioEnvioKm { get; set; }
    public decimal? RadioEnvioKm { get; set; }
    public bool Activo { get; set; }
    public string EstadoTienda { get; set; } = "";
    public string EstadoAbono { get; set; } = "";
    public DateTimeOffset? Vence { get; set; }
    public string EstadoSuscripcion { get; set; } = "";
    public bool AparecerEnTiendas { get; set; }
    public bool GestionVencida { get; set; }
    public string? Logo { get; set; }
}

public static class EndpointsTiendasCerca
{
    public static void MapTiendasCerca(this WebApplication app)
    {
        app.MapGet("/tiendas", Listar).RequireRateLimiting("tienda");
        app.MapGet("/tiendas/ubicacion", Buscar).RequireRateLimiting("nominatim");
    }

    static async Task<IResult> Listar(decimal lat, decimal lon, int radio, AppDbContext db)
    {
        try
        {
            ServicioTiendasCerca.ExigirPunto(lat, lon);
            radio = ServicioTiendasCerca.ExigirRadio(radio);
        }
        catch (ErrorNegocio ex)
        {
            return Results.BadRequest(ex.Message);
        }

        var ahora = DateTimeOffset.UtcNow;
        var corte = ahora.AddDays(-ServicioGestionTienda.DiasParaPagar);
        var filas = await db.Database.SqlQuery<FilaTiendaPublica>(
            $"""
            SELECT "IdLocal", "Alias", "Nombre", "Direccion", "Horario", "Latitud", "Longitud", "PedidoMinimo",
                   "HaceEnvios", "EnvioGratisSiempre", "PrecioEnvioKm", "RadioEnvioKm", "Activo", "EstadoTienda",
                   "EstadoAbono", "Vence", "EstadoSuscripcion", "AparecerEnTiendas", "GestionVencida", "Logo"
            FROM tiendas_publicas({corte})
            """).ToListAsync();
        var listado = ServicioTiendasCerca.Listar(filas.Select(ALocal), lat, lon, radio, ahora);
        return Results.Ok(new
        {
            listado.HayMas,
            items = listado.Items.Select(t => new
            {
                t.Alias,
                t.Nombre,
                t.Direccion,
                t.Horario,
                t.Latitud,
                t.Longitud,
                t.DistanciaKm,
                t.Envia,
                t.PedidoMinimo,
                t.Logo
            })
        });
    }

    static async Task<IResult> Buscar(string? provincia, string? localidad, string? calle, string? numero, ClienteNominatim nominatim, ILoggerFactory logs, CancellationToken cancelar)
    {
        DireccionBuscada direccion;
        try
        {
            direccion = ServicioTiendasCerca.ExigirDireccion(provincia, localidad, calle, numero);
        }
        catch (ErrorNegocio ex)
        {
            return Results.BadRequest(ex.Message);
        }
        try
        {
            return Results.Ok(await nominatim.Buscar(direccion, cancelar));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            logs.CreateLogger("Nominatim").LogWarning(ex, "Falló la búsqueda de dirección en Tiendas cerca");
            return Results.Problem("No se pudo buscar la dirección. Probá de nuevo.", statusCode: StatusCodes.Status502BadGateway);
        }
    }

    static (Local Local, bool GestionVencida) ALocal(FilaTiendaPublica fila) => (new Local
    {
        IdLocal = fila.IdLocal,
        Nombre = fila.Nombre,
        AliasTienda = fila.Alias,
        Direccion = fila.Direccion,
        Horario = fila.Horario,
        Latitud = fila.Latitud,
        Longitud = fila.Longitud,
        PedidoMinimo = fila.PedidoMinimo,
        HaceEnvios = fila.HaceEnvios,
        EnvioGratisSiempre = fila.EnvioGratisSiempre,
        PrecioEnvioKm = fila.PrecioEnvioKm,
        RadioEnvioKm = fila.RadioEnvioKm,
        Activo = fila.Activo,
        EstadoTienda = fila.EstadoTienda,
        EstadoAbono = fila.EstadoAbono,
        Vence = fila.Vence,
        EstadoSuscripcion = fila.EstadoSuscripcion,
        AparecerEnTiendas = fila.AparecerEnTiendas,
        LogoTienda = fila.Logo
    }, fila.GestionVencida);
}
