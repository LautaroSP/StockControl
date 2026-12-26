using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.Options;

namespace StockControl.Api;

public sealed class ErrorCampo
{
    public string Campo { get; set; } = "";
    public string Mensaje { get; set; } = "";
}

/// <summary>
/// En .NET 8 las DataAnnotations de un minimal API no corren solas. Este paso las aplica al cuerpo JSON.
/// </summary>
public static class FiltroValidacion
{
    public static async Task Invocar(HttpContext ctx, Func<Task> siguiente)
    {
        var tipo = ctx.GetEndpoint()?.Metadata.GetMetadata<IAcceptsMetadata>()?.RequestType;
        if (tipo == null || !EsComplejo(tipo) || !EsJson(ctx.Request.ContentType))
        {
            await siguiente();
            return;
        }

        ctx.Request.EnableBuffering();
        if (ctx.Request.ContentLength is 0)
        {
            await siguiente();
            return;
        }

        var opciones = ctx.RequestServices.GetRequiredService<IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value.SerializerOptions;
        object? cuerpo;
        try
        {
            cuerpo = await JsonSerializer.DeserializeAsync(ctx.Request.Body, tipo, opciones, ctx.RequestAborted);
        }
        catch (JsonException)
        {
            ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
            await ctx.Response.WriteAsync("El cuerpo no es válido.");
            return;
        }
        finally
        {
            ctx.Request.Body.Position = 0;
        }

        if (cuerpo != null)
        {
            var errores = ErroresDe(cuerpo);
            if (errores.Count > 0)
            {
                ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
                await ctx.Response.WriteAsJsonAsync(new { errores }, ctx.RequestAborted);
                return;
            }
        }

        await siguiente();
    }

    public static List<ErrorCampo> ErroresDe(object cuerpo)
    {
        var resultados = new List<ValidationResult>();
        Validar(cuerpo, resultados);
        return resultados.Select(Armar).ToList();
    }

    public static ErrorCampo Armar(ValidationResult resultado)
    {
        var miembro = resultado.MemberNames.FirstOrDefault() ?? "";
        var campo = Camel(UltimoSegmento(miembro));
        var texto = resultado.ErrorMessage ?? "";
        var deFabrica = texto.Length == 0 || texto.StartsWith("The ") || texto.StartsWith("El campo");
        if (!deFabrica)
            return new ErrorCampo { Campo = campo, Mensaje = texto };

        var etiqueta = Etiqueta(campo);
        if (EsObligatorio(texto))
            return new ErrorCampo { Campo = campo, Mensaje = $"Falta {Articulo(etiqueta)} {etiqueta}." };
        if (campo.Length == 0)
            return new ErrorCampo { Campo = "", Mensaje = "Revisá los datos enviados." };
        return new ErrorCampo { Campo = campo, Mensaje = $"El {etiqueta} no es válido." };
    }

    private static void Validar(object cuerpo, List<ValidationResult> errores)
    {
        Validator.TryValidateObject(cuerpo, new ValidationContext(cuerpo), errores, validateAllProperties: true);
        foreach (var propiedad in cuerpo.GetType().GetProperties())
        {
            if (propiedad.GetValue(cuerpo) is not System.Collections.IEnumerable lista || propiedad.PropertyType == typeof(string))
                continue;
            foreach (var item in lista)
            {
                if (item != null && EsComplejo(item.GetType()))
                    Validator.TryValidateObject(item, new ValidationContext(item), errores, validateAllProperties: true);
            }
        }
    }

    private static bool EsObligatorio(string texto) =>
        texto.Contains("required", StringComparison.OrdinalIgnoreCase)
        || texto.Contains("obligatorio", StringComparison.OrdinalIgnoreCase);

    private static string UltimoSegmento(string miembro)
    {
        var punto = miembro.LastIndexOf('.');
        return punto >= 0 ? miembro[(punto + 1)..] : miembro;
    }

    private static string Camel(string nombre)
    {
        if (nombre.Length == 0) return "";
        return char.ToLowerInvariant(nombre[0]) + nombre[1..];
    }

    private static string Etiqueta(string campo) => campo switch
    {
        "codigo" => "código",
        "nombre" => "nombre",
        "cantidad" => "stock",
        "costo" => "costo",
        "precio" => "precio",
        "precioPorKilo" => "precio por kilo",
        "descripcion" => "descripción",
        "talle" => "talle",
        "usuario" => "usuario",
        "clave" => "contraseña",
        "email" => "mail",
        "nombreUsuario" => "usuario",
        "nombreLocal" => "nombre del local",
        "identificador" => "mail o usuario",
        "mensaje" => "mensaje",
        "correo" => "correo",
        "costoUsd" => "costo en dólares",
        "precioUsd" => "precio en dólares",
        _ => Separar(campo)
    };

    private static string Articulo(string etiqueta) =>
        etiqueta is "descripción" or "contraseña" ? "la" : "el";

    private static string Separar(string campo)
    {
        if (campo.Length == 0) return "dato";
        var letras = new List<char> { char.ToLowerInvariant(campo[0]) };
        for (var i = 1; i < campo.Length; i++)
        {
            if (char.IsUpper(campo[i])) letras.Add(' ');
            letras.Add(char.ToLowerInvariant(campo[i]));
        }
        return new string(letras.ToArray());
    }

    private static bool EsJson(string? tipo) =>
        tipo != null && tipo.Contains("json", StringComparison.OrdinalIgnoreCase);

    private static bool EsComplejo(Type tipo)
    {
        tipo = Nullable.GetUnderlyingType(tipo) ?? tipo;
        return tipo != typeof(string)
            && !tipo.IsPrimitive
            && tipo != typeof(decimal)
            && tipo != typeof(DateTime)
            && tipo != typeof(DateTimeOffset)
            && tipo != typeof(DateOnly)
            && tipo != typeof(Guid)
            && !tipo.IsEnum;
    }
}
