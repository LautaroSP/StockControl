using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using System.Globalization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using StockControl.Api;
using StockControl.Api.Auth;
using StockControl.Api.Avisos;
using StockControl.Api.Contratos;
using StockControl.Api.Fiscal;
using StockControl.Api.Datos;
using StockControl.Api.Demo;
using StockControl.Api.Importacion;
using StockControl.Api.Pagos;
using StockControl.Api.Tienda;
using StockControl.Dominio;

CargarEnvLocal();

var importar = args.Length >= 2 && args[0] == "import";

if (args.Length >= 1 && args[0] == "vapid")
{
    var (publica, privada) = ClavesVapid.Generar();
    Console.WriteLine($"WebPush__ClavePublica={publica}");
    Console.WriteLine($"WebPush__ClavePrivada={privada}");
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<SesionActual>();
builder.Services.AddScoped<AlcanceDatos>();
builder.Services.AddScoped<InterceptorAlcance>();
builder.Services.AddDbContext<AppDbContext>((sp, o) =>
{
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")
                ?? throw new InvalidOperationException("Falta ConnectionStrings:Default"));
    o.AddInterceptors(sp.GetRequiredService<InterceptorAlcance>());
});
builder.Services.AddSingleton<JwtServicio>();
builder.Services.AddSingleton<PasswordHasher<Usuario>>();
var proteccion = builder.Services.AddDataProtection();
var rutaClaves = builder.Configuration["DataProtection:Ruta"];
if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(rutaClaves))
    throw new InvalidOperationException("Falta DataProtection:Ruta");
if (!string.IsNullOrWhiteSpace(rutaClaves))
    proteccion.PersistKeysToFileSystem(new DirectoryInfo(rutaClaves));
builder.Services.AddHttpClient<ClienteMercadoPago>(c =>
{
    c.BaseAddress = new Uri("https://api.mercadopago.com/");
    c.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHttpClient<ClienteMercadoPagoLocal>(c =>
{
    c.BaseAddress = new Uri("https://api.mercadopago.com/");
    c.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.AddHttpClient("turnstile", c =>
{
    c.BaseAddress = new Uri("https://challenges.cloudflare.com/");
    c.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHttpClient("resend", c =>
{
    c.BaseAddress = new Uri("https://api.resend.com/");
    c.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHttpClient<ClienteOpenRouteService>(c =>
{
    c.BaseAddress = new Uri("https://api.heigit.org/");
    c.Timeout = TimeSpan.FromSeconds(8);
    c.DefaultRequestHeaders.UserAgent.ParseAdd(builder.Configuration["Nominatim:UserAgent"] ?? "TiendaCaja/1.0 (tienda de locales)");
    c.DefaultRequestHeaders.Accept.ParseAdd("application/json");
});
builder.Services.AddHttpClient<ClienteNominatim>(c =>
{
    c.BaseAddress = new Uri("https://nominatim.openstreetmap.org/");
    c.Timeout = TimeSpan.FromSeconds(10);
    c.DefaultRequestHeaders.UserAgent.ParseAdd(builder.Configuration["Nominatim:UserAgent"] ?? "TiendaCaja/1.0 (tienda de locales)");
    c.DefaultRequestHeaders.AcceptLanguage.ParseAdd("es");
});
builder.Services.AddHttpClient<ClienteOpenFoodFacts>(c =>
{
    c.BaseAddress = new Uri("https://world.openfoodfacts.org/");
    c.Timeout = TimeSpan.FromSeconds(30);
    c.DefaultRequestHeaders.UserAgent.ParseAdd(builder.Configuration["OpenFoodFacts:UserAgent"] ?? "TiendaCaja/1.0 (tienda de locales)");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient(EnviadorPush.Cliente, c => c.Timeout = TimeSpan.FromSeconds(10))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<ColaPush>();
builder.Services.AddSingleton<OpcionesArca>();
builder.Services.AddHttpClient(ClienteSoap.Cliente, c => c.Timeout = TimeSpan.FromSeconds(30))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<ClienteWsaa>();
builder.Services.AddSingleton<ClienteWsfe>();
builder.Services.AddSingleton<IClienteArca>(sp => sp.GetRequiredService<ClienteWsfe>());
builder.Services.AddHostedService<EnviadorPush>();
builder.Services.AddHostedService<VencedorPedidosTienda>();
builder.Services.AddHostedService<ConciliadorPedidosTienda>();
builder.Services.AddHostedService<ActualizadorDebitos>();
builder.Services.AddHostedService<ConciliadorAbonos>();
builder.Services.AddHostedService<StockControl.Api.Demo.LimpiadorDemo>();
builder.Services.AddSingleton(new AlmacenImagenes(
    builder.Configuration["Imagenes:Ruta"] ?? Path.Combine(builder.Environment.ContentRootPath, "datos", "imagenes")));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        var (clave, emisor, audiencia) = JwtServicio.Leer(builder.Configuration);
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidIssuer = emisor,
            ValidAudience = audiencia,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        o.MapInboundClaims = false;
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (ctx, _) =>
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (ctx.HttpContext.Request.Path.StartsWithSegments("/demo"))
            await ctx.HttpContext.Response.WriteAsync("Intentá más tarde.");
    };
    o.AddPolicy("api", ctx => ctx.User.FindFirst("sub")?.Value is string usuario
        ? RateLimitPartition.GetFixedWindowLimiter("u:" + usuario,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 300, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 })
        : RateLimitPartition.GetFixedWindowLimiter("ip:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "sin-ip"),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("login", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "sin-ip";
        return RateLimitPartition.GetFixedWindowLimiter("login:" + ip,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
    });
    o.AddPolicy("registro", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("recuperar", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(15), QueueLimit = 0 }));
    o.AddPolicy("contacto", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 3, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
    o.AddPolicy("tienda", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("tienda-pedidos", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
    o.AddPolicy("tienda-imagenes", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 600, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("openfoodfacts", _ => RateLimitPartition.GetFixedWindowLimiter(
        "openfoodfacts",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("nominatim", _ => RateLimitPartition.GetFixedWindowLimiter(
        "nominatim",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 1, Window = TimeSpan.FromSeconds(1), QueueLimit = 0 }));
    o.AddPolicy("demo", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromHours(1), QueueLimit = 0 }));
});
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardLimit = 1;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
    var redes = RedesProxy.Leer(builder.Configuration["Proxy:Redes"]);
    if (redes.Count == 0)
    {
        o.ForwardedHeaders = ForwardedHeaders.None;
        return;
    }

    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var red in redes)
    {
        var redIp = System.Net.IPNetwork.Parse(red);
        o.KnownNetworks.Add(new IPNetwork(redIp.BaseAddress, redIp.PrefixLength));
    }
});
var origenesCors = (builder.Configuration["Cors:Origenes"] ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
if (origenesCors.Length == 0)
    origenesCors = ["http://localhost:4200", "http://127.0.0.1:4200"];
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(origenesCors)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (importar)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var ruta = args[1];
    if (args.Length == 4 && args[2] == "--local" && int.TryParse(args[3], out var idLocalExistente))
    {
        await ImportadorSqlite.ImportarEnLocal(db, ruta, idLocalExistente);
        Console.WriteLine($"Importado en local {idLocalExistente}");
        return;
    }
    await db.Database.MigrateAsync();
    var nombre = args.Length > 2 ? args[2] : "Local importado";
    var usuario = args.Length > 3 ? args[3] : "dueno";
    var clave = Environment.GetEnvironmentVariable("IMPORT_CLAVE_DUENO")
                ?? builder.Configuration["IMPORT_CLAVE_DUENO"]
                ?? throw new InvalidOperationException("Falta IMPORT_CLAVE_DUENO");
    var id = await ImportadorSqlite.Importar(db, ruta, nombre, usuario, clave);
    Console.WriteLine($"Importado en local {id}");
    return;
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    var claveSeed = SemillaDesarrollo.Clave(builder.Configuration["SEED_CLAVE"]);
    if (claveSeed != null)
        await SemillaDesarrollo.Ejecutar(db, claveSeed);
    await AsegurarTelefonoVentas(db, builder.Configuration["Ventas:WhatsApp"]);
    await AsegurarEmailVentas(db);
    var almacenDemo = app.Services.GetRequiredService<AlmacenImagenes>();
    var origenDemo = Path.Combine(builder.Environment.ContentRootPath, "datos", "imagenes-demo");
    if (!Directory.Exists(origenDemo))
        origenDemo = Path.Combine(AppContext.BaseDirectory, "datos", "imagenes-demo");
    if (Directory.Exists(origenDemo))
    {
        Directory.CreateDirectory(almacenDemo.CarpetaDemoAbsoluta);
        foreach (var archivo in Directory.GetFiles(origenDemo, "*.webp"))
        {
            var destino = Path.Combine(almacenDemo.CarpetaDemoAbsoluta, Path.GetFileName(archivo));
            if (!File.Exists(destino)) File.Copy(archivo, destino);
        }
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(errores => errores.Run(async ctx =>
    {
        var error = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
        ctx.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("Errores")
            .LogError(error, "Error no controlado");
        ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
        ctx.Response.ContentType = "text/plain; charset=utf-8";
        await ctx.Response.WriteAsync("No se pudo completar la operación.");
    }));
}

app.UseForwardedHeaders();
app.UseRouting();

app.Use(async (ctx, next) =>
{
    if (!ctx.Request.Path.StartsWithSegments("/salud"))
    {
        await next();
        return;
    }

    ctx.Response.StatusCode = StatusCodes.Status200OK;
    ctx.Response.ContentType = "text/plain; charset=utf-8";
    if (!HttpMethods.IsHead(ctx.Request.Method))
        await ctx.Response.WriteAsync("ok");
});

app.UseCors();
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<MiddlewareSesion>();
app.UseMiddleware<StockControl.Api.Demo.RechazoDemo>();
app.Use(async (ctx, siguiente) =>
{
    if (ctx.Request.Path.StartsWithSegments("/admin"))
    {
        var sesion = ctx.RequestServices.GetRequiredService<SesionActual>();
        if (Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? ""))
        {
            var alcance = ctx.RequestServices.GetRequiredService<AlcanceDatos>();
            alcance.AbrirTodo();
            var db = ctx.RequestServices.GetRequiredService<AppDbContext>();
            await alcance.Aplicar(db.Database.GetDbConnection(), sesion);
        }
    }
    await siguiente(ctx);
});
app.UseRateLimiter();
app.Use(StockControl.Api.FiltroValidacion.Invocar);

app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["Referrer-Policy"] = "same-origin";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Content-Security-Policy"] = "frame-ancestors 'none'; default-src 'none'";
    if (!ctx.Request.Host.Host.Contains("localhost"))
        ctx.Response.Headers["Strict-Transport-Security"] = "max-age=31536000";
    await next();
});

const int maxPagina = 100;
const string ErrorMercadoPago = "No se pudo iniciar el pago. Probá de nuevo o contactá a ventas.";

app.MapDemo();

app.MapPost("/auth/login", async (LoginPedido pedido, AppDbContext db, PasswordHasher<Usuario> hasher, JwtServicio jwt) =>
{
    if (string.IsNullOrWhiteSpace(pedido.Usuario) || string.IsNullOrWhiteSpace(pedido.Clave))
        return Results.BadRequest("Usuario y clave son obligatorios.");
    var ahora = DateTimeOffset.UtcNow;
    var u = await db.Usuarios.IgnoreQueryFilters()
        .FirstOrDefaultAsync(x => x.NombreUsuario == pedido.Usuario);
    if (u == null || !u.Activo || ServicioLogin.EstaFrenado(u, ahora))
        return Results.Unauthorized();
    if (hasher.VerifyHashedPassword(u, u.HashClave, pedido.Clave) == PasswordVerificationResult.Failed)
    {
        ServicioLogin.RegistrarFallo(u, ahora);
        await db.SaveChangesAsync();
        return Results.Unauthorized();
    }
    if (!u.EmailConfirmado)
        return Results.BadRequest("Confirmá el mail antes de entrar. Revisá la bandeja.");
    ServicioLogin.RegistrarAcierto(u);
    await db.SaveChangesAsync();
    return Results.Ok(new
    {
        token = jwt.Emitir(u, null),
        rol = u.Rol,
        nombre = string.IsNullOrWhiteSpace(u.Nombre) ? u.NombreUsuario : u.Nombre,
        terminosVigentes = !ServicioTerminos.DebeAceptar(u.Rol) || ServicioTerminos.Vigente(u)
    });
}).RequireRateLimiting("login");

app.MapPost("/auth/recuperar", async (RecuperarClavePedido pedido, AppDbContext db, IConfiguration config, IHttpClientFactory clientes, ILoggerFactory logs) =>
{
    var apiKey = config["Correo:ApiKey"];
    var desde = config["Correo:Desde"];
    var urlWeb = config["App:UrlWeb"];
    if (!ServicioConfirmacionCorreo.HayQueConfirmar(apiKey, desde, urlWeb))
        return Results.BadRequest("Hoy no podemos mandar mails. Escribinos desde Contacto.");
    var buscado = pedido.Identificador.Trim();
    var mail = buscado.ToLowerInvariant();
    var usuario = await db.Usuarios.IgnoreQueryFilters()
        .FirstOrDefaultAsync(u => u.NombreUsuario == buscado || u.Email.ToLower() == mail);
    var token = ServicioRecuperarClave.Iniciar(usuario, DateTimeOffset.UtcNow);
    if (token != null)
    {
        await db.SaveChangesAsync();
        var enlace = urlWeb!.TrimEnd('/') + "/recuperar?token=" + token;
        var texto = $"Abrí este link para elegir una contraseña nueva. Vence en {ServicioRecuperarClave.MinutosDeVigencia} minutos.\n\n{enlace}\n\nSi no lo pediste, ignorá este mail: tu contraseña sigue igual.\n";
        if (!await EnviarCorreo(clientes, apiKey!, desde!, usuario!.Email, "Recuperar la contraseña de TiendaCaja", texto))
            logs.CreateLogger("Correo").LogWarning("No se pudo mandar el mail de recuperación del usuario {IdUsuario}", usuario.Id);
    }
    return Results.Ok(new { mensaje = ServicioRecuperarClave.Respuesta });
}).RequireRateLimiting("recuperar");

app.MapPost("/auth/recuperar/clave", async (NuevaClavePedido pedido, AppDbContext db, PasswordHasher<Usuario> hasher) =>
{
    var hash = ServicioConfirmacionCorreo.Hash(pedido.Token);
    var usuario = await db.Usuarios.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.TokenRecuperacion == hash);
    var rechazo = ServicioRecuperarClave.Rechazo(pedido.Token, usuario, DateTimeOffset.UtcNow);
    if (rechazo != null) return Results.BadRequest(rechazo);
    try
    {
        ServicioRecuperarClave.ExigirClave(pedido.Clave);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    usuario!.HashClave = hasher.HashPassword(usuario, pedido.Clave);
    ServicioRecuperarClave.Completar(usuario);
    await db.SaveChangesAsync();
    return Results.Ok(new { cambiada = true });
}).RequireRateLimiting("recuperar");

app.MapGet("/auth/terminos", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdUsuario == null) return Results.Unauthorized();
    if (!ServicioTerminos.DebeAceptar(sesion.Rol)) return Results.Ok(new { vigente = true });
    var usuario = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == sesion.IdUsuario);
    if (usuario == null) return Results.Unauthorized();
    return Results.Ok(new { vigente = ServicioTerminos.Vigente(usuario) });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/auth/terminos", async (AceptarTerminosPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdUsuario == null) return Results.Unauthorized();
    if (!ServicioTerminos.DebeAceptar(sesion.Rol)) return Results.Ok(new { vigente = true });
    try
    {
        ServicioTerminos.Exigir(pedido.Acepta);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == sesion.IdUsuario);
    if (usuario == null) return Results.Unauthorized();
    ServicioTerminos.Marcar(usuario, DateTimeOffset.UtcNow);
    await db.SaveChangesAsync();
    return Results.Ok(new { vigente = true });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/registro/captcha", (IConfiguration config, IWebHostEnvironment env) =>
{
    var claves = ClavesCaptcha(config, env);
    return Results.Ok(new { siteKey = claves?.SiteKey });
}).RequireRateLimiting("api");

app.MapPost("/registro", async (RegistroCuentaPedido pedido, HttpContext http, AppDbContext db, AlcanceDatos alcance, PasswordHasher<Usuario> hasher, JwtServicio jwt, IConfiguration config, IWebHostEnvironment env, IHttpClientFactory clientes) =>
{
    if (!string.IsNullOrEmpty(pedido.Sitio)) return Results.Ok();
    if (ClavesCaptcha(config, env) is { } captcha)
    {
        var falta = ServicioCaptcha.Falta(pedido.Captcha);
        if (falta != null) return Results.BadRequest(falta);
        var ok = await CaptchaValido(clientes, captcha.Secreto, pedido.Captcha!, http.Connection.RemoteIpAddress?.ToString());
        if (!ok) return Results.BadRequest("No pudimos comprobar el captcha. Probá de nuevo.");
    }
    try
    {
        ServicioRegistro.Validar(pedido, pedido.Clave);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    var (dueno, local) = ServicioRegistro.Armar(pedido, DateTimeOffset.UtcNow);
    alcance.AbrirTodo();
    if (await db.Usuarios.IgnoreQueryFilters().AnyAsync(u => u.NombreUsuario == dueno.NombreUsuario || u.Email == dueno.Email))
        return Results.Conflict("Ya existe una cuenta con ese usuario o mail.");
    dueno.HashClave = hasher.HashPassword(dueno, pedido.Clave);
    var apiKey = config["Correo:ApiKey"];
    var desde = config["Correo:Desde"];
    var urlWeb = config["App:UrlWeb"];
    var confirmar = ServicioConfirmacionCorreo.HayQueConfirmar(apiKey, desde, urlWeb);
    string? tokenPlano = null;
    if (confirmar)
    {
        tokenPlano = ServicioConfirmacionCorreo.NuevoToken();
        dueno.EmailConfirmado = false;
        dueno.TokenConfirmacion = ServicioConfirmacionCorreo.Hash(tokenPlano);
        dueno.VenceConfirmacion = DateTimeOffset.UtcNow.AddHours(ServicioConfirmacionCorreo.HorasDeVigencia);
    }

    await using var transaccion = await db.Database.BeginTransactionAsync();
    db.Locales.Add(local);
    db.Usuarios.Add(dueno);
    await db.SaveChangesAsync();
    db.UsuarioLocales.Add(new UsuarioLocal { IdUsuario = dueno.Id, IdLocal = local.IdLocal });
    db.MetodosPago.AddRange(ServicioRegistro.MediosIniciales.Select(m => new MetodoPago { IdLocal = local.IdLocal, Descripcion = m }));
    await db.SaveChangesAsync();
    if (confirmar)
    {
        var enlace = urlWeb!.TrimEnd('/') + "/confirmar?token=" + tokenPlano;
        if (!await EnviarConfirmacion(clientes, apiKey!, desde!, dueno.Email, enlace))
        {
            await transaccion.RollbackAsync();
            return Results.BadRequest("No pudimos enviar el mail de confirmación. Probá de nuevo.");
        }
    }
    await transaccion.CommitAsync();
    if (confirmar)
        return Results.Ok(new { pendiente = true });
    return Results.Ok(new { token = jwt.Emitir(dueno, null), rol = dueno.Rol, nombre = dueno.Nombre, terminosVigentes = true });
}).RequireRateLimiting("registro");

app.MapPost("/registro/confirmar", async (ConfirmarCorreoPedido pedido, AppDbContext db) =>
{
    var hash = ServicioConfirmacionCorreo.Hash(pedido.Token ?? "");
    var usuario = await db.Usuarios.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.TokenConfirmacion == hash);
    var rechazo = ServicioConfirmacionCorreo.Rechazo(pedido.Token, usuario?.TokenConfirmacion, usuario?.VenceConfirmacion, DateTimeOffset.UtcNow);
    if (usuario == null || rechazo != null)
        return Results.BadRequest(rechazo ?? "El enlace no sirve. Registrate de nuevo.");
    ServicioConfirmacionCorreo.Confirmar(usuario);
    await db.SaveChangesAsync();
    return Results.Ok(new { confirmado = true });
}).RequireRateLimiting("registro");

app.MapGet("/locales", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdUsuario == null) return Results.Unauthorized();
    var ids = await db.UsuarioLocales.Where(x => x.IdUsuario == sesion.IdUsuario).Select(x => x.IdLocal).ToListAsync();
    var locales = await db.Locales.Where(l => ids.Contains(l.IdLocal) && l.Activo).OrderBy(l => l.Nombre).ToListAsync();
    var ahora = DateTimeOffset.UtcNow;
    var planes = await ConsultaPlanes.Todos(db);
    var precio = ServicioPlanes.PrecioDeLista(planes);
    var pagos = locales.Count(l => l.EstadoAbono != ServicioAbono.Pendiente);
    return Results.Ok(new
    {
        totalMensual = pagos * precio,
        precioMensual = precio,
        items = locales.Select(l =>
        {
            var abono = ServicioAbono.Estado(l, ahora);
            return new { l.IdLocal, l.Nombre, abono.Estado, abono.Vence, abono.DiasRestantes, abono.PuedeOperarCaja, debito = l.EstadoSuscripcion, l.ConfiguracionGuardada };
        })
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/locales/contratar", async (ContratarLocalPedido pedido, AppDbContext db, AlcanceDatos alcance, SesionActual sesion, ClienteMercadoPago mp, ILoggerFactory logs, IConfiguration config) =>
{
    if (sesion.IdUsuario == null) return Results.Unauthorized();
    if (sesion.Rol != Roles.Dueno) return Results.Forbid();
    try
    {
        ServicioTerminos.Exigir(pedido.AceptaTerminos);
        var local = ServicioAdmin.ContratarLocal(pedido.Nombre);
        alcance.AbrirTodo();
        await alcance.Aplicar(db.Database.GetDbConnection(), sesion);
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var dueno = await db.Usuarios.FirstAsync(u => u.Id == sesion.IdUsuario);
        ServicioTerminos.Marcar(dueno, DateTimeOffset.UtcNow);
        db.Locales.Add(local);
        await db.SaveChangesAsync();
        db.UsuarioLocales.Add(new UsuarioLocal { IdUsuario = sesion.IdUsuario.Value, IdLocal = local.IdLocal });
        db.MetodosPago.AddRange(ServicioRegistro.MediosIniciales.Select(m => new MetodoPago { IdLocal = local.IdLocal, Descripcion = m }));
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return await EmitirPagoContratacion(local, db, mp, logs, config, pedido.IdPlan);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/locales/{id:int}/contratar/pago", async (int id, ElegirPlanPedido pedido, AppDbContext db, SesionActual sesion, ClienteMercadoPago mp, ILoggerFactory logs, IConfiguration config) =>
{
    if (sesion.IdUsuario == null) return Results.Unauthorized();
    if (sesion.Rol != Roles.Dueno) return Results.Forbid();
    var propio = await db.UsuarioLocales.AnyAsync(x => x.IdUsuario == sesion.IdUsuario && x.IdLocal == id);
    if (!propio) return Results.Forbid();
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == id && l.Activo);
    if (local == null) return Results.NotFound();
    if (local.EstadoAbono != ServicioAbono.Pendiente)
        return Results.BadRequest("Ese local ya no está esperando el pago.");
    return await EmitirPagoContratacion(local, db, mp, logs, config, pedido.IdPlan);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/locales/actual/abono", async (AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == sesion.IdLocal);
    if (local == null) return Results.NotFound();
    var ahora = DateTimeOffset.UtcNow;
    var abono = ServicioAbono.Estado(local, ahora);
    var pagoPendiente = await AbonoPendiente(db, ahora) != null;
    var email = await db.Usuarios.IgnoreQueryFilters().Where(u => u.Id == sesion.IdUsuario).Select(u => u.Email).FirstOrDefaultAsync();
    var deudas = await db.GestionesTienda.AsNoTracking().Where(g => g.Estado == GestionTienda.Pendiente).ToListAsync();
    var planes = await ConsultaPlanes.Todos(db);
    var cobrados = await ConsultaPlanes.Aprobados(db, local.IdLocal);
    var mensual = planes.FirstOrDefault(p => p.Tipo == PlanAbono.Mensual);
    var mesesMensual = mensual == null ? 0 : ServicioPlanes.MesesCobrados(cobrados, mensual);
    var precioMes = mensual == null ? ServicioAbono.PrecioMensual : ServicioPlanes.Importe(mensual, mesesMensual);
    var opciones = planes
        .Where(p => ServicioPlanes.SeOfrece(p, ServicioPlanes.MesesCobrados(cobrados, p)))
        .Select(p => ServicioPlanes.Opcion(p, ServicioPlanes.MesesCobrados(cobrados, p)))
        .ToList();
    var pactado = await db.PreciosPactados.IgnoreQueryFilters()
        .Where(p => p.IdLocal == local.IdLocal && p.HastaVence > ahora)
        .OrderBy(p => p.HastaVence)
        .FirstOrDefaultAsync();
    var descuentos = await db.DescuentosAbono.IgnoreQueryFilters()
        .Where(d => d.IdLocal == local.IdLocal && d.Estado == DescuentoAbono.Pendiente)
        .OrderBy(d => d.Creado)
        .ToListAsync();
    var descuento = ServicioCortes.Siguiente(descuentos);
    CorteServicio? corte = null;
    if (descuento != null)
        corte = await db.CortesServicio.AsNoTracking().FirstOrDefaultAsync(c => c.Id == descuento.IdCorte);
    return Results.Ok(new
    {
        abono.Estado,
        abono.Vence,
        abono.Limite,
        abono.DiasRestantes,
        abono.PuedeOperarCaja,
        abono.EnGracia,
        pagoPendiente,
        debito = local.EstadoSuscripcion,
        renueva = local.Renueva,
        email = email ?? "",
        precioMensual = precioMes,
        precioDebito = precioMes,
        precioIntroductorio = mensual != null && ServicioPlanes.PrecioIntroductorio(mensual, mesesMensual),
        opciones,
        ventasWhatsApp = UrlContacto(await TelefonoVentas(db), $"Hola, quiero reactivar el local {local.Nombre}."),
        gestionPendiente = deudas.Sum(d => d.Importe),
        gestionPedidos = deudas.Count,
        gestionLimite = deudas.Count == 0 ? (DateTimeOffset?)null : deudas.Min(d => ServicioGestionTienda.Limite(d)),
        gestionVencida = ServicioGestionTienda.CierraTienda(deudas, ahora),
        pagoGestionPendiente = await AbonoGestionPendiente(db, ahora) != null,
        precioPactado = pactado?.Importe,
        precioPactadoHasta = pactado?.HastaVence,
        descuentoPendiente = descuento == null ? null : new
        {
            descuento.Porcentaje,
            inicio = corte?.Inicio,
            fin = corte?.Fin,
            corte?.Descripcion
        }
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/locales/actual/abono/pagar", async (ElegirPlanPedido pedido, AppDbContext db, SesionActual sesion, ClienteMercadoPago mp, ILoggerFactory logs) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    (PlanAbono plan, decimal importe, int meses, DescuentoAbono? descuento) elegido;
    try
    {
        ServicioAbono.ValidarPagoManual(local);
        elegido = await ConsultaPlanes.Resolver(db, local.IdLocal, pedido.IdPlan);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    var ahora = DateTimeOffset.UtcNow;
    if (elegido.importe <= 0 && elegido.descuento != null)
    {
        var gratis = ServicioAbono.AcreditarCompensacion(local, ahora, elegido.plan.Id, ServicioCortes.Importe(elegido.descuento, elegido.plan, ServicioPlanes.Importe(elegido.plan, 0)));
        db.Abonos.Add(gratis);
        await db.SaveChangesAsync();
        ServicioCortes.Usar(elegido.descuento, gratis, ahora);
        await db.SaveChangesAsync();
        return Results.Ok(new { urlPago = (string?)null, compensado = true });
    }
    var pendiente = await AbonoPendiente(db, ahora);
    if (pendiente != null && pendiente.IdPlan == elegido.plan.Id && pendiente.Importe == elegido.importe)
        return Results.Ok(new { urlPago = pendiente.UrlPago });
    if (pendiente != null)
    {
        pendiente.Estado = Abono.Rechazado;
        await db.SaveChangesAsync();
    }
    var abono = ServicioAbono.NuevoAbono(local.IdLocal, Abono.OrigenMp, ahora, elegido.importe, elegido.meses, elegido.plan.Id);
    if (elegido.descuento != null)
        abono.Descuento = ServicioCortes.Importe(elegido.descuento, elegido.plan, elegido.importe);
    db.Abonos.Add(abono);
    await db.SaveChangesAsync();
    try
    {
        var preferencia = await mp.CrearPreferencia(abono, local.Nombre);
        abono.IdPreferenciaMp = preferencia.Id;
        abono.UrlPago = preferencia.UrlPago;
        await db.SaveChangesAsync();
        return Results.Ok(new { urlPago = abono.UrlPago });
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo crear la preferencia del abono {IdAbono}", abono.Id);
        abono.Estado = Abono.Rechazado;
        await db.SaveChangesAsync();
        return Results.Json(ErrorMercadoPago, statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/locales/actual/abono/gestion", async (AppDbContext db, SesionActual sesion, ClienteMercadoPago mp, ILoggerFactory logs) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    var ahora = DateTimeOffset.UtcNow;
    var vigente = await AbonoGestionPendiente(db, ahora);
    if (vigente != null) return Results.Ok(new { urlPago = vigente.UrlPago });

    var corte = ahora.AddMinutes(-30);
    var viejos = await db.Abonos
        .Where(a => a.Estado == Abono.Pendiente && a.Origen == Abono.OrigenGestion && a.FechaCreacion <= corte)
        .ToListAsync();
    if (viejos.Count > 0)
    {
        var ids = viejos.Select(a => a.Id).ToList();
        var reservadas = await db.GestionesTienda.Where(g => g.IdAbono != null && ids.Contains(g.IdAbono.Value)).ToListAsync();
        foreach (var viejo in viejos)
            ServicioGestionTienda.RechazarPreferencia(viejo);
        ServicioGestionTienda.Liberar(reservadas);
        await db.SaveChangesAsync();
    }

    var deudas = await db.GestionesTienda.Where(g => g.Estado == GestionTienda.Pendiente && g.IdAbono == null).ToListAsync();
    Abono abono;
    try
    {
        abono = ServicioGestionTienda.NuevoCobro(local.IdLocal, deudas, ahora);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    db.Abonos.Add(abono);
    await db.SaveChangesAsync();
    ServicioGestionTienda.Reservar(deudas, abono.Id);
    try
    {
        var preferencia = await mp.CrearPreferencia(abono, local.Nombre);
        abono.IdPreferenciaMp = preferencia.Id;
        abono.UrlPago = preferencia.UrlPago;
        await db.SaveChangesAsync();
        return Results.Ok(new { urlPago = abono.UrlPago });
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo crear la preferencia de la gestión {IdAbono}", abono.Id);
        abono.Estado = Abono.Rechazado;
        ServicioGestionTienda.Liberar(deudas);
        await db.SaveChangesAsync();
        return Results.Json(ErrorMercadoPago, statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/locales/actual/abono/debito", async (DebitoPedido pedido, AppDbContext db, SesionActual sesion, ClienteMercadoPago mp, ILoggerFactory logs) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var mail = pedido.MailPagador?.Trim().ToLowerInvariant() ?? "";
    if (mail.Length > 200 || !ServicioRegistro.EsMail(mail)) return Results.BadRequest("El mail de Mercado Pago no es válido.");
    var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    if (local.EstadoSuscripcion == ServicioAbono.DebitoActivo) return Results.Conflict("El débito automático ya está activo.");
    try
    {
        if (local.IdSuscripcionMp != null && local.EstadoSuscripcion is ServicioAbono.DebitoPendiente or ServicioAbono.DebitoPausado)
            await mp.CancelarSuscripcion(local.IdSuscripcionMp);
        var (_, importe, _, _) = await ConsultaPlanes.Resolver(db, local.IdLocal, 0);
        var suscripcion = await mp.CrearSuscripcion(local, mail, ServicioAbono.InicioDebito(local, DateTimeOffset.UtcNow), importe);
        local.IdSuscripcionMp = suscripcion.Id;
        local.EstadoSuscripcion = ServicioAbono.DebitoPendiente;
        local.Renueva = true;
        await db.SaveChangesAsync();
        return Results.Ok(new { urlPago = suscripcion.UrlPago });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo crear la suscripción del local {IdLocal}", local.IdLocal);
        return Results.Json(ErrorMercadoPago, statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/locales/actual/abono/debito", async (AppDbContext db, SesionActual sesion, ClienteMercadoPago mp, ILoggerFactory logs) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    if (local.IdSuscripcionMp == null || local.EstadoSuscripcion is ServicioAbono.SinDebito or ServicioAbono.DebitoCancelado)
        return Results.BadRequest("No hay débito automático para cancelar.");
    try
    {
        await mp.CancelarSuscripcion(local.IdSuscripcionMp);
        local.EstadoSuscripcion = ServicioAbono.DebitoCancelado;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo cancelar la suscripción del local {IdLocal}", local.IdLocal);
        return Results.Json("No se pudo cancelar el débito. Probá de nuevo.", statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/locales/actual/avisos-precio", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!ServicioTerminos.DebeAceptar(sesion.Rol)) return Results.Ok(Array.Empty<object>());
    var local = await db.Locales.AsNoTracking().FirstAsync(l => l.IdLocal == sesion.IdLocal);
    var pactados = await db.PreciosPactados.IgnoreQueryFilters().Where(p => p.IdLocal == local.IdLocal).ToListAsync();
    if (pactados.Count == 0) return Results.Ok(Array.Empty<object>());
    var ids = pactados.Select(p => p.IdCambio).Distinct().ToList();
    var cambios = await db.CambiosPrecio.AsNoTracking().Where(c => ids.Contains(c.Id)).ToListAsync();
    var lecturas = await db.LecturasCambioPrecio.AsNoTracking()
        .Where(l => l.IdLocal == local.IdLocal && l.IdUsuario == sesion.IdUsuario)
        .ToListAsync();
    var planes = await ConsultaPlanes.Todos(db);
    return Results.Ok(ServicioCambioPrecio.Pendientes(cambios, pactados, lecturas, planes, local, sesion.IdUsuario ?? 0, sesion.Rol));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/locales/actual/avisos-precio/{id:int}/leido", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null || sesion.IdUsuario == null) return Results.BadRequest("Elegí un local.");
    if (!ServicioTerminos.DebeAceptar(sesion.Rol)) return Results.Forbid();
    var existe = await db.PreciosPactados.IgnoreQueryFilters()
        .AnyAsync(p => p.IdLocal == sesion.IdLocal && p.IdCambio == id);
    if (!existe) return Results.NotFound();
    if (await db.LecturasCambioPrecio.AnyAsync(l => l.IdCambio == id && l.IdUsuario == sesion.IdUsuario && l.IdLocal == sesion.IdLocal))
        return Results.Ok(new { leido = true });
    db.LecturasCambioPrecio.Add(ServicioCambioPrecio.Confirmar(id, sesion.IdUsuario.Value, sesion.IdLocal.Value, DateTimeOffset.UtcNow));
    await db.SaveChangesAsync();
    return Results.Ok(new { leido = true });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/locales/actual/abono/pagos", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var items = await db.Abonos.AsNoTracking()
        .Where(a => a.Estado == Abono.Aprobado || a.Estado == Abono.Reembolsado)
        .OrderByDescending(a => a.FechaAcreditacion ?? a.FechaCreacion)
        .Take(24)
        .Select(a => new { a.Id, a.Importe, a.Descuento, a.Meses, a.Origen, a.IdPagoMp, a.FechaAcreditacion, a.IdPlan })
        .ToListAsync();
    return Results.Ok(items);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/locales/actual/abono/pagos/{id:int}/constancia", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.AsNoTracking().FirstAsync(l => l.IdLocal == sesion.IdLocal);
    var abono = await db.Abonos.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
    if (abono == null) return Results.NotFound();
    try
    {
        var plan = abono.IdPlan is { } idPlan
            ? await db.PlanesAbono.AsNoTracking().FirstOrDefaultAsync(p => p.Id == idPlan)
            : null;
        return Results.Ok(ServicioConstanciaAbono.Armar(abono, local, plan));
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/locales/actual/abono/baja", async (AppDbContext db, SesionActual sesion, ClienteMercadoPago mp, ILoggerFactory logs) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    if (local.IdSuscripcionMp != null && local.EstadoSuscripcion is not (ServicioAbono.SinDebito or ServicioAbono.DebitoCancelado))
    {
        try
        {
            await mp.CancelarSuscripcion(local.IdSuscripcionMp);
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
        {
            logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo cancelar la suscripción al dar de baja el local {IdLocal}", local.IdLocal);
            return Results.Json("No se pudo cancelar el débito. Probá de nuevo.", statusCode: StatusCodes.Status502BadGateway);
        }
    }
    ServicioAbono.DarDeBaja(local);
    await db.SaveChangesAsync();
    return Results.Ok(new { renueva = local.Renueva, vence = local.Vence });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/mercadopago/webhook", async (HttpRequest req, AppDbContext db, AlcanceDatos alcance, SesionActual sesion, ClienteMercadoPago mp, ClienteMercadoPagoLocal mpLocal, IDataProtectionProvider proteccion, IConfiguration config, ColaPush cola, ILoggerFactory logs) =>
{
    var log = logs.CreateLogger("MercadoPago");
    string? tipo = req.Query["type"], id = req.Query["data.id"];
    if (string.IsNullOrEmpty(tipo)) tipo = req.Query["topic"];
    if (string.IsNullOrEmpty(id)) id = req.Query["id"];
    if (string.IsNullOrEmpty(tipo) || string.IsNullOrEmpty(id))
    {
        try
        {
            using var cuerpo = await JsonDocument.ParseAsync(req.Body);
            var raiz = cuerpo.RootElement;
            if (string.IsNullOrEmpty(tipo) && raiz.TryGetProperty("type", out var t)) tipo = t.ToString();
            if (string.IsNullOrEmpty(id) && raiz.TryGetProperty("data", out var d) && d.TryGetProperty("id", out var i)) id = i.ToString();
        }
        catch (JsonException)
        {
            return Results.BadRequest();
        }
    }
    if (!FirmaWebhook.EsValida(req.Headers["x-signature"], req.Headers["x-request-id"], id, config["MercadoPago:WebhookSecret"] ?? "")
        && !FirmaWebhook.EsValida(req.Headers["x-signature"], req.Headers["x-request-id"], id, config["MercadoPago:WebhookSecretMostrador"] ?? "")
        && !FirmaWebhook.EsValida(req.Headers["x-signature"], req.Headers["x-request-id"], id, config["MercadoPago:WebhookSecretPoint"] ?? ""))
    {
        log.LogWarning("Aviso {Tipo} {Id} rechazado: firma inválida", tipo, id);
        return Results.Unauthorized();
    }
    if (string.IsNullOrEmpty(id) || id.Length > 64) return Results.Ok();
    alcance.AbrirTodo();
    try
    {
        if (tipo == "order")
        {
            await CobrosMercadoPagoApp.AplicarAviso(db, mpLocal, proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito), config, id);
            return Results.Ok();
        }
        if (tipo == "payment" && int.TryParse(req.Query["tienda"], out var idLocalTienda))
        {
            await PagosPedidoTienda.AplicarAviso(db, sesion, mpLocal, proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito),
                config, cola, log, idLocalTienda, id);
            return Results.Ok();
        }
        if (tipo == "payment"
            && await PagosPedidoTienda.AplicarAvisoSinLocal(db, sesion, mpLocal, proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito),
                config, cola, log, id))
            return Results.Ok();
        await AvisosMercadoPago.Procesar(tipo, id, db, mp);
        return Results.Ok();
    }
    catch (ErrorNegocio ex)
    {
        log.LogWarning("Aviso {Tipo} {Id} ignorado: {Motivo}", tipo, id, ex.Message);
        return Results.Ok();
    }
    catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" })
    {
        log.LogWarning("Aviso {Tipo} {Id} ya procesado", tipo, id);
        return Results.Ok();
    }
}).RequireRateLimiting("api");

app.MapPost("/locales/{id:int}/entrar", async (int id, AppDbContext db, SesionActual sesion, JwtServicio jwt) =>
{
    if (sesion.IdUsuario == null) return Results.Unauthorized();
    var ok = await db.UsuarioLocales.AnyAsync(x => x.IdUsuario == sesion.IdUsuario && x.IdLocal == id);
    if (!ok) return Results.Forbid();
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == id);
    if (local == null || !local.Activo) return Results.BadRequest("Ese local está desactivado.");
    if (local.EstadoAbono == ServicioAbono.Pendiente)
        return Results.BadRequest("Este local se habilita cuando se acredite el pago.");
    var u = await db.Usuarios.IgnoreQueryFilters().FirstAsync(x => x.Id == sesion.IdUsuario);
    return Results.Ok(new { token = jwt.Emitir(u, id), local.ConfiguracionGuardada });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/productos", async (AppDbContext db, SesionActual sesion, [AsParameters] FiltroProductos filtro, int pagina = 1, int tamano = 50) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    tamano = Math.Clamp(tamano, 1, maxPagina);
    pagina = Math.Max(1, pagina);
    var umbral = await UmbralStockBajo(db);
    var permisoPrecio = (await db.Configuracion.FirstOrDefaultAsync(c => c.Clave == "EmpleadoPuedeModificarPrecios"))?.Valor == "1";
    var consulta = FiltrarProductos(db.Productos, filtro, umbral, db).OrderBy(p => p.Nombre);
    var total = await consulta.CountAsync();
    var items = await consulta.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
    var idsPagina = items.Select(p => p.Id).ToList();
    var tallesPagina = await db.TallesProducto.AsNoTracking()
        .Where(t => idsPagina.Contains(t.IdProducto))
        .OrderBy(t => t.Orden).ThenBy(t => t.Id)
        .ToListAsync();
    var grupos = await db.GrupoProductos.AsNoTracking().ToDictionaryAsync(g => g.IdGrupoProducto);
    var nombresCategoria = await db.Categorias.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Nombre);
    var permisoStock = (await db.Configuracion.AsNoTracking().FirstOrDefaultAsync(c => c.Clave == Permisos.ClaveEmpleadoPuedeSumarStock))?.Valor == "1";
    return Results.Ok(new
    {
        total,
        pagina,
        tamano,
        umbralStockBajo = umbral,
        puedeModificarPrecio = Permisos.EsDuenoOperativo(sesion.Rol ?? "") || Permisos.PuedeModificarPrecioEmpleado(sesion.Rol ?? "", permisoPrecio),
        puedeSumarStock = Permisos.PuedeSumarStock(sesion.Rol ?? "", permisoStock),
        items = items.Select(p => new
        {
            p.Id,
            p.IdLocal,
            p.Codigo,
            p.Nombre,
            p.Cantidad,
            Costo = Permisos.CostoVisible(sesion.Rol ?? "", p.Costo),
            p.Precio,
            p.ProductoSector,
            p.PrecioPorKilo,
            p.IdGrupoProducto,
            p.FechaModificacion,
            p.UsuarioModificacion,
            p.Publicado,
            p.Destacado,
            p.Descripcion,
            p.EsIndumentaria,
            p.TipoTalle,
            p.EnDolares,
            p.CostoUsd,
            p.PrecioUsd,
            talles = tallesPagina.Where(t => t.IdProducto == p.Id)
                .Select(t => new { t.Id, t.IdProducto, t.Talle, t.Cantidad, t.Codigo, t.Orden })
                .ToList(),
            publicable = ServicioCatalogoTienda.PuedePublicar(p),
            nombreGrupo = p.IdGrupoProducto == 0
                ? null
                : grupos.GetValueOrDefault(p.IdGrupoProducto)?.NombreGrupo,
            p.IdCategoria,
            nombreCategoria = ServicioCategorias.Efectiva(p, grupos.GetValueOrDefault(p.IdGrupoProducto)) is int idCategoria
                ? nombresCategoria.GetValueOrDefault(idCategoria)
                : null,
            categoriaDelGrupo = p.IdCategoria == null && grupos.GetValueOrDefault(p.IdGrupoProducto)?.IdCategoria != null
        })
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/productos", async (ProductoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeCrearProducto(sesion.Rol ?? "")) return Results.Forbid();
    if (string.IsNullOrWhiteSpace(pedido.Codigo) || string.IsNullOrWhiteSpace(pedido.Nombre))
    {
        var faltan = new List<ErrorCampo>();
        if (string.IsNullOrWhiteSpace(pedido.Codigo)) faltan.Add(new ErrorCampo { Campo = "codigo", Mensaje = "Falta el código." });
        if (string.IsNullOrWhiteSpace(pedido.Nombre)) faltan.Add(new ErrorCampo { Campo = "nombre", Mensaje = "Falta el nombre." });
        return Results.Json(new { errores = faltan }, statusCode: StatusCodes.Status400BadRequest);
    }
    if (await db.Productos.AnyAsync(p => p.Codigo == pedido.Codigo))
        return Results.Conflict("Ya existe un producto con ese código.");
    var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    var config = await LeerConfiguracionLocal(db, local);
    var tieneGrupo = pedido.IdGrupoProducto is int idGrupo && idGrupo > 0;
    var p = new Producto
    {
        IdLocal = sesion.IdLocal.Value,
        Codigo = pedido.Codigo,
        Nombre = pedido.Nombre,
        Cantidad = pedido.ProductoSector ? 0 : pedido.Cantidad,
        Costo = pedido.Costo,
        Precio = PrecioVenta.PrecioAlCrear(pedido.Costo, pedido.Precio, pedido.ProductoSector, tieneGrupo, config.FactorGanancia, config.Iva),
        ProductoSector = pedido.ProductoSector,
        PrecioPorKilo = Math.Round(Math.Max(0, pedido.PrecioPorKilo), 2),
        EnDolares = pedido.EnDolares,
        CostoUsd = pedido.CostoUsd,
        PrecioUsd = pedido.PrecioUsd,
        FechaModificacion = DateTimeOffset.UtcNow,
        UsuarioModificacion = sesion.NombreUsuario ?? "sistema"
    };
    try
    {
        if (p.EnDolares)
        {
            var localUsd = await db.Locales.AsNoTracking().FirstAsync(l => l.IdLocal == sesion.IdLocal);
            ServicioPreciosDolares.AplicarAProducto(p, localUsd.CotizacionDolar);
        }
        p.GananciaIndividual = PrecioVenta.EsGananciaIndividual(p.Costo, p.Precio, p.ProductoSector, tieneGrupo, config.FactorGanancia, config.Iva);
        p.Descripcion = ServicioCatalogoTienda.NormalizarDescripcion(pedido.Descripcion);
        if (pedido.IdGrupoProducto is int idG && idG > 0)
        {
            var g = await db.GrupoProductos.FirstOrDefaultAsync(x => x.IdGrupoProducto == idG);
            if (g == null) return Results.BadRequest("El grupo no existe.");
            ServicioGrupo.Asignar(p, g, sesion.NombreUsuario ?? "sistema");
        }
        if (pedido.IdCategoria is int idCategoria)
            ServicioCategorias.Asignar(p, await CategoriaElegida(db, idCategoria), sesion.NombreUsuario ?? "sistema");
        var deseados = new List<TalleProducto>();
        if (pedido.EsIndumentaria)
        {
            p.EsIndumentaria = true;
            p.TipoTalle = pedido.TipoTalle;
            deseados = pedido.Talles.Select(tp => new TalleProducto
            {
                IdLocal = sesion.IdLocal.Value,
                Talle = tp.Talle,
                Cantidad = tp.Cantidad,
                Codigo = tp.Codigo,
                Orden = tp.Orden
            }).ToList();
            var productosDelLocal = await db.Productos.AsNoTracking().ToListAsync();
            var restoTalles = await db.TallesProducto.AsNoTracking().ToListAsync();
            ServicioTalles.Validar(p, deseados, productosDelLocal, restoTalles);
            ServicioTalles.SincronizarStock(p, deseados);
        }
        db.Productos.Add(p);
        await db.SaveChangesAsync();
        if (deseados.Count > 0)
        {
            foreach (var t in deseados)
            {
                t.IdProducto = p.Id;
                p.Talles.Add(t);
                db.TallesProducto.Add(t);
            }
            await db.SaveChangesAsync();
        }
        return Results.Created($"/productos/{p.Id}", p);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
    {
        return Results.Conflict("Ese código de talle ya está en uso.");
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/productos/{id:int}", async (int id, ProductoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeEditarProducto(sesion.Rol ?? "")) return Results.Forbid();
    var p = await db.Productos.Include(x => x.Talles).FirstOrDefaultAsync(x => x.Id == id);
    if (p == null) return Results.NotFound();
    if (string.IsNullOrWhiteSpace(pedido.Nombre))
        return Results.Json(new { errores = new[] { new ErrorCampo { Campo = "nombre", Mensaje = "Falta el nombre." } } }, statusCode: StatusCodes.Status400BadRequest);
    p.Nombre = pedido.Nombre;
    if (pedido.ProductoSector)
        p.Cantidad = 0;
    else if (!pedido.EsIndumentaria)
        p.Cantidad = pedido.Cantidad;
    p.EsIndumentaria = pedido.EsIndumentaria;
    p.TipoTalle = pedido.EsIndumentaria ? pedido.TipoTalle : "";
    p.Costo = pedido.Costo;
    p.Precio = pedido.Precio;
    p.EnDolares = pedido.EnDolares;
    p.CostoUsd = pedido.CostoUsd;
    p.PrecioUsd = pedido.PrecioUsd;
    p.ProductoSector = pedido.ProductoSector;
    p.PrecioPorKilo = Math.Round(Math.Max(0, pedido.PrecioPorKilo), 2);
    if (!ServicioCatalogoTienda.PuedePublicar(p))
        p.Publicado = false;
    p.FechaModificacion = DateTimeOffset.UtcNow;
    p.UsuarioModificacion = sesion.NombreUsuario ?? "sistema";
    try
    {
        if (p.EnDolares)
        {
            var localUsd = await db.Locales.AsNoTracking().FirstAsync(l => l.IdLocal == sesion.IdLocal);
            ServicioPreciosDolares.AplicarAProducto(p, localUsd.CotizacionDolar);
        }
        else
        {
            p.CostoUsd = null;
            p.PrecioUsd = null;
        }
        var localConfig = await db.Locales.AsNoTracking().FirstAsync(l => l.IdLocal == sesion.IdLocal);
        var configLocal = await LeerConfiguracionLocal(db, localConfig);
        p.GananciaIndividual = PrecioVenta.EsGananciaIndividual(
            p.Costo, p.Precio, p.ProductoSector, (pedido.IdGrupoProducto ?? p.IdGrupoProducto) > 0,
            configLocal.FactorGanancia, configLocal.Iva);
        if (pedido.Descripcion != null)
            p.Descripcion = ServicioCatalogoTienda.NormalizarDescripcion(pedido.Descripcion);
        if (pedido.IdGrupoProducto is int idG)
        {
            if (idG == 0)
                ServicioGrupo.Sacar(p, sesion.NombreUsuario ?? "sistema");
            else if (idG != p.IdGrupoProducto)
            {
                var g = await db.GrupoProductos.FirstOrDefaultAsync(x => x.IdGrupoProducto == idG);
                if (g == null) return Results.BadRequest("El grupo no existe.");
                ServicioGrupo.Asignar(p, g, sesion.NombreUsuario ?? "sistema");
            }
        }
        if (pedido.IdCategoria is int idCategoria)
            ServicioCategorias.Asignar(p, await CategoriaElegida(db, idCategoria), sesion.NombreUsuario ?? "sistema");
        if (pedido.EsIndumentaria)
        {
            var deseados = pedido.Talles.Select(tp => new TalleProducto
            {
                Id = tp.Id,
                IdLocal = sesion.IdLocal.Value,
                IdProducto = p.Id,
                Talle = tp.Talle,
                Cantidad = tp.Cantidad,
                Codigo = tp.Codigo,
                Orden = tp.Orden
            }).ToList();
            var productosDelLocal = await db.Productos.AsNoTracking().ToListAsync();
            var restoTalles = await db.TallesProducto.AsNoTracking()
                .Where(t => t.IdProducto != p.Id).ToListAsync();
            ServicioTalles.Validar(p, deseados, productosDelLocal, restoTalles);
            ServicioTalles.SincronizarStock(p, deseados);
            var idsDeseados = deseados.Where(d => d.Id > 0).Select(d => d.Id).ToHashSet();
            foreach (var existente in p.Talles.ToList())
            {
                if (!idsDeseados.Contains(existente.Id))
                {
                    db.TallesProducto.Remove(existente);
                    p.Talles.Remove(existente);
                }
            }
            foreach (var d in deseados)
            {
                if (d.Id == 0)
                {
                    var nuevo = new TalleProducto
                    {
                        IdLocal = sesion.IdLocal.Value,
                        IdProducto = p.Id,
                        Talle = d.Talle,
                        Cantidad = d.Cantidad,
                        Codigo = d.Codigo,
                        Orden = d.Orden
                    };
                    p.Talles.Add(nuevo);
                    db.TallesProducto.Add(nuevo);
                }
                else
                {
                    var existente = p.Talles.FirstOrDefault(t => t.Id == d.Id);
                    if (existente == null)
                        throw new ErrorNegocio("Un talle de este producto ya no existe. Recargá la ficha.");
                    existente.Talle = d.Talle;
                    existente.Cantidad = d.Cantidad;
                    existente.Codigo = d.Codigo;
                    existente.Orden = d.Orden;
                }
            }
        }
        else if (p.Talles.Count > 0)
        {
            db.TallesProducto.RemoveRange(p.Talles.ToList());
            p.Talles.Clear();
        }
        await db.SaveChangesAsync();
        return Results.Ok(p);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
    {
        return Results.Conflict("Ese código de talle ya está en uso.");
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/productos/{id:int}", async (int id, AppDbContext db, SesionActual sesion, AlmacenImagenes almacen) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeEditarProducto(sesion.Rol ?? "")) return Results.Forbid();
    var p = await db.Productos.FirstOrDefaultAsync(x => x.Id == id);
    if (p == null) return Results.NotFound();
    try
    {
        ServicioBajaProducto.Validar(p,
            await db.LineasPedidoTienda.AnyAsync(l => l.IdProducto == id
                && db.PedidosTienda.Any(t => t.Id == l.IdPedidoTienda && ServicioBajaProducto.EstadosPedidoAbierto.Contains(t.Estado))),
            await db.LineasPedidoEspera.AnyAsync(l => l.IdProducto == id),
            await db.LineasOfertaCombo.AnyAsync(l => l.IdProducto == id));
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    var imagenes = await db.ImagenesProducto.AsNoTracking().Where(i => i.IdProducto == id).ToListAsync();
    await using (var transaccion = await db.Database.BeginTransactionAsync())
    {
        await db.ImagenesProducto.Where(i => i.IdProducto == id).ExecuteDeleteAsync();
        await db.ImagenesRechazadas.Where(i => i.IdProducto == id).ExecuteDeleteAsync();
        await db.Ofertas.Where(o => o.IdProducto == id).ExecuteDeleteAsync();
        await db.ProductosProveedor.Where(v => v.IdProducto == id).ExecuteDeleteAsync();
        db.Productos.Remove(p);
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
    }
    foreach (var imagen in imagenes)
        await EndpointsImagenes.LiberarPropia(db, almacen, imagen);
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/productos/{id:int}/precio", async (int id, PrecioProductoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var producto = await db.Productos.FirstOrDefaultAsync(p => p.Id == id);
    if (producto == null) return Results.NotFound();
    var esEmpleado = sesion.Rol == Roles.Empleado;
    var habilitado = (await db.Configuracion.FirstOrDefaultAsync(c => c.Clave == "EmpleadoPuedeModificarPrecios"))?.Valor == "1";
    if (!Permisos.EsDuenoOperativo(sesion.Rol ?? "") && !Permisos.PuedeModificarPrecioEmpleado(sesion.Rol ?? "", habilitado))
        return Results.Forbid();
    if (esEmpleado && producto.ProductoSector)
        return Results.BadRequest("El precio de un producto sector se define en caja.");
    if (esEmpleado && producto.IdGrupoProducto != 0)
        return Results.BadRequest("El precio de un producto de grupo se define desde el grupo.");
    if (pedido.Precio < 0) return Results.BadRequest("El precio no puede ser negativo.");
    producto.Precio = pedido.Precio;
    producto.GananciaIndividual = true;
    producto.FechaModificacion = DateTimeOffset.UtcNow;
    producto.UsuarioModificacion = sesion.NombreUsuario ?? "sistema";
    await db.SaveChangesAsync();
    return Results.Ok(producto);
}).RequireAuthorization().RequireRateLimiting("api");

const int MaximoFilasVistaPrevia = 200;

async Task<List<int>> IdsDeAumento(AumentoPedido pedido, AppDbContext db, List<Producto> productos, List<GrupoProductos> grupos)
{
    if (pedido.IdProveedor is > 0)
    {
        if (!await db.Proveedores.AnyAsync(p => p.Id == pedido.IdProveedor))
            throw new ErrorNegocio("El proveedor no existe.");
        var delProveedor = ServicioAumento.IdsDeProveedor(pedido.IdProveedor.Value, productos);
        if (delProveedor.Count == 0)
            throw new ErrorNegocio("Ese proveedor no tiene productos.");
        return delProveedor;
    }
    if (pedido.IdCategoria is not > 0)
        return pedido.Ids.Distinct().ToList();
    if (!await db.Categorias.AnyAsync(c => c.Id == pedido.IdCategoria))
        throw new ErrorNegocio("La categoría no existe.");
    var ids = ServicioAumento.IdsDeCategoria(pedido.IdCategoria.Value, productos, grupos);
    if (ids.Count == 0)
        throw new ErrorNegocio("Esa categoría no tiene productos.");
    return ids;
}

app.MapPost("/productos/aumentar", async (AumentoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeEditarProducto(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        var precio = ServicioAumento.Normalizar(pedido.TipoPrecio, pedido.ValorPrecio);
        var costo = ServicioAumento.Normalizar(pedido.TipoCosto, pedido.ValorCosto);
        var redondeo = ServicioAumento.NormalizarRedondeo(pedido.RedondeoPrecio);
        var usuario = sesion.NombreUsuario ?? "sistema";
        var productos = await db.Productos.ToListAsync();
        var grupos = await db.GrupoProductos.ToListAsync();
        var ids = await IdsDeAumento(pedido, db, productos, grupos);
        var resultado = ServicioAumento.Aplicar(productos, grupos, ids, precio, costo, usuario, redondeo);
        db.AumentosHistorial.Add(ServicioDeshacerAumento.Registrar(
            sesion.IdLocal.Value, usuario, precio, costo, precio.EsNada ? 0 : redondeo, resultado, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();
        return Results.Ok(new { cantidad = resultado.Cantidad });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/productos/aumentar/vista-previa", async (AumentoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeEditarProducto(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        var precio = ServicioAumento.Normalizar(pedido.TipoPrecio, pedido.ValorPrecio);
        var costo = ServicioAumento.Normalizar(pedido.TipoCosto, pedido.ValorCosto);
        var redondeo = ServicioAumento.NormalizarRedondeo(pedido.RedondeoPrecio);
        var productos = await db.Productos.AsNoTracking().ToListAsync();
        var grupos = await db.GrupoProductos.AsNoTracking().ToListAsync();
        var ids = await IdsDeAumento(pedido, db, productos, grupos);
        var resultado = ServicioAumento.Simular(productos, grupos, ids, precio, costo, redondeo);
        return Results.Ok(new
        {
            cantidad = resultado.Cantidad,
            total = resultado.Cambios.Count,
            filas = resultado.Cambios.Take(MaximoFilasVistaPrevia)
        });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/productos/aumentar/ultimo", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeEditarProducto(sesion.Rol ?? "")) return Results.Forbid();
    var ultimo = await db.AumentosHistorial
        .OrderByDescending(h => h.Fecha)
        .Select(h => new
        {
            h.Fecha,
            h.Usuario,
            cantidad = h.Items.Count,
            redondeo = h.RedondeoPrecio,
            h.Deshecho
        })
        .FirstOrDefaultAsync();
    return ultimo == null ? Results.NoContent() : Results.Ok(ultimo);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/productos/aumentar/deshacer", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeEditarProducto(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        var ultimo = await db.AumentosHistorial.Include(h => h.Items)
            .OrderByDescending(h => h.Fecha).Take(1).ToListAsync();
        var productos = await db.Productos.ToListAsync();
        var grupos = await db.GrupoProductos.ToListAsync();
        var resultado = ServicioDeshacerAumento.Deshacer(ultimo, productos, grupos, sesion.NombreUsuario ?? "sistema");
        await db.SaveChangesAsync();
        return Results.Ok(new { restaurados = resultado.Restaurados, omitidos = resultado.Omitidos.Select(n => new { nombre = n }) });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");
app.MapGet("/productos/aumentar/lista/plantilla", (SesionActual sesion) =>
    Permisos.PuedeEditarProducto(sesion.Rol ?? "")
        ? Results.File(ExcelProveedor.PlantillaLista(), ExcelProveedor.TipoContenido, "plantilla-lista-costos.xlsx")
        : Results.Forbid()).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/productos/aumentar/proveedor/{id:int}/lista/revisar", async (int id, ArchivoExcelPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeEditarProducto(sesion.Rol ?? "")) return Results.Forbid();
    if (!await db.Proveedores.AnyAsync(p => p.Id == id)) return Results.NotFound();
    try
    {
        var filas = ExcelProveedor.LeerLista(DecodificarBase64(pedido.Archivo));
        var datos = await CargarListaProveedor(db, sesion, id, filas);
        var revision = ServicioListaProveedor.Revisar(filas, datos.Productos, datos.Grupos, datos.Vinculos, id, datos.Config.FactorGanancia, datos.Config.Iva);
        return Results.Ok(new { revision.Encontrados, revision.NoEncontrados, revision.Salteados });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/productos/aumentar/proveedor/{id:int}/lista/aplicar", async (int id, ArchivoExcelPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeEditarProducto(sesion.Rol ?? "")) return Results.Forbid();
    if (!await db.Proveedores.AnyAsync(p => p.Id == id && p.Activo)) return Results.NotFound();
    try
    {
        var filas = ExcelProveedor.LeerLista(DecodificarBase64(pedido.Archivo));
        var datos = await CargarListaProveedor(db, sesion, id, filas);
        var revision = ServicioListaProveedor.Aplicar(
            filas, datos.Productos, datos.Grupos, datos.Vinculos, id,
            datos.Config.FactorGanancia, datos.Config.Iva, sesion.NombreUsuario ?? "sistema");
        await db.SaveChangesAsync();
        return Results.Ok(new { actualizados = revision.Encontrados.Count, revision.NoEncontrados, revision.Salteados });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/productos/{id:int}/stock", async (int id, StockPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var permisoStock = (await db.Configuracion.AsNoTracking().FirstOrDefaultAsync(c => c.Clave == Permisos.ClaveEmpleadoPuedeSumarStock))?.Valor == "1";
    if (!Permisos.PuedeSumarStock(sesion.Rol ?? "", permisoStock)) return Results.Forbid();
    if (pedido.Cantidad <= 0) return Results.BadRequest("La cantidad tiene que ser mayor a 0.");
    var p = await db.Productos.Include(x => x.Talles).FirstOrDefaultAsync(x => x.Id == id);
    if (p == null) return Results.NotFound();
    if (p.ProductoSector) return Results.BadRequest("Un producto sector no tiene stock.");
    if (p.EsIndumentaria)
    {
        var talle = ServicioTalles.Buscar(p, pedido.IdTalleProducto);
        if (talle == null) return Results.BadRequest("Elegí un talle.");
        talle.Cantidad += pedido.Cantidad;
    }
    else if (pedido.IdTalleProducto is > 0)
    {
        return Results.BadRequest("Ese producto no es de indumentaria.");
    }
    p.Cantidad += pedido.Cantidad;
    p.FechaModificacion = DateTimeOffset.UtcNow;
    p.UsuarioModificacion = sesion.NombreUsuario ?? "sistema";
    await db.SaveChangesAsync();
    return Results.Ok(p);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/grupos", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarGrupos(sesion.Rol ?? "")) return Results.Forbid();
    var grupos = await db.GrupoProductos.OrderBy(g => g.NombreGrupo).Take(maxPagina).ToListAsync();
    var conteos = await db.Productos.Where(p => p.IdGrupoProducto != 0)
        .GroupBy(p => p.IdGrupoProducto)
        .Select(g => new { Id = g.Key, Cantidad = g.Count() })
        .ToDictionaryAsync(x => x.Id, x => x.Cantidad);
    return Results.Ok(grupos.Select(g => new
    {
        g.IdGrupoProducto,
        g.NombreGrupo,
        g.Costo,
        g.PrecioGrupo,
        g.Ganancia,
        g.GananciaIndividual,
        g.IdCategoria,
        cantidad = conteos.GetValueOrDefault(g.IdGrupoProducto)
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/grupos/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarGrupos(sesion.Rol ?? "")) return Results.Forbid();
    var g = await db.GrupoProductos.FirstOrDefaultAsync(x => x.IdGrupoProducto == id);
    if (g == null) return Results.NotFound();
    var miembros = await db.Productos.Where(p => p.IdGrupoProducto == id)
        .OrderBy(p => p.Nombre)
        .Take(maxPagina)
        .Select(p => new { p.Id, p.Codigo, p.Nombre, p.Costo, p.Precio })
        .ToListAsync();
    return Results.Ok(new
    {
        g.IdGrupoProducto,
        g.NombreGrupo,
        g.Costo,
        g.PrecioGrupo,
        g.Ganancia,
        g.GananciaIndividual,
        g.IdCategoria,
        miembros
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/grupos", async (GrupoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarGrupos(sesion.Rol ?? "")) return Results.Forbid();
    if (string.IsNullOrWhiteSpace(pedido.NombreGrupo))
        return Results.BadRequest("El nombre del grupo es obligatorio.");
    var g = new GrupoProductos
    {
        IdLocal = sesion.IdLocal.Value,
        NombreGrupo = pedido.NombreGrupo.Trim(),
        Costo = pedido.Costo,
        PrecioGrupo = pedido.PrecioGrupo,
        Ganancia = pedido.Ganancia,
        GananciaIndividual = pedido.GananciaIndividual
    };
    try
    {
        if (pedido.IdCategoria is int idCategoria)
            ServicioCategorias.AsignarAGrupo(g, await CategoriaElegida(db, idCategoria));
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    db.GrupoProductos.Add(g);
    await db.SaveChangesAsync();
    return Results.Created($"/grupos/{g.IdGrupoProducto}", new
    {
        g.IdGrupoProducto,
        g.NombreGrupo,
        g.Costo,
        g.PrecioGrupo,
        g.IdCategoria,
        cantidad = 0
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/grupos/{id:int}", async (int id, GrupoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarGrupos(sesion.Rol ?? "")) return Results.Forbid();
    if (string.IsNullOrWhiteSpace(pedido.NombreGrupo))
        return Results.BadRequest("El nombre del grupo es obligatorio.");
    var g = await db.GrupoProductos.FirstOrDefaultAsync(x => x.IdGrupoProducto == id);
    if (g == null) return Results.NotFound();
    g.NombreGrupo = pedido.NombreGrupo.Trim();
    g.Costo = pedido.Costo;
    g.PrecioGrupo = pedido.PrecioGrupo;
    g.Ganancia = pedido.Ganancia;
    g.GananciaIndividual = pedido.GananciaIndividual;
    try
    {
        if (pedido.IdCategoria is int idCategoria)
            ServicioCategorias.AsignarAGrupo(g, await CategoriaElegida(db, idCategoria));
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    var miembros = await db.Productos.Where(p => p.IdGrupoProducto == id).ToListAsync();
    ServicioGrupo.AplicarAMiembros(g, miembros, sesion.NombreUsuario ?? "sistema");
    await db.SaveChangesAsync();
    return Results.Ok(new
    {
        g.IdGrupoProducto,
        g.NombreGrupo,
        g.Costo,
        g.PrecioGrupo,
        g.IdCategoria,
        cantidad = miembros.Count
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/grupos/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarGrupos(sesion.Rol ?? "")) return Results.Forbid();
    var g = await db.GrupoProductos.FirstOrDefaultAsync(x => x.IdGrupoProducto == id);
    if (g == null) return Results.NotFound();
    var miembros = await db.Productos.Where(p => p.IdGrupoProducto == id).ToListAsync();
    ServicioGrupo.Eliminar(miembros, sesion.NombreUsuario ?? "sistema");
    db.GrupoProductos.Remove(g);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/grupos/{id:int}/miembros", async (int id, MiembrosGrupoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarGrupos(sesion.Rol ?? "")) return Results.Forbid();
    var g = await db.GrupoProductos.FirstOrDefaultAsync(x => x.IdGrupoProducto == id);
    if (g == null) return Results.NotFound();
    var ids = pedido.IdsProducto ?? [];
    var candidatos = await db.Productos
        .Where(p => p.IdGrupoProducto == id || ids.Contains(p.Id))
        .ToListAsync();
    try
    {
        ServicioGrupo.ReemplazarMiembros(g, candidatos, ids, sesion.NombreUsuario ?? "sistema");
        await db.SaveChangesAsync();
        return Results.Ok(new { g.IdGrupoProducto, cantidad = ids.Count });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/categorias", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarCategorias(sesion.Rol ?? "")) return Results.Forbid();
    var categorias = await db.Categorias.AsNoTracking().OrderBy(c => c.Nombre).Take(maxPagina).ToListAsync();
    var grupos = await db.GrupoProductos.AsNoTracking().ToListAsync();
    var productos = await db.Productos.AsNoTracking()
        .Select(p => new Producto { Id = p.Id, IdLocal = p.IdLocal, IdGrupoProducto = p.IdGrupoProducto, IdCategoria = p.IdCategoria })
        .ToListAsync();
    var conteo = ServicioCategorias.ContarProductos(productos, grupos);
    return Results.Ok(categorias.Select(c => new
    {
        c.Id,
        c.Nombre,
        c.IdPadre,
        cantidadProductos = conteo.GetValueOrDefault(c.Id),
        cantidadGrupos = grupos.Count(g => g.IdCategoria == c.Id),
        cantidadHijos = categorias.Count(h => h.IdPadre == c.Id)
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/categorias/plantillas", (SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarCategorias(sesion.Rol ?? "")) return Results.Forbid();
    return Results.Ok(ServicioPlantillasCategoria.Todas.Select(p => new
    {
        p.Clave,
        p.Titulo,
        p.Descripcion,
        raices = p.Raices.Select(r => new { r.Nombre, hijos = r.Hijos.Select(h => h.Nombre) })
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/categorias/plantilla", async (PlantillaCategoriaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarCategorias(sesion.Rol ?? "")) return Results.Forbid();
    var plantilla = ServicioPlantillasCategoria.PorClave(pedido.Clave);
    if (plantilla == null) return Results.BadRequest("Elegí un tipo de local de la lista.");
    try
    {
        var delLocal = await db.Categorias.ToListAsync();
        var raices = ServicioPlantillasCategoria.AplicarRaices(sesion.IdLocal.Value, plantilla, delLocal);
        db.Categorias.AddRange(raices);
        await db.SaveChangesAsync();
        delLocal = await db.Categorias.ToListAsync();
        var hijos = ServicioPlantillasCategoria.AplicarHijos(sesion.IdLocal.Value, plantilla, delLocal);
        db.Categorias.AddRange(hijos);
        await db.SaveChangesAsync();
        return Results.Ok(new { creadas = raices.Count + hijos.Count, plantilla.Clave, plantilla.Titulo });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/categorias", async (CategoriaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarCategorias(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        var existentes = await db.Categorias.ToListAsync();
        var categoria = ServicioCategorias.Nueva(sesion.IdLocal.Value, pedido.Nombre, existentes, pedido.IdPadre);
        db.Categorias.Add(categoria);
        await db.SaveChangesAsync();
        return Results.Created($"/categorias/{categoria.Id}", new { categoria.Id, categoria.Nombre, categoria.IdPadre, cantidadProductos = 0, cantidadGrupos = 0, cantidadHijos = 0 });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/categorias/{id:int}", async (int id, CategoriaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarCategorias(sesion.Rol ?? "")) return Results.Forbid();
    var categorias = await db.Categorias.ToListAsync();
    var categoria = categorias.FirstOrDefault(c => c.Id == id);
    if (categoria == null) return Results.NotFound();
    try
    {
        ServicioCategorias.Renombrar(categoria, pedido.Nombre, categorias);
        await db.SaveChangesAsync();
        return Results.Ok(new { categoria.Id, categoria.Nombre });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/categorias/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarCategorias(sesion.Rol ?? "")) return Results.Forbid();
    var categoria = await db.Categorias.FirstOrDefaultAsync(c => c.Id == id);
    if (categoria == null) return Results.NotFound();
    var hijas = await db.Categorias.Where(c => c.IdPadre == id).ToListAsync();
    var ids = hijas.Select(h => h.Id).Append(id).ToList();
    var productos = await db.Productos.Where(p => p.IdCategoria != null && ids.Contains(p.IdCategoria.Value)).ToListAsync();
    var grupos = await db.GrupoProductos.Where(g => g.IdCategoria != null && ids.Contains(g.IdCategoria.Value)).ToListAsync();
    foreach (var hija in hijas)
        ServicioCategorias.Eliminar(hija, productos, grupos, sesion.NombreUsuario ?? "sistema");
    ServicioCategorias.Eliminar(categoria, productos, grupos, sesion.NombreUsuario ?? "sistema");
    db.Categorias.RemoveRange(hijas);
    db.Categorias.Remove(categoria);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/configuracion/local", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == sesion.IdLocal);
    if (local == null) return Results.NotFound();
    var configuracion = await LeerConfiguracionLocal(db, local);
    await db.SaveChangesAsync();
    configuracion.FormatoTicket = ServicioTicket.FormatoODefault(configuracion.FormatoTicket);
    return Results.Ok(configuracion);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/configuracion/ticket", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == sesion.IdLocal);
    if (local == null) return Results.NotFound();
    var configuracion = await LeerConfiguracionLocal(db, local);
    await db.SaveChangesAsync();
    return Results.Ok(new
    {
        formatoTicket = ServicioTicket.FormatoODefault(configuracion.FormatoTicket),
        imprimirTicketAlCobrar = configuracion.ImprimirTicketAlCobrar,
        permitirCantidadesNegativas = configuracion.PermitirCantidadesNegativas,
        nombreLocal = local.Nombre
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/carteles", async (CartelesPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeImprimirCarteles(sesion.Rol ?? "")) return Results.Forbid();
    var ids = pedido.IdsProducto.Distinct().ToList();
    if (ids.Count == 0) return Results.BadRequest("Elegí al menos un producto.");
    if (ids.Count > 300) return Results.BadRequest("Máximo 300 carteles por vez.");
    try
    {
        var tamano = ServicioCarteles.NormalizarTamano(pedido.Tamano);
        var productos = await db.Productos.Where(p => ids.Contains(p.Id)).OrderBy(p => p.Nombre).ToListAsync();
        var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == sesion.IdLocal);
        var plantilla = await db.PlantillasCartel.FirstOrDefaultAsync(p => p.Tamano == tamano);
        return Results.Ok(new
        {
            tamano,
            nombreLocal = local?.Nombre ?? "",
            plantilla = DataUrl(plantilla),
            hojas = ServicioCarteles.ArmarHojas(productos, tamano)
        });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/carteles/plantillas", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeImprimirCarteles(sesion.Rol ?? "")) return Results.Forbid();
    var plantillas = await db.PlantillasCartel.ToListAsync();
    return Results.Ok(new
    {
        grande = DataUrl(plantillas.FirstOrDefault(p => p.Tamano == ServicioCarteles.Grande)),
        chico = DataUrl(plantillas.FirstOrDefault(p => p.Tamano == ServicioCarteles.Chico))
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/carteles/plantillas/{tamano}", async (string tamano, PlantillaCartelPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        var t = ServicioCarteles.NormalizarTamano(tamano);
        var datos = DecodificarBase64(pedido.Imagen);
        var tipo = ServicioCarteles.ValidarPlantilla(datos);
        var fila = await db.PlantillasCartel.FirstOrDefaultAsync(p => p.Tamano == t);
        if (fila == null)
        {
            fila = new PlantillaCartel { IdLocal = sesion.IdLocal.Value, Tamano = t };
            db.PlantillasCartel.Add(fila);
        }
        fila.TipoContenido = tipo;
        fila.Datos = datos;
        await db.SaveChangesAsync();
        return Results.Ok(new { tamano = t, plantilla = DataUrl(fila) });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/carteles/plantillas/{tamano}", async (string tamano, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        var t = ServicioCarteles.NormalizarTamano(tamano);
        var fila = await db.PlantillasCartel.FirstOrDefaultAsync(p => p.Tamano == t);
        if (fila != null)
        {
            db.PlantillasCartel.Remove(fila);
            await db.SaveChangesAsync();
        }
        return Results.NoContent();
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/configuracion/local", async (ConfiguracionLocalPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == sesion.IdLocal);
    if (local == null) return Results.NotFound();
    string formato;
    try
    {
        formato = ServicioTicket.NormalizarFormato(pedido.FormatoTicket);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    var anterior = await LeerConfiguracionLocal(db, local);
    var cambioPrecios = anterior.FactorGanancia != pedido.FactorGanancia || anterior.Iva != pedido.Iva;
    local.Nombre = pedido.NombreLocal.Trim();
    if (local.Nombre.Length == 0) return Results.BadRequest("El nombre del local es obligatorio.");
    GuardarConfiguracion(db, local.IdLocal, "FactorGanancia", pedido.FactorGanancia);
    GuardarConfiguracion(db, local.IdLocal, "FactorGananciaSector", pedido.FactorGananciaSector);
    GuardarConfiguracion(db, local.IdLocal, "FactorGananciaGenerico", pedido.FactorGananciaGenerico);
    GuardarConfiguracion(db, local.IdLocal, "IVA", pedido.Iva);
    GuardarConfiguracion(db, local.IdLocal, "StockRigido", pedido.StockRigido);
    GuardarConfiguracion(db, local.IdLocal, "UmbralStockBajo", pedido.UmbralStockBajo);
    GuardarConfiguracion(db, local.IdLocal, "EmpleadoPuedeModificarPrecios", pedido.EmpleadoPuedeModificarPrecios);
    GuardarConfiguracion(db, local.IdLocal, "EmpleadoPuedeFiar", pedido.EmpleadoPuedeFiar);
    GuardarConfiguracion(db, local.IdLocal, PermisoPedidosTienda.Clave, pedido.EmpleadoVePedidosTienda);
    GuardarConfiguracion(db, local.IdLocal, Permisos.ClaveEmpleadoVeVentasCaja, pedido.EmpleadoVeVentasCaja);
    GuardarConfiguracion(db, local.IdLocal, Permisos.ClaveEmpleadoPuedeSumarStock, pedido.EmpleadoPuedeSumarStock);
    GuardarConfiguracion(db, local.IdLocal, "FormatoTicket", formato);
    GuardarConfiguracion(db, local.IdLocal, "ImprimirTicketAlCobrar", pedido.ImprimirTicketAlCobrar);
    GuardarConfiguracion(db, local.IdLocal, "PermitirCantidadesNegativas", pedido.PermitirCantidadesNegativas);
    GuardarConfiguracion(db, local.IdLocal, "CantidadCajas", pedido.CantidadCajas);
    var recalculados = 0;
    if (pedido.RecalcularPrecios && cambioPrecios)
    {
        var productos = await db.Productos
            .Where(p => !p.ProductoSector && p.IdGrupoProducto == 0 && !p.GananciaIndividual)
            .ToListAsync();
        foreach (var producto in productos)
        {
            producto.Precio = PrecioVenta.CalcularLista(producto.Costo, pedido.FactorGanancia, pedido.Iva);
            producto.FechaModificacion = DateTimeOffset.UtcNow;
            producto.UsuarioModificacion = sesion.NombreUsuario ?? "sistema";
            recalculados++;
        }
    }
    ConfiguracionInicial.Marcar(local);
    await db.SaveChangesAsync();
    return Results.Ok(new { recalculados, configuracionGuardada = true });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/configuracion/dolares", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var local = await db.Locales.AsNoTracking().FirstOrDefaultAsync(l => l.IdLocal == sesion.IdLocal);
    if (local == null) return Results.NotFound();
    return Results.Ok(new { usaPreciosDolares = local.UsaPreciosDolares, cotizacionDolar = local.CotizacionDolar });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/configuracion/dolares", async (ConfiguracionDolaresPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == sesion.IdLocal);
    if (local == null) return Results.NotFound();
    try
    {
        local.UsaPreciosDolares = pedido.UsaPreciosDolares;
        var actualizados = 0;
        if (pedido.UsaPreciosDolares || pedido.CotizacionDolar > 0)
        {
            local.CotizacionDolar = pedido.UsaPreciosDolares
                ? ServicioPreciosDolares.ValidarCotizacion(pedido.CotizacionDolar)
                : Math.Round(Math.Max(0m, pedido.CotizacionDolar), 2, MidpointRounding.AwayFromZero);
            if (local.CotizacionDolar > 0)
            {
                var productosUsd = await db.Productos.Where(p => p.EnDolares).ToListAsync();
                actualizados = ServicioPreciosDolares.RecalcularTodos(
                    productosUsd, local.CotizacionDolar, sesion.NombreUsuario ?? "sistema");
            }
        }
        await db.SaveChangesAsync();
        return Results.Ok(new
        {
            usaPreciosDolares = local.UsaPreciosDolares,
            cotizacionDolar = local.CotizacionDolar,
            actualizados
        });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/configuracion/tienda", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.AsNoTracking().FirstOrDefaultAsync(l => l.IdLocal == sesion.IdLocal);
    if (local == null) return Results.NotFound();
    var ahoraTienda = DateTimeOffset.UtcNow;
    var gestionVencida = await ConsultaGestionTienda.Vencida(db, local.IdLocal, ahoraTienda);
    var fiscal = await db.ConfiguracionesFiscales.AsNoTracking().FirstOrDefaultAsync(c => c.IdLocal == local.IdLocal);
    var tieneCuit = ConfiguracionFiscal.TieneCuit(fiscal);
    var publicados = await db.Productos.CountAsync(p => p.Publicado);
    var conImagen = await db.Productos.CountAsync(p => p.Publicado && db.ImagenesProducto.Any(i => i.IdProducto == p.Id));
    return Results.Ok(new
    {
        alias = local.AliasTienda ?? "",
        colorMarca = local.ColorMarca,
        colorFondo = local.ColorFondo,
        colorFicha = local.ColorFicha,
        soloPaletaTienda = local.SoloPaletaTienda,
        logo = local.LogoTienda,
        banner = local.BannerTienda,
        ajusteBanner = ServicioBannerTienda.AjusteGuardado(local.AjusteBanner),
        estado = local.EstadoTienda,
        vista = ServicioTienda.Vista(local, ahoraTienda, gestionVencida, tieneCuit),
        motivoCierre = ServicioTienda.MotivoCierre(local, ahoraTienda, gestionVencida, tieneCuit),
        avisoCierre = ServicioTienda.AvisoDueno(ServicioTienda.MotivoCierre(local, ahoraTienda, gestionVencida, tieneCuit)),
        cuit = ServicioTienda.FormatearCuit(fiscal?.Cuit),
        local.Direccion,
        local.Horario,
        whatsApp = local.WhatsApp.Length == 0 ? "" : ServicioAdmin.MostrarTelefono(local.WhatsApp),
        correo = local.Correo,
        instagram = local.Instagram,
        local.HaceEnvios,
        local.EnvioGratisSiempre,
        local.PrecioEnvioKm,
        local.EnvioMinimo,
        local.RadioEnvioKm,
        local.EnvioGratisDesde,
        local.Latitud,
        local.Longitud,
        publicados,
        conImagen,
        mercadoPago = await PagosPedidoTienda.AceptaMercadoPago(db, local.IdLocal),
        gestion = ServicioGestionTienda.ImporteVigente(local),
        local.GestionACargoComprador,
        local.PedidoMinimo,
        local.MinutosPreparacion,
        politicasDevolucion = local.PoliticasDevolucion,
        mensajeBarra = local.MensajeBarraTienda,
        colorBarra = local.ColorBarraTienda,
        filtroCategorias = ServicioTienda.NormalizarFiltroCategorias(local.FiltroCategoriasTienda),
        terminosTiendaVigentes = ServicioTerminosTienda.Vigente(local),
        cbu = local.CbuTienda,
        aliasCbu = local.AliasCbuTienda,
        titular = local.TitularTienda,
        plazoTransferenciaHoras = local.PlazoTransferenciaHoras,
        local.AparecerEnTiendas,
        dominioTienda = local.DominioTienda ?? "",
        local.DominioTiendaVerificado,
        local.DominioPropioHabilitado,
        metaPixelId = local.MetaPixelId,
        googleAnalyticsId = local.GoogleAnalyticsId,
        precioDominioPropio = await EndpointsDominioTienda.PrecioActual(db),
        ipPublica = (builder.Configuration["App:IpPublica"] ?? "").Trim()
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/configuracion/tienda", async (TiendaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == sesion.IdLocal);
    if (local == null) return Results.NotFound();
    try
    {
        var alias = ServicioTienda.NormalizarAlias(pedido.Alias);
        var tomado = alias != null && await LocalesTienda.AliasTomado(db, alias, local.IdLocal);
        ServicioTienda.AsignarAlias(local, alias, tomado);
        ServicioTienda.AsignarDatos(local, pedido.Direccion, pedido.Horario, pedido.WhatsApp, pedido.Correo, pedido.Instagram, pedido.HaceEnvios);
        ServicioEnvioTienda.Asignar(local, pedido.EnvioGratisSiempre, pedido.PrecioEnvioKm, pedido.EnvioMinimo, pedido.RadioEnvioKm, pedido.EnvioGratisDesde);
        ServicioTienda.AsignarUbicacion(local, pedido.Latitud, pedido.Longitud);
        var fiscal = await db.ConfiguracionesFiscales.FirstOrDefaultAsync(c => c.IdLocal == local.IdLocal);
        if (fiscal == null)
        {
            fiscal = new ConfiguracionFiscal { IdLocal = local.IdLocal };
            db.ConfiguracionesFiscales.Add(fiscal);
        }
        ConfiguracionFiscal.GuardarCuitTienda(fiscal, pedido.Cuit);
        ServicioTienda.ExigirCuitAlPublicar(pedido.Estado, fiscal.Cuit);
        ServicioTerminosTienda.ExigirAlPublicar(local, pedido.Estado, pedido.AceptaTerminosTienda, DateTimeOffset.UtcNow);
        ServicioTienda.CambiarEstado(local, pedido.Estado);
        ServicioPaletaTienda.Asignar(local, pedido.ColorMarca, pedido.ColorFondo, pedido.ColorFicha);
        local.SoloPaletaTienda = pedido.SoloPaletaTienda;
        local.GestionACargoComprador = pedido.GestionACargoComprador;
        ServicioPedidoMinimo.Asignar(local, pedido.PedidoMinimo);
        ServicioTiempoPreparacion.Asignar(local, pedido.MinutosPreparacion);
        ServicioPoliticasDevolucion.Asignar(local, pedido.PoliticasDevolucion);
        ServicioBarraAvisoTienda.Asignar(local, pedido.MensajeBarra, pedido.ColorBarra);
        local.FiltroCategoriasTienda = ServicioTienda.NormalizarFiltroCategorias(pedido.FiltroCategorias);
        local.AparecerEnTiendas = pedido.AparecerEnTiendas;
        local.MetaPixelId = ServicioDominioTienda.ValidarMetaPixel(pedido.MetaPixelId);
        local.GoogleAnalyticsId = ServicioDominioTienda.ValidarGoogleAnalytics(pedido.GoogleAnalyticsId);
        if (local.DominioPropioHabilitado)
        {
            var dominioNuevo = ServicioDominioTienda.NormalizarDominio(pedido.DominioTienda);
            if (!string.Equals(local.DominioTienda, dominioNuevo, StringComparison.Ordinal))
            {
                local.DominioTienda = dominioNuevo;
                local.DominioTiendaVerificado = false;
            }
        }
        ServicioTransferenciaTienda.AsignarDatos(local, pedido.Cbu, pedido.AliasCbu, pedido.Titular, pedido.PlazoTransferenciaHoras);
        await db.SaveChangesAsync();
        var ahoraGuardada = DateTimeOffset.UtcNow;
        var gestionGuardada = await ConsultaGestionTienda.Vencida(db, local.IdLocal, ahoraGuardada);
        var tieneCuit = ConfiguracionFiscal.TieneCuit(fiscal);
        return Results.Ok(new
        {
            alias = local.AliasTienda ?? "",
            estado = local.EstadoTienda,
            vista = ServicioTienda.Vista(local, ahoraGuardada, gestionGuardada, tieneCuit),
            motivoCierre = ServicioTienda.MotivoCierre(local, ahoraGuardada, gestionGuardada, tieneCuit),
            cuit = ServicioTienda.FormatearCuit(fiscal.Cuit)
        });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation } pg)
    {
        return Results.BadRequest(pg.ConstraintName == "IX_Locales_DominioTienda"
            ? "Ese dominio ya lo usa otra tienda."
            : "Ese alias ya lo usa otra tienda. Elegí otro.");
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/configuracion/tienda/ubicacion", async (string? q, SesionActual sesion, ClienteNominatim nominatim, ILoggerFactory logs, CancellationToken cancelar) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var direccion = (q ?? "").Trim();
    if (direccion.Length < 4 || direccion.Length > ServicioTienda.LargoMaximoDato)
        return Results.BadRequest("Escribí la dirección con calle, número y localidad.");
    try
    {
        return Results.Ok(await nominatim.Buscar(direccion, cancelar));
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
    {
        logs.CreateLogger("Nominatim").LogWarning(ex, "Falló la búsqueda de dirección");
        return Results.Problem("No se pudo buscar la dirección. Probá de nuevo o mové el marcador a mano.", statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("nominatim");

app.MapPut("/productos/publicados", async (PublicarProductosPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var ids = pedido.Ids.Distinct().ToList();
    if (ids.Count == 0) return Results.BadRequest("Elegí al menos un producto.");
    if (ids.Count > ServicioCatalogoTienda.MaximoPorVez)
        return Results.BadRequest($"Máximo {ServicioCatalogoTienda.MaximoPorVez} productos por vez.");
    var productos = await db.Productos.Where(p => ids.Contains(p.Id)).ToListAsync();
    try
    {
        foreach (var producto in productos)
            ServicioCatalogoTienda.Publicar(producto, pedido.Publicado);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { actualizados = productos.Count });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/productos/categoria", async (AsignarCategoriaProductosPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeEditarProducto(sesion.Rol ?? "")) return Results.Forbid();
    var ids = pedido.Ids.Distinct().ToList();
    if (ids.Count == 0) return Results.BadRequest("Elegí al menos un producto.");
    if (ids.Count > ServicioCatalogoTienda.MaximoPorVez)
        return Results.BadRequest($"Máximo {ServicioCatalogoTienda.MaximoPorVez} productos por vez.");
    var productos = await db.Productos.Where(p => ids.Contains(p.Id)).ToListAsync();
    try
    {
        var categoria = await CategoriaElegida(db, pedido.IdCategoria);
        ServicioCategorias.AsignarAVarios(productos, categoria, sesion.NombreUsuario ?? "sistema");
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { actualizados = productos.Count });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/productos/publicados/lista", async ([AsParameters] FiltroProductos filtro, PublicarListaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var consulta = FiltrarProductos(db.Productos, filtro, await UmbralStockBajo(db))
        .Where(p => p.Publicado != pedido.Publicado);
    if (pedido.Publicado)
        consulta = ServicioCatalogoTienda.Publicables(consulta);
    var actualizados = pedido.Publicado
        ? await consulta.ExecuteUpdateAsync(s => s.SetProperty(p => p.Publicado, true))
        : await consulta.ExecuteUpdateAsync(s => s.SetProperty(p => p.Publicado, false).SetProperty(p => p.Destacado, false));
    return Results.Ok(new { actualizados });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/productos/destacados", async (DestacarProductosPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var ids = pedido.Ids.Distinct().ToList();
    if (ids.Count == 0) return Results.BadRequest("Elegí al menos un producto.");
    if (ids.Count > ServicioCatalogoTienda.MaximoPorVez)
        return Results.BadRequest($"Máximo {ServicioCatalogoTienda.MaximoPorVez} productos por vez.");
    var productos = await db.Productos.Where(p => ids.Contains(p.Id)).ToListAsync();
    var destacados = await db.Productos.CountAsync(p => p.Destacado && p.Publicado);
    try
    {
        foreach (var producto in productos)
        {
            var ya = producto.Destacado;
            ServicioCatalogoTienda.Destacar(producto, pedido.Destacado, destacados);
            if (pedido.Destacado && !ya && producto.Destacado) destacados++;
        }
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { actualizados = productos.Count });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/tienda/{alias}", async (string alias, HttpContext http, AppDbContext db, AlcanceDatos alcance, SesionActual sesion) =>
{
    var local = await LocalesTienda.PorAlias(db, alcance, sesion, alias);
    var ahoraVista = DateTimeOffset.UtcNow;
    var fiscal = local == null ? null : await db.ConfiguracionesFiscales.AsNoTracking().FirstOrDefaultAsync(c => c.IdLocal == local.IdLocal);
    var tieneCuit = ConfiguracionFiscal.TieneCuit(fiscal);
    var vista = local == null ? null : ServicioTienda.Vista(local, ahoraVista, await ConsultaGestionTienda.Vencida(db, local.IdLocal, ahoraVista), tieneCuit);
    if (local == null || vista == null) return Results.NotFound();
    if (local.EsDemo) http.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
    var catalogo = vista == ServicioTienda.VistaCatalogo;
    var mapa = catalogo && ServicioTienda.MuestraMapa(local);
    sesion.IdLocal = local.IdLocal;
    List<CategoriaTienda> categorias = [];
    List<ProductoTienda> destacados = [];
    var hayPromociones = false;
    if (catalogo)
    {
        var cats = await db.Categorias.AsNoTracking().Where(c => c.IdLocal == local.IdLocal).Take(maxPagina).ToListAsync();
        var gruposCat = await db.GrupoProductos.AsNoTracking().ToListAsync();
        var publicados = await ServicioCatalogoTienda.Publicados(db.Productos.AsNoTracking(), db.GrupoProductos.AsNoTracking(), local.IdLocal, null, null).ToListAsync();
        categorias = ServicioCatalogoTienda.CategoriasConPublicados(cats, publicados, gruposCat);
        var hoyDestacados = DiaArgentina.Hoy(ahoraVista);
        var ofertasTienda = await OfertasVigentes.DeTienda(db, local.IdLocal, hoyDestacados).ToListAsync();
        hayPromociones = ServicioCatalogoTienda.HayPromociones(publicados.Select(p => p.Id), ofertasTienda);
        destacados = await DestacadosTienda.Cargar(db, local.IdLocal, hoyDestacados, ofertasTienda);
    }
    return Results.Ok(new
    {
        alias = local.AliasTienda,
        demo = local.EsDemo,
        colorMarca = local.ColorMarca,
        colorFondo = local.ColorFondo,
        colorFicha = local.ColorFicha,
        logo = local.LogoTienda,
        banner = catalogo ? local.BannerTienda : null,
        barra = catalogo && ServicioBarraAvisoTienda.Tiene(local)
            ? new { mensaje = local.MensajeBarraTienda, color = local.ColorBarraTienda, textoClaro = ServicioBarraAvisoTienda.TextoClaro(local) }
            : null,
        metaPixelId = catalogo && !string.IsNullOrEmpty(local.MetaPixelId) ? local.MetaPixelId : null,
        googleAnalyticsId = catalogo && !string.IsNullOrEmpty(local.GoogleAnalyticsId) ? local.GoogleAnalyticsId : null,
        dominioPropio = ServicioDominioTienda.DominioActivo(local) ? local.DominioTienda : null,
        ajusteBanner = ServicioBannerTienda.AjusteGuardado(local.AjusteBanner),
        destacados,
        hayPromociones,
        textoClaro = ServicioPaletaTienda.TextoClaro(local.ColorFondo),
        textoClaroFicha = ServicioPaletaTienda.TextoClaro(local.ColorFicha),
        soloPaleta = ServicioPaletaTienda.UsaSoloPaleta(local),
        nombre = local.Nombre,
        vista,
        horario = local.Horario,
        direccion = catalogo ? local.Direccion : "",
        whatsApp = catalogo ? local.WhatsApp : "",
        correo = catalogo ? local.Correo : "",
        instagram = catalogo ? local.Instagram : "",
        haceEnvios = catalogo && ServicioEnvioTienda.Ofrece(local),
        latitud = mapa ? local.Latitud : null,
        longitud = mapa ? local.Longitud : null,
        filtroCategorias = ServicioTienda.NormalizarFiltroCategorias(local.FiltroCategoriasTienda),
        pedidoMinimo = catalogo ? local.PedidoMinimo : 0,
        minutosPreparacion = catalogo ? local.MinutosPreparacion : 0,
        politicasDevolucion = ServicioPoliticasDevolucion.Publico(local),
        cuit = catalogo ? ServicioTienda.FormatearCuit(fiscal?.Cuit) : "",
        gestionComprador = catalogo && local.GestionACargoComprador ? ServicioGestionTienda.ImporteVigente(local) : 0m,
        categorias
    });
}).RequireRateLimiting("tienda");

app.MapGet("/tienda/{alias}/productos/{id:int}", async (string alias, int id, AppDbContext db, AlcanceDatos alcance, SesionActual sesion) =>
{
    var local = await LocalesTienda.PorAlias(db, alcance, sesion, alias);
    var ahoraFicha = DateTimeOffset.UtcNow;
    var fiscalFicha = local == null ? null : await db.ConfiguracionesFiscales.AsNoTracking().FirstOrDefaultAsync(c => c.IdLocal == local.IdLocal);
    if (local == null || ServicioTienda.Vista(local, ahoraFicha, await ConsultaGestionTienda.Vencida(db, local.IdLocal, ahoraFicha), ConfiguracionFiscal.TieneCuit(fiscalFicha)) != ServicioTienda.VistaCatalogo)
        return Results.NotFound();
    sesion.IdLocal = local.IdLocal;
    var producto = await ServicioCatalogoTienda.Publicados(db.Productos.AsNoTracking(), db.GrupoProductos.AsNoTracking(), local.IdLocal, null, null)
        .FirstOrDefaultAsync(p => p.Id == id);
    if (producto == null) return Results.NotFound();
    var grupo = await db.GrupoProductos.AsNoTracking().FirstOrDefaultAsync(g => g.IdGrupoProducto == producto.IdGrupoProducto);
    var imagenes = await db.ImagenesProducto.AsNoTracking().Where(i => i.IdProducto == id).ToListAsync();
    var hoyFicha = DiaArgentina.Hoy(ahoraFicha);
    var ofertas = await OfertasVigentes.DeTienda(db, local.IdLocal, hoyFicha).Where(o => o.IdProducto == id).ToListAsync();
    var tallesFicha = await db.TallesProducto.AsNoTracking().Where(t => t.IdProducto == id).ToListAsync();
    var reservadoFicha = await ReservasTienda.DelLocal(db, local.IdLocal);
    var reservadoPorTalleFicha = await ReservasTienda.PorTalle(db, local.IdLocal);
    var stockRigidoFicha = (await db.Configuracion.AsNoTracking().FirstOrDefaultAsync(c => c.Clave == "StockRigido"))?.Valor == "1";
    return Results.Ok(ServicioCatalogoTienda.AProductoTienda(producto, grupo, imagenes, reservadoFicha, ofertas, hoyFicha, tallesFicha, reservadoPorTalleFicha, stockRigidoFicha)
        with { Claves = ServicioClavesProducto.Leer(producto) });
}).RequireRateLimiting("tienda");

app.MapGet("/tienda/{alias}/productos", async (string alias, string? q, string? categorias, AppDbContext db, AlcanceDatos alcance, SesionActual sesion, string? orden = null, string? sentido = null, bool promociones = false, int pagina = 1, int tamano = 0) =>
{
    var local = await LocalesTienda.PorAlias(db, alcance, sesion, alias);
    var ahoraCatalogo = DateTimeOffset.UtcNow;
    if (local == null || ServicioTienda.Vista(local, ahoraCatalogo, await ConsultaGestionTienda.Vencida(db, local.IdLocal, ahoraCatalogo)) != ServicioTienda.VistaCatalogo)
        return Results.NotFound();
    sesion.IdLocal = local.IdLocal;
    pagina = Math.Max(1, pagina);
    tamano = ServicioCatalogoTienda.NormalizarTamano(tamano);
    var idsCategoria = IdsDeLista(categorias, ServicioCatalogoTienda.MaximoCategoriasFiltro);
    if (idsCategoria.Count > 0)
    {
        var arbol = await db.Categorias.AsNoTracking().Where(c => c.IdLocal == local.IdLocal).ToListAsync();
        idsCategoria = ServicioCategorias.ExpandirConHijos(idsCategoria, arbol);
    }
    var hoyCatalogo = DiaArgentina.Hoy(ahoraCatalogo);
    var ofertasTienda = OfertasVigentes.DeTienda(db, local.IdLocal, hoyCatalogo);
    var consulta = ServicioCatalogoTienda.Publicados(db.Productos.AsNoTracking(), db.GrupoProductos.AsNoTracking(), local.IdLocal, q, idsCategoria, orden, sentido, ofertasTienda, promociones);
    var total = await consulta.CountAsync();
    var items = await consulta.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
    var ids = items.Select(p => p.Id).ToList();
    var idsGrupo = items.Select(p => p.IdGrupoProducto).Where(id => id != 0).Distinct().ToList();
    var grupos = await db.GrupoProductos.AsNoTracking().Where(g => idsGrupo.Contains(g.IdGrupoProducto)).ToDictionaryAsync(g => g.IdGrupoProducto);
    var imagenes = await db.ImagenesProducto.AsNoTracking().Where(i => ids.Contains(i.IdProducto)).ToListAsync();
    var reservado = await ReservasTienda.DelLocal(db, local.IdLocal);
    var reservadoPorTalle = await ReservasTienda.PorTalle(db, local.IdLocal);
    var tallesPagina = await db.TallesProducto.AsNoTracking().Where(t => ids.Contains(t.IdProducto)).ToListAsync();
    var ofertasPagina = await ofertasTienda.Where(o => ids.Contains(o.IdProducto)).ToListAsync();
    return Results.Ok(new
    {
        total, pagina, tamano,
        items = items.Select(p => ServicioCatalogoTienda.AProductoTienda(p, grupos.GetValueOrDefault(p.IdGrupoProducto), imagenes, reservado, ofertasPagina, hoyCatalogo, tallesPagina.Where(t => t.IdProducto == p.Id), reservadoPorTalle))
    });
}).RequireRateLimiting("tienda");

app.MapGet("/tienda/{alias}/imagenes/{idImagen:int}", async (string alias, int idImagen, HttpContext http, AppDbContext db, AlcanceDatos alcance, SesionActual sesion, AlmacenImagenes almacen, ClienteOpenFoodFacts fuente, CancellationToken cancelar) =>
{
    var local = await LocalesTienda.PorAlias(db, alcance, sesion, alias);
    if (local == null) return Results.NotFound();
    sesion.IdLocal = local.IdLocal;
    var ahoraImagen = DateTimeOffset.UtcNow;
    var imagen = await db.ImagenesProducto.AsNoTracking().FirstOrDefaultAsync(i => i.Id == idImagen, cancelar);
    var producto = imagen == null ? null : await db.Productos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == imagen.IdProducto, cancelar);
    if (imagen == null || producto == null || !ServicioImagenesTienda.Disponible(imagen, producto, local, ahoraImagen, await ConsultaGestionTienda.Vencida(db, local.IdLocal, ahoraImagen)))
        return Results.NotFound();
    var ruta = almacen.Ruta(imagen) ?? await EndpointsImagenes.ReponerOpenFoodFacts(producto, imagen, fuente, almacen, cancelar);
    if (ruta == null) return Results.NotFound();
    http.Response.Headers.CacheControl = "public, max-age=86400";
    return Results.File(ruta, imagen.TipoContenido);
}).RequireRateLimiting("tienda-imagenes");

app.MapImagenesProducto();
app.MapClavesProducto();
app.MapDominioTienda();
app.MapTextoGestion();
app.MapLogoTienda();
app.MapBannerTienda();
app.MapTiendasCerca();
app.MapPedidosTienda();
app.MapOpenGraphTienda();
app.MapPanelPedidos();
app.MapAvisos();
app.MapFiscal();

app.MapGet("/usuarios", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarUsuarios(sesion.Rol ?? "")) return Results.Forbid();
    var localesCuenta = await LocalesDeLaCuenta(db, sesion);
    var locales = await db.Locales.AsNoTracking()
        .Where(l => localesCuenta.Contains(l.IdLocal) && l.Activo)
        .OrderBy(l => l.Nombre)
        .ToListAsync();
    var idsLocal = locales.Select(l => l.IdLocal).ToList();
    var asignaciones = await db.UsuarioLocales.AsNoTracking().Where(x => idsLocal.Contains(x.IdLocal)).ToListAsync();
    var idsUsuarios = asignaciones.Select(a => a.IdUsuario).Distinct().ToList();
    var usuarios = await db.Usuarios.AsNoTracking()
        .Where(u => idsUsuarios.Contains(u.Id) && (u.Rol == Roles.Empleado || u.Rol == Roles.Socio))
        .OrderBy(u => u.Nombre).ThenBy(u => u.NombreUsuario)
        .Take(maxPagina)
        .ToListAsync();
    var nombres = locales.ToDictionary(l => l.IdLocal, l => l.Nombre);
    return Results.Ok(new
    {
        locales = locales.Select(l => new { l.IdLocal, l.Nombre }),
        usuarios = usuarios.Select(u => new
        {
            u.Id,
            nombre = string.IsNullOrWhiteSpace(u.Nombre) ? u.NombreUsuario : u.Nombre,
            u.NombreUsuario,
            u.Rol,
            u.Activo,
            locales = asignaciones.Where(a => a.IdUsuario == u.Id && nombres.ContainsKey(a.IdLocal))
                .Select(a => new { a.IdLocal, nombre = nombres[a.IdLocal] })
        })
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/usuarios", async (UsuarioPedido pedido, AppDbContext db, SesionActual sesion, PasswordHasher<Usuario> hasher) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!PuedeCrearUsuario(sesion.Rol, pedido.Rol)) return Results.Forbid();
    var validacion = ValidarUsuarioPedido(pedido, true);
    if (validacion != null) return Results.BadRequest(validacion);
    if (await db.Usuarios.AnyAsync(u => u.NombreUsuario == pedido.NombreUsuario.Trim()))
        return Results.Conflict("Ya existe ese nombre de usuario.");
    var locales = await LocalesDeLaCuenta(db, sesion);
    var idsLocal = pedido.IdsLocal.Distinct().ToList();
    if (!idsLocal.All(locales.Contains)) return Results.Forbid();
    var usuario = new Usuario
    {
        Nombre = pedido.Nombre.Trim(),
        NombreUsuario = pedido.NombreUsuario.Trim(),
        Rol = pedido.Rol,
        Activo = true
    };
    usuario.HashClave = hasher.HashPassword(usuario, pedido.Clave!);
    db.Usuarios.Add(usuario);
    await db.SaveChangesAsync();
    db.UsuarioLocales.AddRange(idsLocal.Select(idLocal => new UsuarioLocal { IdUsuario = usuario.Id, IdLocal = idLocal }));
    await db.SaveChangesAsync();
    return Results.Created($"/usuarios/{usuario.Id}", new { usuario.Id, usuario.Nombre, usuario.NombreUsuario, usuario.Rol, usuario.Activo });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/usuarios/{id:int}", async (int id, UsuarioPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    if (usuario == null) return Results.NotFound();
    var locales = await LocalesDeLaCuenta(db, sesion);
    if (!await EstaEnLaCuenta(db, id, locales)) return Results.NotFound();
    if (!PuedeEditarUsuario(sesion.Rol, usuario.Rol, pedido.Rol)) return Results.Forbid();
    var validacion = ValidarUsuarioPedido(pedido, false);
    if (validacion != null) return Results.BadRequest(validacion);
    if (await db.Usuarios.AnyAsync(u => u.Id != id && u.NombreUsuario == pedido.NombreUsuario.Trim()))
        return Results.Conflict("Ya existe ese nombre de usuario.");
    var idsLocal = pedido.IdsLocal.Distinct().ToList();
    if (!idsLocal.All(locales.Contains)) return Results.Forbid();
    usuario.Nombre = pedido.Nombre.Trim();
    usuario.NombreUsuario = pedido.NombreUsuario.Trim();
    ServicioUsuarios.CambiarRol(usuario, pedido.Rol);
    var actuales = await db.UsuarioLocales.Where(x => x.IdUsuario == id && locales.Contains(x.IdLocal)).ToListAsync();
    if (ServicioUsuarios.SacoAlgunLocal(actuales.Select(x => x.IdLocal), idsLocal))
        ServicioUsuarios.CortarSesion(usuario);
    db.UsuarioLocales.RemoveRange(actuales);
    db.UsuarioLocales.AddRange(idsLocal.Select(idLocal => new UsuarioLocal { IdUsuario = id, IdLocal = idLocal }));
    await db.SaveChangesAsync();
    return Results.Ok(new { usuario.Id, usuario.Nombre, usuario.NombreUsuario, usuario.Rol, usuario.Activo });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/usuarios/{id:int}/activar", async (int id, AppDbContext db, SesionActual sesion) =>
    await CambiarEstadoUsuario(id, true, db, sesion))
    .RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/usuarios/{id:int}/desactivar", async (int id, AppDbContext db, SesionActual sesion) =>
    await CambiarEstadoUsuario(id, false, db, sesion))
    .RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/usuarios/{id:int}/resetear-clave", async (int id, ResetearClavePedido pedido, AppDbContext db, SesionActual sesion, PasswordHasher<Usuario> hasher) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    var locales = await LocalesDeLaCuenta(db, sesion);
    if (usuario == null || !await EstaEnLaCuenta(db, id, locales)) return Results.NotFound();
    if (!PuedeEditarUsuario(sesion.Rol, usuario.Rol, usuario.Rol)) return Results.Forbid();
    if (!ServicioRegistro.EsClaveValida(pedido.Clave))
        return Results.BadRequest(ServicioRegistro.MensajeClaveInvalida);
    usuario.HashClave = hasher.HashPassword(usuario, pedido.Clave);
    ServicioUsuarios.ClaveCambiada(usuario);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/usuarios/{id:int}/cerrar-sesiones", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.Rol is not (Roles.Dueno or Roles.Admin)) return Results.Forbid();
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    var locales = await LocalesDeLaCuenta(db, sesion);
    if (usuario == null || !await EstaEnLaCuenta(db, id, locales)) return Results.NotFound();
    if (!Permisos.EsRolGestionable(usuario.Rol)) return Results.Forbid();
    ServicioUsuarios.CortarSesion(usuario);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/admin/usuarios", async (AppDbContext db, SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var cuentas = await db.Usuarios.AsNoTracking()
        .Where(u => u.Rol == Roles.Dueno || u.Rol == Roles.Admin)
        .OrderBy(u => u.Nombre).ThenBy(u => u.NombreUsuario)
        .Take(maxPagina)
        .ToListAsync();
    var ids = cuentas.Select(u => u.Id).ToList();
    var vinculos = await db.UsuarioLocales.AsNoTracking().Where(x => ids.Contains(x.IdUsuario)).ToListAsync();
    var idLocales = vinculos.Select(x => x.IdLocal).Distinct().ToList();
    var locales = await db.Locales.AsNoTracking().Where(l => idLocales.Contains(l.IdLocal)).ToDictionaryAsync(l => l.IdLocal);
    var ahora = DateTimeOffset.UtcNow;
    return Results.Ok(cuentas.Select(u => new
    {
        u.Id,
        nombre = string.IsNullOrWhiteSpace(u.Nombre) ? u.NombreUsuario : u.Nombre,
        u.NombreUsuario,
        u.Email,
        u.Rol,
        u.Activo,
        locales = vinculos.Where(v => v.IdUsuario == u.Id && locales.ContainsKey(v.IdLocal)).Select(v =>
        {
            var local = locales[v.IdLocal];
            var abono = ServicioAbono.Estado(local, ahora);
            return new { local.IdLocal, local.Nombre, abono.Estado, abono.Vence };
        })
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/admin/usuarios/{id:int}/creados", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var dueno = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
    if (dueno == null || !ServicioAdmin.EsCuentaRegistrada(dueno.Rol)) return Results.NotFound();
    var idsLocal = await db.UsuarioLocales.Where(x => x.IdUsuario == id).Select(x => x.IdLocal).ToListAsync();
    var idsUsuarios = await db.UsuarioLocales
        .Where(x => idsLocal.Contains(x.IdLocal) && x.IdUsuario != id)
        .Select(x => x.IdUsuario).Distinct().ToListAsync();
    var creados = await db.Usuarios.AsNoTracking()
        .Where(u => idsUsuarios.Contains(u.Id) && (u.Rol == Roles.Empleado || u.Rol == Roles.Socio))
        .OrderBy(u => u.Nombre).ThenBy(u => u.NombreUsuario)
        .Take(maxPagina)
        .ToListAsync();
    return Results.Ok(creados.Select(u => new
    {
        u.Id,
        nombre = string.IsNullOrWhiteSpace(u.Nombre) ? u.NombreUsuario : u.Nombre,
        u.NombreUsuario,
        u.Rol,
        u.Activo
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/usuarios/{id:int}/locales", async (int id, AltaLocalAdminPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    if (usuario == null) return Results.NotFound();
    try
    {
        ServicioAdmin.ValidarDueno(usuario.Rol);
        var yaTieneLocal = await db.UsuarioLocales.AnyAsync(x => x.IdUsuario == usuario.Id);
        var local = ServicioAdmin.AltaLocal(pedido.Nombre, DateTimeOffset.UtcNow, yaTieneLocal);
        await using var transaccion = await db.Database.BeginTransactionAsync();
        db.Locales.Add(local);
        await db.SaveChangesAsync();
        db.UsuarioLocales.Add(new UsuarioLocal { IdUsuario = usuario.Id, IdLocal = local.IdLocal });
        db.MetodosPago.AddRange(ServicioRegistro.MediosIniciales.Select(m => new MetodoPago { IdLocal = local.IdLocal, Descripcion = m }));
        var copiados = await CopiarCatalogoAlLocal(db, usuario.Id, local.IdLocal, pedido, sesion.NombreUsuario ?? "admin");
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return Results.Created($"/admin/usuarios/{id}/locales/{local.IdLocal}", new { local.IdLocal, local.Nombre, estado = local.EstadoAbono, local.Vence, cantidadProductos = copiados });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/locales/{idLocal:int}/pago", async (int idLocal, PagoAdminPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == idLocal);
    if (local == null) return Results.NotFound();
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
        var planes = await ConsultaPlanes.Todos(db);
        var mensual = planes.FirstOrDefault(p => p.Tipo == PlanAbono.Mensual);
        var mesesYa = mensual == null ? 0 : ServicioPlanes.MesesCobrados(await ConsultaPlanes.Aprobados(db, local.IdLocal), mensual);
        var abono = ServicioAbono.RegistrarPagoAdmin(local, DateTimeOffset.UtcNow, pedido.Canal, mensual, mesesYa);
        db.Abonos.Add(abono);
        await db.SaveChangesAsync();
        return Results.Ok(new { local.IdLocal, estado = local.EstadoAbono, local.Vence, abono.Canal });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/locales/{idLocal:int}/anular-pago", async (int idLocal, ClaveAdminPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == idLocal);
    if (local == null) return Results.NotFound();
    var abono = await db.Abonos.IgnoreQueryFilters()
        .Where(a => a.IdLocal == idLocal && a.Estado == Abono.Aprobado && a.Origen == Abono.OrigenAdmin)
        .OrderByDescending(a => a.FechaAcreditacion)
        .ThenByDescending(a => a.Id)
        .FirstOrDefaultAsync();
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
        ServicioAbono.AnularPagoAdmin(local, abono);
        await db.SaveChangesAsync();
        return Results.Ok(new { local.IdLocal, estado = local.EstadoAbono, local.Vence });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/admin/planes", async (AppDbContext db, SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var planes = await ConsultaPlanes.Todos(db);
    return Results.Ok(planes.Select(ServicioPlanes.Vista));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/admin/planes/{id:int}", async (int id, PlanPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var plan = await db.PlanesAbono.FirstOrDefaultAsync(p => p.Id == id);
    if (plan == null) return Results.NotFound();
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
        var antes = new PlanAbono
        {
            Id = plan.Id,
            Nombre = plan.Nombre,
            Tipo = plan.Tipo,
            PrecioMes = plan.PrecioMes,
            PrecioDespues = plan.PrecioDespues,
            Meses = plan.Meses,
            Activo = plan.Activo
        };
        plan.Nombre = pedido.Nombre;
        plan.PrecioMes = pedido.PrecioMes;
        plan.PrecioDespues = pedido.PrecioDespues;
        plan.Meses = pedido.Meses;
        plan.Activo = plan.Tipo == PlanAbono.Mensual || pedido.Activo;
        ServicioPlanes.Validar(plan);
        var ahora = DateTimeOffset.UtcNow;
        var cambio = ServicioCambioPrecio.Detectar(antes, plan, ahora);
        if (cambio != null)
        {
            db.CambiosPrecio.Add(cambio);
            await db.SaveChangesAsync();
            var locales = await db.Locales.IgnoreQueryFilters().Where(l => l.Activo && !l.EsDemo).ToListAsync();
            var abonos = await db.Abonos.IgnoreQueryFilters()
                .Where(a => a.Estado == Abono.Aprobado)
                .ToListAsync();
            foreach (var pactado in ServicioCambioPrecio.Pactar(cambio, locales, abonos, ahora))
                db.PreciosPactados.Add(pactado);
        }
        await db.SaveChangesAsync();
        return Results.Ok(ServicioPlanes.Vista(plan));
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/admin/cortes", async (AppDbContext db, SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var cortes = await db.CortesServicio.AsNoTracking().OrderByDescending(c => c.Inicio).Take(50).ToListAsync();
    var ids = cortes.Select(c => c.Id).ToList();
    var descuentos = await db.DescuentosAbono.IgnoreQueryFilters().AsNoTracking()
        .Where(d => ids.Contains(d.IdCorte)).ToListAsync();
    return Results.Ok(cortes.Select(c => new
    {
        c.Id, c.Inicio, c.Fin, c.Descripcion, c.Creado,
        porcentaje = ServicioCortes.Porcentaje(c.Fin - c.Inicio),
        pendientes = descuentos.Count(d => d.IdCorte == c.Id && d.Estado == DescuentoAbono.Pendiente),
        usados = descuentos.Count(d => d.IdCorte == c.Id && d.Estado == DescuentoAbono.Usado)
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/cortes", async (CortePedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
        var ahora = DateTimeOffset.UtcNow;
        var corte = ServicioCortes.Nuevo(pedido.Inicio, pedido.Fin, pedido.Descripcion, ahora);
        db.CortesServicio.Add(corte);
        await db.SaveChangesAsync();
        var afectados = ServicioCortes.Afectados(await db.Locales.IgnoreQueryFilters().Where(l => !l.EsDemo).ToListAsync(), corte.Inicio);
        foreach (var d in ServicioCortes.Repartir(corte, afectados, ahora))
            db.DescuentosAbono.Add(d);
        await db.SaveChangesAsync();
        return Results.Created($"/admin/cortes/{corte.Id}", new { corte.Id, porcentaje = ServicioCortes.Porcentaje(corte.Fin - corte.Inicio), locales = afectados.Count });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/planes", async (PlanPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
        var orden = 10 + await db.PlanesAbono.CountAsync(p => p.Tipo == PlanAbono.Promo);
        var plan = new PlanAbono
        {
            Nombre = pedido.Nombre,
            Tipo = PlanAbono.Promo,
            PrecioMes = pedido.PrecioMes,
            PrecioDespues = pedido.PrecioDespues,
            Meses = pedido.Meses,
            Activo = true,
            Orden = orden
        };
        ServicioPlanes.Validar(plan);
        db.PlanesAbono.Add(plan);
        await db.SaveChangesAsync();
        return Results.Created($"/admin/planes/{plan.Id}", ServicioPlanes.Vista(plan));
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/admin/locales", async (AppDbContext db, SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var ahora = DateTimeOffset.UtcNow;
    var locales = await db.Locales.AsNoTracking().Where(l => !l.EsDemo).OrderBy(l => l.Nombre).ToListAsync();
    var ids = locales.Select(l => l.IdLocal).ToList();
    var vinculos = await db.UsuarioLocales.AsNoTracking().Where(v => ids.Contains(v.IdLocal)).ToListAsync();
    var idsUsuarios = vinculos.Select(v => v.IdUsuario).Distinct().ToList();
    var usuarios = await db.Usuarios.AsNoTracking()
        .Where(u => idsUsuarios.Contains(u.Id))
        .Select(u => new { u.Id, u.Nombre, u.NombreUsuario, u.Rol })
        .ToListAsync();
    var pares = vinculos.Select(v =>
    {
        var rol = usuarios.FirstOrDefault(u => u.Id == v.IdUsuario)?.Rol ?? "";
        return (v.IdLocal, Rol: rol);
    }).ToList();
    var estados = locales.Where(l => l.Activo).Select(l => ServicioAbono.Estado(l, ahora).Estado).ToList();
    var telefono = await TelefonoVentas(db);
    var precio = ServicioPlanes.PrecioDeLista(await ConsultaPlanes.Todos(db));
    var localesPagos = estados.Count(ServicioAbono.CuentaEnElMes);
    return Results.Ok(new
    {
        totalMes = localesPagos * precio,
        precioMensual = precio,
        localesPagos,
        telefono = ServicioAdmin.MostrarTelefono(telefono),
        email = await EmailVentas(db),
        items = locales.Take(maxPagina).Select(l =>
        {
            var abono = ServicioAbono.Estado(l, ahora);
            var idDueno = vinculos
                .Where(v => v.IdLocal == l.IdLocal)
                .Select(v => usuarios.FirstOrDefault(u => u.Id == v.IdUsuario && u.Rol == Roles.Dueno))
                .FirstOrDefault(u => u != null);
            var dueno = idDueno;
            var cliente = dueno == null ? "" : string.IsNullOrWhiteSpace(dueno.Nombre) ? dueno.NombreUsuario : dueno.Nombre;
            return new
            {
                l.IdLocal,
                l.Nombre,
                l.Activo,
                cliente,
                abono.Estado,
                abono.Vence,
                l.ExentoGestion,
                l.ImporteGestion,
                l.DominioPropioHabilitado,
                l.DominioTienda,
                l.DominioTiendaVerificado,
                empleados = ServicioAdmin.Empleados(pares, l.IdLocal)
            };
        })
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/locales", async (AltaLocalAdminPedido pedido, AppDbContext db, SesionActual sesion, PasswordHasher<Usuario> hasher) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        Usuario? nuevo = null;
        Usuario dueno;
        var yaTieneLocal = false;
        if (pedido.IdDueno > 0)
        {
            dueno = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == pedido.IdDueno) ?? throw new ErrorNegocio("Elegí un dueño.");
            ServicioAdmin.ValidarDueno(dueno.Rol);
            yaTieneLocal = await db.UsuarioLocales.AnyAsync(x => x.IdUsuario == dueno.Id);
        }
        else
        {
            nuevo = ServicioAdmin.NuevoDueno(pedido.NombreDueno, pedido.Email, pedido.NombreUsuario, pedido.ClaveDueno);
            if (await db.Usuarios.AnyAsync(u => u.NombreUsuario == nuevo.NombreUsuario || (nuevo.Email != "" && u.Email == nuevo.Email)))
                return Results.Conflict("Ya existe una cuenta con ese usuario o mail.");
            nuevo.HashClave = hasher.HashPassword(nuevo, pedido.ClaveDueno);
            dueno = nuevo;
        }

        var local = ServicioAdmin.AltaLocal(pedido.Nombre, DateTimeOffset.UtcNow, yaTieneLocal);
        await using var transaccion = await db.Database.BeginTransactionAsync();
        if (nuevo != null) db.Usuarios.Add(nuevo);
        db.Locales.Add(local);
        await db.SaveChangesAsync();
        db.UsuarioLocales.Add(new UsuarioLocal { IdUsuario = dueno.Id, IdLocal = local.IdLocal });
        db.MetodosPago.AddRange(ServicioRegistro.MediosIniciales.Select(m => new MetodoPago { IdLocal = local.IdLocal, Descripcion = m }));
        var copiados = await CopiarCatalogoAlLocal(db, dueno.Id, local.IdLocal, pedido, sesion.NombreUsuario ?? "admin");
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return Results.Created($"/admin/locales/{local.IdLocal}", new { local.IdLocal, local.Nombre, dueno.Id, cantidadProductos = copiados });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/locales/{idLocal:int}/vencimiento", async (int idLocal, VencimientoAdminPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == idLocal);
    if (local == null) return Results.NotFound();
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
        ServicioAdmin.CambiarVencimiento(local, ServicioAdmin.InterpretarVencimiento(pedido.Vence));
        await db.SaveChangesAsync();
        return Results.Ok(new { local.IdLocal, local.Vence });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/locales/{idLocal:int}/desactivar", async (int idLocal, ClaveAdminPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
    await CambiarActivoLocal(idLocal, false, pedido, db, sesion, config)).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/locales/{idLocal:int}/activar", async (int idLocal, ClaveAdminPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
    await CambiarActivoLocal(idLocal, true, pedido, db, sesion, config)).RequireAuthorization().RequireRateLimiting("api");

app.MapGestionTienda();

app.MapGet("/admin/ventas/telefono", async (AppDbContext db, SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var telefono = await TelefonoVentas(db);
    return Results.Ok(new { telefono = ServicioAdmin.MostrarTelefono(telefono) });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/admin/ventas/telefono", async (TelefonoVentasPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
        var valor = ServicioAdmin.GuardarTelefonoVentas(pedido.Telefono);
        var email = ServicioAdmin.GuardarEmailVentas(pedido.Email);
        await GuardarAjuste(db, Ajuste.TelefonoVentas, valor);
        await GuardarAjuste(db, Ajuste.EmailVentas, email);
        await db.SaveChangesAsync();
        return Results.Ok(new { telefono = ServicioAdmin.MostrarTelefono(valor), email });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapSitemap();

app.MapGet("/planes", async (AppDbContext db) =>
{
    var planes = await ConsultaPlanes.Todos(db);
    return Results.Ok(planes.Where(p => p.Activo).Select(ServicioPlanes.Vista));
}).RequireRateLimiting("api");

app.MapGet("/ventas/contacto", async (AppDbContext db, IDataProtectionProvider proteccion) =>
{
    var telefono = await TelefonoVentas(db);
    return Results.Ok(new
    {
        telefono = ServicioAdmin.MostrarTelefono(telefono),
        url = UrlContacto(telefono),
        email = await EmailVentas(db),
        formularioActivo = await FormularioContactoActivo(db),
        apertura = AperturaContacto(proteccion)
    });
}).RequireRateLimiting("api");

app.MapPost("/ventas/contacto", async (MensajeContactoPedido pedido, HttpContext http, AppDbContext db, IDataProtectionProvider proteccion, IConfiguration config, IWebHostEnvironment env, IHttpClientFactory clientes) =>
{
    if (ServicioContacto.EsCebo(pedido.Sitio)) return Results.Ok();
    if (ClavesCaptcha(config, env) is { } captcha)
    {
        var falta = ServicioCaptcha.Falta(pedido.Captcha);
        if (falta != null) return Results.BadRequest(falta);
        var ok = await CaptchaValido(clientes, captcha.Secreto, pedido.Captcha!, http.Connection.RemoteIpAddress?.ToString());
        if (!ok) return Results.BadRequest("No pudimos comprobar el captcha. Probá de nuevo.");
    }
    var transcurrido = EdadApertura(proteccion, pedido.Apertura);
    if (transcurrido == null)
        return Results.BadRequest("Volvé a cargar la página y enviá de nuevo.");
    var rechazo = ServicioContacto.RechazoPorTiempo(transcurrido.Value);
    if (rechazo != null)
        return Results.BadRequest(rechazo);
    if (!await FormularioContactoActivo(db))
        return Results.BadRequest("El formulario de contacto está desactivado.");
    try
    {
        var mensaje = ServicioContacto.Nuevo(pedido.Nombre, pedido.Correo, pedido.Mensaje, DateTimeOffset.UtcNow);
        db.MensajesContacto.Add(mensaje);
        await db.SaveChangesAsync();
        return Results.Created($"/ventas/contacto/{mensaje.Id}", new { enviado = true });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireRateLimiting("contacto");

app.MapPost("/arrepentimiento", async (ArrepentimientoPedido pedido, AppDbContext db, IHttpClientFactory clientes, IConfiguration config, ILoggerFactory logs) =>
{
    if (ServicioContacto.EsCebo(pedido.Sitio)) return Results.Ok(new { codigo = "" });
    try
    {
        var ahora = DateTimeOffset.UtcNow;
        Abono? pago = null;
        if (pedido.IdLocal is { } idLocal)
        {
            var abonos = await db.Abonos.IgnoreQueryFilters()
                .Where(a => a.IdLocal == idLocal)
                .ToListAsync();
            pago = ServicioArrepentimiento.PagoAsociado(abonos);
        }
        else
        {
            var mail = (pedido.Correo ?? "").Trim().ToLowerInvariant();
            var ids = await db.Usuarios.AsNoTracking()
                .Where(u => u.Email == mail && u.Rol == Roles.Dueno)
                .SelectMany(u => db.UsuarioLocales.Where(v => v.IdUsuario == u.Id).Select(v => v.IdLocal))
                .Distinct()
                .ToListAsync();
            var abonos = await db.Abonos.IgnoreQueryFilters().Where(a => ids.Contains(a.IdLocal)).ToListAsync();
            pago = ServicioArrepentimiento.PagoAsociado(abonos);
        }
        var tramite = ServicioArrepentimiento.Nuevo(pedido.Nombre, pedido.Correo ?? "", pedido.Local, pedido.Mensaje, ahora, pago);
        db.Arrepentimientos.Add(tramite);
        await db.SaveChangesAsync();
        tramite.MailEnviado = await EnviarCorreoArrepentimiento(clientes, config, logs, tramite, "Recibimos tu pedido de arrepentimiento");
        await db.SaveChangesAsync();
        return Results.Ok(new { codigo = tramite.Codigo, dentroDePlazo = tramite.DentroDePlazo });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireRateLimiting("contacto");

app.MapPost("/tienda/{alias}/arrepentimiento", async (string alias, ArrepentimientoPedido pedido, AppDbContext db, AlcanceDatos alcance, SesionActual sesion, IHttpClientFactory clientes, IConfiguration config, ILoggerFactory logs, ColaPush cola) =>
{
    if (ServicioContacto.EsCebo(pedido.Sitio)) return Results.Ok(new { codigo = "" });
    var local = await LocalesTienda.PorAlias(db, alcance, sesion, alias);
    if (local == null) return Results.NotFound();
    if (pedido.NumeroPedido is not { } numero)
        return Results.BadRequest("Indicá el número de pedido.");
    try
    {
        var pedidoTienda = await db.PedidosTienda.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.IdLocal == local.IdLocal && p.Numero == numero);
        if (pedidoTienda == null)
            return Results.BadRequest("No encontramos ese pedido en esta tienda.");
        var ahora = DateTimeOffset.UtcNow;
        var tramite = ServicioArrepentimiento.DeLaTienda(local.IdLocal, local.Nombre, pedidoTienda, pedido.Nombre, pedido.Correo, pedido.Mensaje, ahora);
        db.Arrepentimientos.Add(tramite);
        await db.SaveChangesAsync();

        var vinculos = await db.UsuarioLocales.IgnoreQueryFilters().Where(v => v.IdLocal == local.IdLocal).ToListAsync();
        var ids = vinculos.Select(v => v.IdUsuario).ToList();
        var usuarios = await db.Usuarios.IgnoreQueryFilters().Where(u => ids.Contains(u.Id)).ToListAsync();
        var prefs = await db.PreferenciasAviso.IgnoreQueryFilters().Where(p => p.IdLocal == local.IdLocal).ToListAsync();
        var empleadoVe = await PermisoPedidosTienda.EmpleadoHabilitado(db, local.IdLocal);
        var avisos = ServicioAvisos.DePedido(ServicioAvisos.Arrepentimiento, pedidoTienda, vinculos, usuarios, prefs, empleadoVe, ahora);
        db.Avisos.AddRange(avisos.Avisos);
        await db.SaveChangesAsync();
        cola.Encolar(new MensajePush(local.IdLocal, avisos.IdsUsuarioPush, avisos.Titulo, avisos.Texto, $"/mi-tienda/pedidos"));

        tramite.MailEnviado = await EnviarCorreoArrepentimiento(clientes, config, logs, tramite, "Recibimos tu arrepentimiento del pedido");
        await db.SaveChangesAsync();
        return Results.Ok(new { codigo = tramite.Codigo, dentroDePlazo = tramite.DentroDePlazo });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireRateLimiting("contacto");

app.MapGet("/admin/arrepentimientos", async (AppDbContext db, SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var ahora = DateTimeOffset.UtcNow;
    var items = await db.Arrepentimientos.AsNoTracking()
        .Where(a => a.IdLocal == null)
        .OrderByDescending(a => a.Creado)
        .Take(maxPagina)
        .ToListAsync();
    return Results.Ok(items.Select(a => new
    {
        a.Codigo, a.Nombre, a.Correo, a.Local, a.Mensaje, a.Estado, a.Creado,
        a.IdAbono, a.DentroDePlazo, a.Motivo, a.Nota, a.MailEnviado,
        diasRestantes = ServicioArrepentimiento.DiasRestantes(a, ahora)
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/arrepentimientos/{codigo}/resolver", async (
    string codigo, ResolverArrepentimientoPedido pedido, AppDbContext db, SesionActual sesion,
    ClienteMercadoPago mp, IConfiguration config, IHttpClientFactory clientes, ILoggerFactory logs) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    try { ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]); }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }

    var tramite = await db.Arrepentimientos.FirstOrDefaultAsync(a => a.Codigo == codigo && a.IdLocal == null);
    if (tramite == null) return Results.NotFound();
    var ahora = DateTimeOffset.UtcNow;
    var quien = sesion.NombreUsuario ?? "admin";
    try
    {
        if (pedido.Accion == "rechazar")
            ServicioArrepentimiento.Rechazar(tramite, pedido.Motivo, ahora, quien);
        else if (pedido.Accion == "reintegrar")
        {
            if (!pedido.AMano && tramite.IdAbono is { } idAbono)
            {
                var abono = await db.Abonos.IgnoreQueryFilters().FirstOrDefaultAsync(a => a.Id == idAbono);
                var local = abono == null ? null : await db.Locales.IgnoreQueryFilters().FirstOrDefaultAsync(l => l.IdLocal == abono.IdLocal);
                if (abono == null || local == null || string.IsNullOrEmpty(abono.IdPagoMp))
                    return Results.BadRequest("No hay un pago de Mercado Pago para reintegrar. Usá a mano.");
                if (local.IdSuscripcionMp != null && local.EstadoSuscripcion is not (ServicioAbono.SinDebito or ServicioAbono.DebitoCancelado))
                {
                    try { await mp.CancelarSuscripcion(local.IdSuscripcionMp); }
                    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
                    {
                        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo cancelar el débito al reintegrar {Codigo}", codigo);
                        return Results.Json("No se pudo cancelar el débito. Probá de nuevo.", statusCode: StatusCodes.Status502BadGateway);
                    }
                }
                await mp.ReembolsarPago(abono.IdPagoMp);
                ServicioAbono.Reintegrar(local, abono);
            }
            ServicioArrepentimiento.Reintegrar(tramite, pedido.Nota, pedido.AMano, ahora, quien);
        }
        else return Results.BadRequest("Acción inválida.");
        await db.SaveChangesAsync();
        tramite.MailEnviado = await EnviarCorreoArrepentimiento(clientes, config, logs, tramite,
            tramite.Estado == Arrepentimiento.Reintegrado ? "Tu arrepentimiento fue reintegrado" : "Tu arrepentimiento fue rechazado");
        await db.SaveChangesAsync();
        return Results.Ok(new { tramite.Codigo, tramite.Estado });
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo reintegrar {Codigo}", codigo);
        return Results.Json("No se pudo reintegrar en Mercado Pago.", statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/arrepentimientos-tienda", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var ahora = DateTimeOffset.UtcNow;
    var items = await db.Arrepentimientos.AsNoTracking()
        .Where(a => a.IdLocal == sesion.IdLocal)
        .OrderByDescending(a => a.Creado)
        .Take(20)
        .ToListAsync();
    return Results.Ok(items.Select(a => new
    {
        a.Codigo, a.Nombre, a.Correo, a.Mensaje, a.Estado, a.Creado,
        a.IdPedidoTienda, a.DentroDePlazo, a.Motivo, a.Nota, a.MailEnviado,
        diasRestantes = ServicioArrepentimiento.DiasRestantes(a, ahora)
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/arrepentimientos-tienda/{codigo}/resolver", async (
    string codigo, ResolverArrepentimientoPedido pedido, AppDbContext db, SesionActual sesion,
    ClienteMercadoPagoLocal mpLocal, IDataProtectionProvider proteccion, IHttpClientFactory clientes, IConfiguration config, ILoggerFactory logs) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var tramite = await db.Arrepentimientos.FirstOrDefaultAsync(a => a.Codigo == codigo && a.IdLocal == sesion.IdLocal);
    if (tramite == null) return Results.NotFound();
    var ahora = DateTimeOffset.UtcNow;
    var quien = sesion.NombreUsuario ?? "dueño";
    try
    {
        if (pedido.Accion == "rechazar")
            ServicioArrepentimiento.Rechazar(tramite, pedido.Motivo, ahora, quien);
        else if (pedido.Accion == "reintegrar")
        {
            if (tramite.IdPedidoTienda is { } idPedido)
            {
                var pedidoTienda = await db.PedidosTienda.FirstOrDefaultAsync(p => p.Id == idPedido && p.IdLocal == sesion.IdLocal);
                if (pedidoTienda != null)
                {
                    var resultado = ServicioPagoPedidoTienda.ReintegrarPorArrepentimiento(pedidoTienda, ahora);
                    if (resultado.ReembolsarMp && !string.IsNullOrEmpty(pedidoTienda.IdPagoMp))
                    {
                        var token = await PagosPedidoTienda.Token(db, mpLocal, proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito), config, sesion.IdLocal.Value);
                        if (token == null) return Results.BadRequest("No hay cuenta de Mercado Pago conectada.");
                        await mpLocal.ReembolsarPago(token, pedidoTienda.IdPagoMp);
                    }
                    if (resultado.AnularGestion)
                    {
                        var deuda = await db.GestionesTienda.FirstOrDefaultAsync(g => g.IdPedido == pedidoTienda.Id);
                        ServicioGestionTienda.Anular(deuda);
                    }
                }
            }
            ServicioArrepentimiento.Reintegrar(tramite, pedido.Nota, pedido.AMano || tramite.IdPedidoTienda == null, ahora, quien);
        }
        else return Results.BadRequest("Acción inválida.");
        await db.SaveChangesAsync();
        tramite.MailEnviado = await EnviarCorreoArrepentimiento(clientes, config, logs, tramite,
            tramite.Estado == Arrepentimiento.Reintegrado ? "Tu arrepentimiento fue aceptado" : "Tu arrepentimiento fue rechazado");
        await db.SaveChangesAsync();
        return Results.Ok(new { tramite.Codigo, tramite.Estado });
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo reintegrar la tienda {Codigo}", codigo);
        return Results.Json("No se pudo reintegrar en Mercado Pago.", statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/admin/contacto", async (AppDbContext db, SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    await PurgarMensajesLeidos(db);
    var mensajes = await db.MensajesContacto.AsNoTracking()
        .OrderBy(m => m.Leido != null)
        .ThenByDescending(m => m.Creado)
        .Take(maxPagina)
        .ToListAsync();
    return Results.Ok(new
    {
        activo = await FormularioContactoActivo(db),
        items = mensajes.Select(m => new
        {
            m.Id,
            m.Nombre,
            m.Correo,
            m.Mensaje,
            m.Creado,
            m.Leido,
            vence = m.Leido?.AddDays(ServicioContacto.DiasHastaBorrar)
        })
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/contacto/{id:int}/leido", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var mensaje = await db.MensajesContacto.FirstOrDefaultAsync(m => m.Id == id);
    if (mensaje == null) return Results.NotFound();
    ServicioContacto.MarcarLeido(mensaje, DateTimeOffset.UtcNow);
    await db.SaveChangesAsync();
    return Results.Ok(new { mensaje.Id, mensaje.Leido, vence = mensaje.Leido?.AddDays(ServicioContacto.DiasHastaBorrar) });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/admin/contacto", async (FormularioContactoPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
        await GuardarAjuste(db, Ajuste.FormularioContacto, pedido.Activo ? "1" : "0");
        await db.SaveChangesAsync();
        return Results.Ok(new { activo = pedido.Activo });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/usuarios/{id:int}/admin", async (int id, ClaveAdminPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    if (usuario == null) return Results.NotFound();
    if (usuario.Rol == Roles.Admin) return Results.BadRequest("Ese usuario ya es administrador.");
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    ServicioUsuarios.CambiarRol(usuario, Roles.Admin);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/usuarios/{id:int}/clave", async (int id, CambioClaveAdminPedido pedido, AppDbContext db, SesionActual sesion, PasswordHasher<Usuario> hasher, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    if (usuario == null) return Results.NotFound();
    try
    {
        var clave = ServicioAdmin.ValidarCambioClave(usuario.Rol, pedido.Clave, pedido.ClaveSecreta, config["Admin:Clave"]);
        usuario.HashClave = hasher.HashPassword(usuario, clave);
        ServicioUsuarios.ClaveCambiada(usuario);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/usuarios/{id:int}/bloquear", async (int id, ClaveAdminPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    if (sesion.IdUsuario == null) return Results.Unauthorized();
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    if (usuario == null) return Results.NotFound();
    var otros = await db.Usuarios.CountAsync(u => u.Rol == Roles.Admin && u.Activo && u.Id != id);
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
        ServicioAdmin.AsegurarAdminRestante(usuario.Rol, otros);
        ServicioAdmin.Bloquear(usuario, sesion.IdUsuario.Value);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/admin/usuarios/{id:int}", async (int id, [FromBody] ClaveAdminPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    if (sesion.IdUsuario == null) return Results.Unauthorized();
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    if (usuario == null) return Results.NotFound();
    var otros = await db.Usuarios.CountAsync(u => u.Rol == Roles.Admin && u.Activo && u.Id != id);
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
        ServicioAdmin.ValidarEliminar(sesion.IdUsuario.Value, id);
        ServicioAdmin.AsegurarAdminRestante(usuario.Rol, otros);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    var vinculos = await db.UsuarioLocales.Where(x => x.IdUsuario == id).ToListAsync();
    db.UsuarioLocales.RemoveRange(vinculos);
    db.Usuarios.Remove(usuario);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/admin/usuarios/{id:int}/cerrar-sesiones", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    if (usuario == null) return Results.NotFound();
    if (usuario.Rol is not (Roles.Dueno or Roles.Admin or Roles.Empleado or Roles.Socio)) return Results.Forbid();
    ServicioUsuarios.CortarSesion(usuario);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/productos/grupos", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var grupos = await db.GrupoProductos.OrderBy(g => g.NombreGrupo)
        .Select(g => new { g.IdGrupoProducto, g.NombreGrupo })
        .Take(maxPagina)
        .ToListAsync();
    return Results.Ok(grupos);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/medios-pago", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var medios = await db.MetodosPago.OrderBy(m => m.Descripcion).ToListAsync();
    return Results.Ok(medios.Select(VistaMedio));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/medios-pago", async (MetodoPagoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarMetodosPago(sesion.Rol ?? "")) return Results.Forbid();
    var descripcion = pedido.Descripcion.Trim();
    if (descripcion.Length == 0) return Results.BadRequest("La descripción es obligatoria.");
    if (await db.MetodosPago.AnyAsync(m => m.Descripcion.ToLower() == descripcion.ToLower()))
        return Results.Conflict("Ya existe ese medio de pago.");
    string integracion;
    int descuento, recargo;
    try
    {
        integracion = IntegracionPago.Normalizar(pedido.Integracion);
        ServicioDescuentoMedio.ValidarAjuste(pedido.DescuentoPorcentaje, pedido.RecargoPorcentaje);
        descuento = pedido.DescuentoPorcentaje;
        recargo = pedido.RecargoPorcentaje;
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    var medio = new MetodoPago
    {
        IdLocal = sesion.IdLocal.Value,
        Descripcion = descripcion,
        Integracion = integracion,
        DescuentoPorcentaje = descuento,
        RecargoPorcentaje = recargo
    };
    db.MetodosPago.Add(medio);
    await db.SaveChangesAsync();
    return Results.Created($"/medios-pago/{medio.Id}", VistaMedio(medio));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/medios-pago/{id:int}", async (int id, MetodoPagoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarMetodosPago(sesion.Rol ?? "")) return Results.Forbid();
    var medio = await db.MetodosPago.FirstOrDefaultAsync(m => m.Id == id);
    if (medio == null) return Results.NotFound();
    var descripcion = pedido.Descripcion.Trim();
    if (descripcion.Length == 0) return Results.BadRequest("La descripción es obligatoria.");
    if (await db.MetodosPago.AnyAsync(m => m.Id != id && m.Descripcion.ToLower() == descripcion.ToLower()))
        return Results.Conflict("Ya existe ese medio de pago.");
    string integracion;
    int descuento, recargo;
    try
    {
        integracion = IntegracionPago.Normalizar(pedido.Integracion);
        ServicioDescuentoMedio.ValidarAjuste(pedido.DescuentoPorcentaje, pedido.RecargoPorcentaje);
        descuento = pedido.DescuentoPorcentaje;
        recargo = pedido.RecargoPorcentaje;
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    medio.Descripcion = descripcion;
    medio.Integracion = integracion;
    medio.DescuentoPorcentaje = descuento;
    medio.RecargoPorcentaje = recargo;
    await db.SaveChangesAsync();
    return Results.Ok(VistaMedio(medio));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/medios-pago/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarMetodosPago(sesion.Rol ?? "")) return Results.Forbid();
    var medio = await db.MetodosPago.FirstOrDefaultAsync(m => m.Id == id);
    if (medio == null) return Results.NotFound();
    medio.Activo = false;
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/medios-pago/{id:int}/activar", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarMetodosPago(sesion.Rol ?? "")) return Results.Forbid();
    var medio = await db.MetodosPago.FirstOrDefaultAsync(m => m.Id == id);
    if (medio == null) return Results.NotFound();
    medio.Activo = true;
    await db.SaveChangesAsync();
    return Results.Ok(VistaMedio(medio));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/proveedores", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    var proveedores = await db.Proveedores.OrderBy(p => p.Nombre).Take(maxPagina).ToListAsync();
    var productos = await ProductosPorProveedor(db);
    var ultimas = await db.OrdenesCompra
        .GroupBy(o => o.IdProveedor).Select(g => new { g.Key, Fecha = g.Max(o => o.Fecha) })
        .ToDictionaryAsync(x => x.Key, x => x.Fecha);
    return Results.Ok(proveedores.Select(p => new
    {
        p.Id,
        p.Nombre,
        p.TipoProductos,
        p.Telefono,
        p.Activo,
        cantidadProductos = productos.GetValueOrDefault(p.Id),
        ultimaOrden = ultimas.TryGetValue(p.Id, out var f) ? f : (DateTimeOffset?)null
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/proveedores/plantilla", (SesionActual sesion) =>
{
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    return Results.File(ExcelProveedor.Plantilla(), ExcelProveedor.TipoContenido, "plantilla-proveedor.xlsx");
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/proveedores/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    var p = await db.Proveedores.FirstOrDefaultAsync(x => x.Id == id);
    if (p == null) return Results.NotFound();
    var ultima = await db.OrdenesCompra.Include(o => o.Lineas)
        .Where(o => o.IdProveedor == id).OrderByDescending(o => o.Fecha).FirstOrDefaultAsync();
    return Results.Ok(new
    {
        p.Id,
        p.Nombre,
        p.TipoProductos,
        p.Telefono,
        p.Activo,
        urlContacto = UrlContacto(p.Telefono),
        cantidadProductos = (await ProductosPorProveedor(db)).GetValueOrDefault(id),
        ultimaOrden = ultima == null ? null : OrdenDto(ultima)
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/proveedores", async (ProveedorPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    var error = ValidarProveedorPedido(pedido);
    if (error != null) return Results.BadRequest(error);
    var nombre = pedido.Nombre.Trim();
    if (await db.Proveedores.AnyAsync(p => p.Nombre.ToLower() == nombre.ToLower()))
        return Results.Conflict("Ya existe ese proveedor.");
    var proveedor = new Proveedor
    {
        IdLocal = sesion.IdLocal.Value,
        Nombre = nombre,
        TipoProductos = pedido.TipoProductos.Trim(),
        Telefono = pedido.Telefono.Trim()
    };
    db.Proveedores.Add(proveedor);
    await db.SaveChangesAsync();
    return Results.Created($"/proveedores/{proveedor.Id}", proveedor);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/proveedores/{id:int}", async (int id, ProveedorPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    var proveedor = await db.Proveedores.FirstOrDefaultAsync(p => p.Id == id);
    if (proveedor == null) return Results.NotFound();
    var error = ValidarProveedorPedido(pedido);
    if (error != null) return Results.BadRequest(error);
    var nombre = pedido.Nombre.Trim();
    if (await db.Proveedores.AnyAsync(p => p.Id != id && p.Nombre.ToLower() == nombre.ToLower()))
        return Results.Conflict("Ya existe ese proveedor.");
    proveedor.Nombre = nombre;
    proveedor.TipoProductos = pedido.TipoProductos.Trim();
    proveedor.Telefono = pedido.Telefono.Trim();
    await db.SaveChangesAsync();
    return Results.Ok(proveedor);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/proveedores/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    var proveedor = await db.Proveedores.FirstOrDefaultAsync(p => p.Id == id);
    if (proveedor == null) return Results.NotFound();
    if (await db.OrdenesCompra.AnyAsync(o => o.IdProveedor == id))
    {
        proveedor.Activo = false;
        await db.SaveChangesAsync();
        return Results.Ok(new { desactivado = true });
    }
    await db.Productos.Where(p => p.IdProveedor == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.IdProveedor, 0));
    await db.ProductosProveedor.Where(v => v.IdProveedor == id).ExecuteDeleteAsync();
    db.Proveedores.Remove(proveedor);
    await db.SaveChangesAsync();
    return Results.Ok(new { desactivado = false });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/proveedores/{id:int}/productos", async (int id, AppDbContext db, SesionActual sesion, string? q, int pagina = 1, int tamano = 20) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    tamano = Math.Clamp(tamano, 1, 50);
    pagina = Math.Max(1, pagina);
    var vinculados = db.ProductosProveedor.Where(v => v.IdProveedor == id);
    var consulta = db.Productos.Where(p => p.IdProveedor == id || vinculados.Any(v => v.IdProducto == p.Id));
    var patron = Busqueda.Patron(q);
    if (patron != null)
        consulta = consulta.Where(p => EF.Functions.ILike(p.Nombre, patron) || EF.Functions.ILike(p.Codigo, patron));
    var total = await consulta.CountAsync();
    var productos = await consulta.OrderBy(p => p.Nombre).Skip((pagina - 1) * tamano).Take(tamano)
        .Select(p => new { p.Id, p.Nombre, p.Cantidad }).ToListAsync();
    var ids = productos.Select(p => p.Id).ToList();
    var packs = await vinculados.Where(v => ids.Contains(v.IdProducto)).ToDictionaryAsync(v => v.IdProducto);
    var items = productos.Select(p => new
    {
        idProducto = p.Id,
        p.Nombre,
        stock = p.Cantidad,
        nombrePack = packs.TryGetValue(p.Id, out var v) ? v.NombrePack : "",
        unidadesPack = packs.TryGetValue(p.Id, out var w) ? w.UnidadesPack : 1
    });
    return Results.Ok(new { total, pagina, tamano, items });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/proveedores/{id:int}/productos/{idProducto:int}", async (int id, int idProducto, PackProductoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    if (!await db.Proveedores.AnyAsync(p => p.Id == id)) return Results.NotFound();
    var producto = await db.Productos.FirstOrDefaultAsync(p => p.Id == idProducto);
    if (producto == null) return Results.NotFound();
    try
    {
        var existente = await db.ProductosProveedor.FirstOrDefaultAsync(v => v.IdProveedor == id && v.IdProducto == idProducto);
        var vinculo = ServicioVinculosProveedor.Fijar(existente, producto, id, pedido.NombrePack, pedido.UnidadesPack);
        if (existente == null) db.ProductosProveedor.Add(vinculo);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/proveedores/{id:int}/productos/{idProducto:int}", async (int id, int idProducto, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    await db.ProductosProveedor.Where(v => v.IdProveedor == id && v.IdProducto == idProducto).ExecuteDeleteAsync();
    await db.Productos.Where(p => p.Id == idProducto && p.IdProveedor == id)
        .ExecuteUpdateAsync(s => s.SetProperty(p => p.IdProveedor, 0));
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/proveedores/{id:int}/activar", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    var proveedor = await db.Proveedores.FirstOrDefaultAsync(p => p.Id == id);
    if (proveedor == null) return Results.NotFound();
    proveedor.Activo = true;
    await db.SaveChangesAsync();
    return Results.Ok(proveedor);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/proveedores/{id:int}/catalogo/revisar", async (int id, ArchivoExcelPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    if (!await db.Proveedores.AnyAsync(p => p.Id == id)) return Results.NotFound();
    try
    {
        var filas = ExcelProveedor.LeerCatalogo(DecodificarBase64(pedido.Archivo));
        var config = await ConfiguracionDelLocal(db, sesion);
        var productos = await ProductosPorCodigo(db, filas);
        var revision = ServicioCatalogoProveedor.Revisar(filas, productos, id, config.FactorGanancia, config.Iva);
        return Results.Ok(new { filas, revision.Validas, revision.Invalidas });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/proveedores/{id:int}/catalogo/confirmar", async (int id, ConfirmarCatalogoPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    if (pedido.Filas.Count == 0) return Results.BadRequest("No hay productos para importar.");
    if (pedido.Filas.Count > ExcelProveedor.MaxFilas) return Results.BadRequest($"Máximo {ExcelProveedor.MaxFilas} productos por vez.");
    if (!await db.Proveedores.AnyAsync(p => p.Id == id && p.Activo)) return Results.NotFound();
    var filas = pedido.Filas.Select(f => new FilaCatalogo
    {
        Fila = f.Fila,
        Codigo = f.Codigo ?? "",
        Nombre = f.Nombre ?? "",
        Costo = f.Costo,
        Cantidad = f.Cantidad
    }).ToList();
    var config = await ConfiguracionDelLocal(db, sesion);
    var productos = await ProductosPorCodigo(db, filas);
    var resultado = ServicioCatalogoProveedor.Aplicar(
        filas, productos, id, sesion.IdLocal.Value, config.FactorGanancia, config.Iva, sesion.NombreUsuario ?? "sistema");
    db.Productos.AddRange(resultado.Nuevos);
    await db.SaveChangesAsync();
    return Results.Ok(new { creados = resultado.Nuevos.Count, resultado.Actualizados, resultado.Invalidas });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/proveedores/{id:int}/ordenes", async (int id, OrdenCompraPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    if (pedido.Lineas.Count > 500) return Results.BadRequest("Máximo 500 productos por orden.");
    var proveedor = await db.Proveedores.FirstOrDefaultAsync(p => p.Id == id && p.Activo);
    if (proveedor == null) return Results.NotFound();
    try
    {
        var ids = pedido.Lineas.Select(l => l.IdProducto).Distinct().ToList();
        var productos = await db.Productos.Where(p => ids.Contains(p.Id)).ToListAsync();
        var lineas = pedido.Lineas.Select(l => new LineaOrdenPedida
        {
            IdProducto = l.IdProducto, Cantidad = l.Cantidad, NombrePack = l.NombrePack, UnidadesPack = l.UnidadesPack
        }).ToList();
        var orden = ServicioOrdenCompra.Armar(
            id, sesion.IdLocal.Value, lineas, productos, sesion.IdUsuario, sesion.NombreUsuario ?? "sistema", DateTimeOffset.UtcNow);
        var vinculos = await db.ProductosProveedor.Where(v => v.IdProveedor == id && ids.Contains(v.IdProducto)).ToListAsync();
        foreach (var l in lineas.DistinctBy(x => x.IdProducto))
        {
            var nuevo = ServicioVinculosProveedor.Asegurar(vinculos, productos.First(p => p.Id == l.IdProducto), id, l.NombrePack, l.UnidadesPack);
            if (nuevo != null) db.ProductosProveedor.Add(nuevo);
        }
        db.OrdenesCompra.Add(orden);
        await db.SaveChangesAsync();
        var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
        var texto = ServicioOrdenCompra.TextoWhatsApp(local.Nombre, proveedor.Nombre, orden.Fecha, orden.Lineas);
        return Results.Ok(new
        {
            orden = OrdenDto(orden),
            nombreLocal = local.Nombre,
            textoWhatsApp = texto,
            urlWhatsApp = UrlContacto(proveedor.Telefono, texto)
        });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/ordenes-compra/{id:int}/excel", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    var orden = await db.OrdenesCompra.Include(o => o.Lineas).FirstOrDefaultAsync(o => o.Id == id);
    if (orden == null) return Results.NotFound();
    var proveedor = await db.Proveedores.FirstAsync(p => p.Id == orden.IdProveedor);
    var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    var archivo = ExcelProveedor.Orden(local.Nombre, proveedor, orden);
    return Results.File(archivo, ExcelProveedor.TipoContenido, $"orden-{orden.Id}.xlsx");
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/proveedores/{id:int}/ordenes", async (int id, AppDbContext db, SesionActual sesion, int pagina = 1, int tamano = 20) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    tamano = Math.Clamp(tamano, 1, 50);
    pagina = Math.Max(1, pagina);
    var consulta = db.OrdenesCompra.Where(o => o.IdProveedor == id);
    var total = await consulta.CountAsync();
    var items = await consulta
        .OrderBy(o => o.FechaRecepcion != null).ThenByDescending(o => o.Fecha)
        .Skip((pagina - 1) * tamano).Take(tamano)
        .Select(o => new
        {
            o.Id,
            o.Fecha,
            o.NombreUsuario,
            cantidadLineas = o.Lineas.Count,
            recibida = o.FechaRecepcion != null,
            o.FechaRecepcion,
            o.NombreUsuarioRecepcion
        })
        .ToListAsync();
    return Results.Ok(new { total, pagina, tamano, items });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/ordenes-compra/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    var orden = await db.OrdenesCompra.Include(o => o.Lineas).FirstOrDefaultAsync(o => o.Id == id);
    if (orden == null) return Results.NotFound();
    var proveedor = await db.Proveedores.FirstOrDefaultAsync(p => p.Id == orden.IdProveedor);
    return Results.Ok(new { orden = OrdenDto(orden), nombreProveedor = proveedor?.Nombre ?? "" });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/ordenes-compra/{id:int}/recibir", async (int id, RecibirOrdenPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarProveedores(sesion.Rol ?? "")) return Results.Forbid();
    if (pedido.Lineas.Count > 500) return Results.BadRequest("Máximo 500 líneas por orden.");
    var orden = await db.OrdenesCompra.Include(o => o.Lineas).FirstOrDefaultAsync(o => o.Id == id);
    if (orden == null) return Results.NotFound();
    try
    {
        var ids = orden.Lineas.Select(l => l.IdProducto).ToList();
        var productos = await db.Productos.Where(p => ids.Contains(p.Id)).ToListAsync();
        var recibidas = pedido.Lineas.Select(l => new LineaRecibida { IdLinea = l.IdLinea, Cantidad = l.Cantidad });
        var resultado = ServicioRecepcionOrden.Recibir(
            orden, recibidas, productos, sesion.IdUsuario, sesion.NombreUsuario ?? "sistema", DateTimeOffset.UtcNow);
        await db.SaveChangesAsync();
        return Results.Ok(new { orden = OrdenDto(orden), resultado.ProductosActualizados, resultado.LineasSinProducto, resultado.LineasIndumentaria });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    catch (DbUpdateConcurrencyException)
    {
        return Results.Conflict("La orden ya fue recibida.");
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/ventas", async (VentaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    if (pedido.IdVentaCliente == null && !await db.AperturasCaja.AnyAsync(a => a.NroCaja == sesion.NroCaja && a.IdCierre == null))
        return Results.BadRequest("Registrá la apertura de caja con el monto inicial antes de cobrar.");
    var yaRecibida = await VentaYaRecibida(db, sesion.IdLocal.Value, pedido.IdVentaCliente);
    if (yaRecibida != null)
        return Results.Ok(new { yaRecibida.IdInformeVenta, yaRecibida.Total, yaRecibida = true });
    var localVenta = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    if (!ServicioAbono.Estado(localVenta, DateTimeOffset.UtcNow).PuedeOperarCaja)
        return Results.Json("El local está vencido. Pagá el abono para seguir cobrando.", statusCode: StatusCodes.Status402PaymentRequired);
    if (pedido.CobrarAlCosto && !Permisos.PuedeCobrarAlCosto(sesion.Rol ?? ""))
        return Results.Forbid();
    if (await EsperaMercadoPago(db, pedido))
        return Results.BadRequest("Ese medio espera el pago de Mercado Pago.");
    var productos = await db.Productos.Include(p => p.Talles).ToListAsync();
    var rigido = (await db.Configuracion.FirstOrDefaultAsync(c => c.Clave == "StockRigido"))?.Valor == "1";
    var permitirNegativas = (await db.Configuracion.FirstOrDefaultAsync(c => c.Clave == "PermitirCantidadesNegativas"))?.Valor == "1";
    var hoy = DiaArgentina.Hoy();
    var ofertas = await OfertasVigentes.DelDia(db, sesion.IdLocal.Value, hoy);
    try
    {
        var resultado = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = productos,
            Items = pedido.Items.Select(i => new ItemCarrito
            {
                IdProducto = i.IdProducto,
                Codigo = i.Codigo,
                Nombre = i.Nombre,
                Cantidad = i.Cantidad,
                PrecioUnitario = i.PrecioUnitario,
                PorKilo = i.PorKilo,
                IdTalleProducto = i.IdTalleProducto,
                Talle = i.Talle
            }).ToList(),
            DescuentoPorcentaje = pedido.DescuentoPorcentaje,
            CobrarAlCosto = pedido.CobrarAlCosto,
            StockRigido = rigido,
            PermitirCantidadesNegativas = permitirNegativas,
            DesdeSinConexion = pedido.DesdeSinConexion,
            Reservado = await ReservasTienda.DelLocal(db, sesion.IdLocal.Value),
            ReservadoPorTalle = await ReservasTienda.PorTalle(db, sesion.IdLocal.Value),
            MetodoPago = pedido.MetodoPago,
            Ofertas = ofertas,
            Combos = await OfertasVigentes.CombosDelDia(db, sesion.IdLocal.Value, hoy),
            Hoy = hoy,
            SinOfertas = pedido.SinOfertas
        });

        var (pagosSolicitados, medios) = await CerrarTotal(db, resultado, pedido.Pagos, pedido.MetodoPago);
        var ahora = DateTimeOffset.UtcNow;
        var venta = new InformeVenta
        {
            IdLocal = sesion.IdLocal.Value,
            IdUsuario = sesion.IdUsuario,
            IdVentaCliente = pedido.IdVentaCliente == Guid.Empty ? null : pedido.IdVentaCliente,
            Fecha = pedido.DesdeSinConexion ? ServicioVentaSinConexion.FechaVenta(pedido.FechaCobro, ahora) : ahora,
            StockEnConflicto = resultado.StockEnConflicto,
            NotaRevision = pedido.DesdeSinConexion
                ? ServicioVentaSinConexion.NotaRevision(resultado.StockEnConflicto, pedido.TotalVisto, resultado.Total)
                : null,
            Total = resultado.Total,
            Subtotal = resultado.Subtotal,
            MetodoPago = resultado.MetodoPago,
            Descuento = resultado.Descuento,
            DescuentoMedio = resultado.DescuentoMedio,
            DescuentoMedioPorcentaje = resultado.DescuentoMedioPorcentaje,
            RecargoMedioPorcentaje = resultado.RecargoMedioPorcentaje,
            PrecioCosto = resultado.PrecioCosto,
            DetalleAdjunto = true,
            NroCaja = sesion.NroCaja.Value
        };
        venta.MetodoPago = string.Join(", ", pagosSolicitados.Select(p => medios[p.IdMetodoPago].Descripcion).Distinct());
        venta.MultipleMetodoDePago = pagosSolicitados.Select(p => p.IdMetodoPago).Distinct().Count() > 1;
        venta.Detalles.AddRange(resultado.Lineas.Select(l => InformeVentaDetalle.Desde(l, sesion.IdLocal.Value)));
        venta.Pagos.AddRange(pagosSolicitados.Select(p => new PagoVenta
        {
            IdLocal = sesion.IdLocal.Value,
            IdInformeVenta = venta.IdInformeVenta,
            IdMetodoPago = p.IdMetodoPago,
            DescripcionMetodoPago = medios[p.IdMetodoPago].Descripcion,
            Importe = p.Importe
        }));
        await using var tx = await db.Database.BeginTransactionAsync();
        var restas = StockEnBase.Tomar(db.ChangeTracker.Entries<Producto>());
        await StockEnBase.Restar(db, sesion.IdLocal.Value, restas);
        var restasTalles = StockEnBase.TomarTalles(db.ChangeTracker.Entries<TalleProducto>());
        await StockEnBase.RestarTalles(db, sesion.IdLocal.Value, restasTalles);
        if (pedido.IdPedidoEspera is int idEspera)
            ServicioPedidosEspera.ExigirBorrado(await db.PedidosEspera.DelPuesto(sesion.NroCaja.Value)
                .Where(p => p.Id == idEspera).ExecuteDeleteAsync());
        db.InformeVenta.Add(venta);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Created($"/ventas/{venta.IdInformeVenta}", new { venta.IdInformeVenta, venta.Total, venta.StockEnConflicto });
    }
    catch (DbUpdateException) when (pedido.IdVentaCliente != null)
    {
        db.ChangeTracker.Clear();
        var carrera = await VentaYaRecibida(db, sesion.IdLocal.Value, pedido.IdVentaCliente);
        if (carrera == null) throw;
        return Results.Ok(new { carrera.IdInformeVenta, carrera.Total, yaRecibida = true });
    }
    catch (PedidoYaCobrado ex)
    {
        return Results.Conflict(ex.Message);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/pedidos-espera", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    var lista = await db.PedidosEspera.DelPuesto(sesion.NroCaja.Value)
        .OrderByDescending(p => p.Fecha)
        .Take(ServicioPedidosEspera.MaximoPorPuesto)
        .Select(p => new { p.Id, p.Nota, p.Fecha, productos = p.Lineas.Count })
        .ToListAsync();
    return Results.Ok(lista);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/pedidos-espera", async (PedidoEsperaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    if (pedido.AlCosto && !Permisos.PuedeCobrarAlCosto(sesion.Rol ?? ""))
        return Results.Forbid();
    try
    {
        ServicioPedidosEspera.ExigirLugar(await db.PedidosEspera.DelPuesto(sesion.NroCaja.Value).CountAsync());
        var guardado = ServicioPedidosEspera.Guardar(
            sesion.IdLocal.Value,
            sesion.NroCaja.Value,
            sesion.IdUsuario,
            pedido.Nota ?? "",
            pedido.Items.Select(i => new ItemCarrito
            {
                IdProducto = i.IdProducto,
                Codigo = i.Codigo,
                Nombre = i.Nombre,
                Cantidad = i.Cantidad,
                PrecioUnitario = i.PrecioUnitario,
                PorKilo = i.PorKilo,
                IdTalleProducto = i.IdTalleProducto,
                Talle = i.Talle
            }).ToList(),
            Math.Clamp(pedido.DescuentoPorcentaje, 0, 100),
            pedido.AlCosto);
        db.PedidosEspera.Add(guardado);
        await db.SaveChangesAsync();
        return Results.Created($"/pedidos-espera/{guardado.Id}", new { guardado.Id });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/pedidos-espera/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    var guardado = await db.PedidosEspera.DelPuesto(sesion.NroCaja.Value)
        .Include(p => p.Lineas)
        .AsNoTracking()
        .FirstOrDefaultAsync(p => p.Id == id);
    if (guardado == null) return Results.NotFound("Ese pedido ya no está en espera.");
    var ids = guardado.Lineas.Select(l => l.IdProducto).Distinct().ToList();
    var productos = await db.Productos.AsNoTracking().Include(p => p.Talles).Where(p => ids.Contains(p.Id)).ToListAsync();
    return Results.Ok(ServicioPedidosEspera.Cargar(guardado, productos));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/pedidos-espera/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    var borrados = await db.PedidosEspera.DelPuesto(sesion.NroCaja.Value).Where(p => p.Id == id).ExecuteDeleteAsync();
    return borrados == 0 ? Results.NotFound("Ese pedido ya no está en espera.") : Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/ofertas", async (AppDbContext db, SesionActual sesion, int pagina = 1, int tamano = 50) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarOfertas(sesion.Rol ?? "")) return Results.Forbid();
    pagina = Math.Max(1, pagina);
    tamano = Math.Clamp(tamano, 1, 100);
    var hoy = DiaArgentina.Hoy();
    var consulta = db.Ofertas.Join(db.Productos, o => o.IdProducto, p => p.Id, (o, p) => new { o, p.Codigo, p.Nombre });
    var total = await consulta.CountAsync();
    var filas = await consulta
        .OrderByDescending(x => x.o.FechaHasta).ThenBy(x => x.Nombre)
        .Skip((pagina - 1) * tamano).Take(tamano)
        .ToListAsync();
    var items = filas.Select(x => new
    {
        x.o.Id,
        x.o.IdProducto,
        x.Codigo,
        x.Nombre,
        x.o.Tipo,
        x.o.Porcentaje,
        x.o.Lleva,
        x.o.Paga,
        x.o.PrecioUnidad,
        x.o.FechaDesde,
        x.o.FechaHasta,
        sinFin = x.o.SinFin,
        x.o.AnulaConDescuentoCaja,
        x.o.AnulaConAlCosto,
        x.o.PermiteNoAplicarEnCaja,
        x.o.EnTienda,
        descripcion = ServicioOfertas.Descripcion(x.o),
        vigente = x.o.FechaDesde <= hoy && hoy <= x.o.FechaHasta
    });
    return Results.Ok(new { total, pagina, tamano, items });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/ofertas/vigentes", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var ofertas = await OfertasVigentes.DelDia(db, sesion.IdLocal.Value, DiaArgentina.Hoy());
    return Results.Ok(ofertas.Take(maxPagina).Select(o => new
    {
        o.IdProducto,
        o.Tipo,
        o.Porcentaje,
        o.Lleva,
        o.Paga,
        o.PrecioUnidad,
        o.AnulaConDescuentoCaja,
        o.AnulaConAlCosto,
        o.PermiteNoAplicarEnCaja,
        descripcion = ServicioOfertas.Descripcion(o)
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/ofertas", async (OfertaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarOfertas(sesion.Rol ?? "")) return Results.Forbid();
    var oferta = new Oferta { IdLocal = sesion.IdLocal.Value };
    var (error, faltaConfirmar) = await GuardarOferta(db, oferta, pedido);
    if (faltaConfirmar) return Results.Conflict(error);
    if (error != null) return Results.BadRequest(error);
    db.Ofertas.Add(oferta);
    await db.SaveChangesAsync();
    return Results.Created($"/ofertas/{oferta.Id}", new { oferta.Id });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/ofertas/{id:int}", async (int id, OfertaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarOfertas(sesion.Rol ?? "")) return Results.Forbid();
    var oferta = await db.Ofertas.FirstOrDefaultAsync(o => o.Id == id);
    if (oferta == null) return Results.NotFound();
    var (error, faltaConfirmar) = await GuardarOferta(db, oferta, pedido);
    if (faltaConfirmar) return Results.Conflict(error);
    if (error != null) return Results.BadRequest(error);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/ofertas/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarOfertas(sesion.Rol ?? "")) return Results.Forbid();
    var borradas = await db.Ofertas.Where(o => o.Id == id).ExecuteDeleteAsync();
    return borradas == 0 ? Results.NotFound() : Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/combos", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarOfertas(sesion.Rol ?? "")) return Results.Forbid();
    var hoy = DiaArgentina.Hoy();
    var combos = await db.OfertasCombo.AsNoTracking().Include(c => c.Lineas)
        .OrderByDescending(c => c.FechaHasta).ThenBy(c => c.Nombre).Take(100).ToListAsync();
    var ids = combos.SelectMany(c => c.Lineas).Select(l => l.IdProducto).Distinct().ToList();
    var nombres = await db.Productos.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Nombre);
    return Results.Ok(combos.Select(c => new
    {
        c.Id,
        c.Nombre,
        c.PrecioTotal,
        c.FechaDesde,
        c.FechaHasta,
        sinFin = c.SinFin,
        vigente = ServicioCombos.Vigente(c, hoy),
        lineas = c.Lineas.Select(l => new { l.IdProducto, nombre = nombres.GetValueOrDefault(l.IdProducto, ""), l.Cantidad })
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/combos/vigentes", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var combos = await OfertasVigentes.CombosDelDia(db, sesion.IdLocal.Value, DiaArgentina.Hoy());
    return Results.Ok(combos.Take(maxPagina).Select(c => new
    {
        c.Id,
        c.Nombre,
        c.PrecioTotal,
        lineas = c.Lineas.Select(l => new { l.IdProducto, l.Cantidad })
    }));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/combos", async (ComboPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarOfertas(sesion.Rol ?? "")) return Results.Forbid();
    var combo = new OfertaCombo { IdLocal = sesion.IdLocal.Value };
    var error = await GuardarCombo(db, combo, pedido);
    if (error != null) return Results.BadRequest(error);
    db.OfertasCombo.Add(combo);
    await db.SaveChangesAsync();
    return Results.Created($"/combos/{combo.Id}", new { combo.Id });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/combos/{id:int}", async (int id, ComboPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarOfertas(sesion.Rol ?? "")) return Results.Forbid();
    var combo = await db.OfertasCombo.Include(c => c.Lineas).FirstOrDefaultAsync(c => c.Id == id);
    if (combo == null) return Results.NotFound();
    var error = await GuardarCombo(db, combo, pedido);
    if (error != null) return Results.BadRequest(error);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/combos/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAdministrarOfertas(sesion.Rol ?? "")) return Results.Forbid();
    var borrados = await db.OfertasCombo.Where(c => c.Id == id).ExecuteDeleteAsync();
    return borrados == 0 ? Results.NotFound() : Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/cuentas/permisos", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    return Results.Ok(new
    {
        puedeFiar = await PuedeFiar(db, sesion),
        puedeAnular = Permisos.PuedeAnularCuenta(sesion.Rol ?? "")
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/clientes", async (AppDbContext db, SesionActual sesion, string? q) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!await PuedeFiar(db, sesion)) return Results.Forbid();
    var consulta = db.Clientes.AsNoTracking();
    var patron = Busqueda.Patron(q);
    if (patron != null)
        consulta = consulta.Where(c => EF.Functions.ILike(c.Nombre, patron));
    var lista = await consulta.OrderBy(c => c.Nombre).Take(20)
        .Select(c => new { c.Id, c.Nombre, c.Telefono })
        .ToListAsync();
    return Results.Ok(lista);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/clientes", async (ClientePedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!await PuedeFiar(db, sesion)) return Results.Forbid();
    try
    {
        var cliente = ServicioCuentas.NuevoCliente(sesion.IdLocal.Value, pedido.Nombre, pedido.Telefono);
        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();
        return Results.Created($"/clientes/{cliente.Id}", new { cliente.Id, cliente.Nombre, cliente.Telefono });
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/cuentas", async (CuentaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    if (!ServicioAbono.Estado(local, DateTimeOffset.UtcNow).PuedeOperarCaja)
        return Results.Json("El local está vencido. Pagá el abono para seguir fiando.", statusCode: StatusCodes.Status402PaymentRequired);
    if (!await PuedeFiar(db, sesion)) return Results.Forbid();
    if (pedido.CobrarAlCosto && !Permisos.PuedeCobrarAlCosto(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var cliente = await ClienteDeLaCuenta(db, sesion.IdLocal.Value, pedido);
        var productos = await db.Productos.Include(p => p.Talles).ToListAsync();
        var configs = await db.Configuracion.ToListAsync();
        var hoy = DiaArgentina.Hoy();
        var resultado = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = productos,
            Items = pedido.Items.Select(i => new ItemCarrito
            {
                IdProducto = i.IdProducto,
                Codigo = i.Codigo,
                Nombre = i.Nombre,
                Cantidad = i.Cantidad,
                PrecioUnitario = i.PrecioUnitario,
                PorKilo = i.PorKilo,
                IdTalleProducto = i.IdTalleProducto,
                Talle = i.Talle
            }).ToList(),
            DescuentoPorcentaje = pedido.DescuentoPorcentaje,
            CobrarAlCosto = pedido.CobrarAlCosto,
            StockRigido = configs.Any(c => c.Clave == "StockRigido" && c.Valor == "1"),
            Reservado = await ReservasTienda.DelLocal(db, sesion.IdLocal.Value),
            ReservadoPorTalle = await ReservasTienda.PorTalle(db, sesion.IdLocal.Value),
            MetodoPago = "A cuenta",
            Ofertas = await OfertasVigentes.DelDia(db, sesion.IdLocal.Value, hoy),
            Combos = await OfertasVigentes.CombosDelDia(db, sesion.IdLocal.Value, hoy),
            Hoy = hoy,
            SinOfertas = pedido.SinOfertas
        });
        var factores = new FactoresGananciaLibre(
            FactorLibre(configs, sesion.IdLocal.Value, "FactorGananciaSector"),
            FactorLibre(configs, sesion.IdLocal.Value, "FactorGananciaGenerico"),
            FactorLibre(configs, sesion.IdLocal.Value, "FactorGanancia"));
        var cuenta = ServicioCuentas.Fiar(
            sesion.IdLocal.Value,
            cliente.Id,
            resultado,
            sesion.NroCaja.Value,
            sesion.IdUsuario,
            sesion.NombreUsuario ?? "",
            ServicioCuentas.GananciaEstimada(resultado.Lineas, productos, factores));
        db.CuentasPendientes.Add(cuenta);
        var restasCuenta = StockEnBase.Tomar(db.ChangeTracker.Entries<Producto>());
        await StockEnBase.Restar(db, sesion.IdLocal.Value, restasCuenta);
        var restasTallesCuenta = StockEnBase.TomarTalles(db.ChangeTracker.Entries<TalleProducto>());
        await StockEnBase.RestarTalles(db, sesion.IdLocal.Value, restasTallesCuenta);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Created($"/cuentas/{cuenta.Id}", VistaCuenta(cuenta, cliente));
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/cuentas", async (AppDbContext db, SesionActual sesion, string? cliente, string? estado, int? idCliente, int pagina = 1, int tamano = 50) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!await PuedeFiar(db, sesion)) return Results.Forbid();
    pagina = Math.Max(1, pagina);
    tamano = Math.Clamp(tamano, 1, 50);
    var filtroEstado = string.IsNullOrWhiteSpace(estado) ? EstadoCuenta.Abierta : estado.Trim();
    var consulta = db.CuentasPendientes.AsNoTracking()
        .Join(db.Clientes, c => c.IdCliente, cl => cl.Id, (c, cl) => new { c, cl.Nombre, cl.Telefono });
    if (filtroEstado != "todas")
        consulta = consulta.Where(x => x.c.Estado == filtroEstado);
    var patron = Busqueda.Patron(cliente);
    if (patron != null)
        consulta = consulta.Where(x => EF.Functions.ILike(x.Nombre, patron));
    if (idCliente is > 0)
        consulta = consulta.Where(x => x.c.IdCliente == idCliente);
    var total = await consulta.CountAsync();
    var saldo = await consulta.SumAsync(x => (decimal?)x.c.Saldo) ?? 0;
    var items = await consulta
        .OrderByDescending(x => x.c.Fecha)
        .Skip((pagina - 1) * tamano).Take(tamano)
        .Select(x => new
        {
            x.c.Id,
            x.c.IdCliente,
            cliente = x.Nombre,
            x.Telefono,
            x.c.Fecha,
            x.c.Importe,
            x.c.Saldo,
            x.c.Estado,
            x.c.NombreUsuario
        })
        .ToListAsync();
    return Results.Ok(new { total, saldo, pagina, tamano, items });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/cuentas/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!await PuedeFiar(db, sesion)) return Results.Forbid();
    var cuenta = await db.CuentasPendientes.AsNoTracking()
        .Include(c => c.Lineas).Include(c => c.Pagos)
        .FirstOrDefaultAsync(c => c.Id == id);
    if (cuenta == null) return Results.NotFound();
    var cliente = await db.Clientes.AsNoTracking().FirstAsync(c => c.Id == cuenta.IdCliente);
    return Results.Ok(VistaCuenta(cuenta, cliente));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/cuentas/{id:int}/pagos", async (int id, PagoCuentaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    if (!ServicioAbono.Estado(local, DateTimeOffset.UtcNow).PuedeOperarCaja)
        return Results.Json("El local está vencido. Pagá el abono para seguir cobrando.", statusCode: StatusCodes.Status402PaymentRequired);
    if (!await PuedeFiar(db, sesion)) return Results.Forbid();
    var medio = await db.MetodosPago.AsNoTracking().FirstOrDefaultAsync(m => m.Id == pedido.IdMetodoPago && m.Activo);
    if (medio == null) return Results.BadRequest("El medio de pago no existe o está inactivo.");
    if (IntegracionPago.EsMercadoPago(medio.Integracion))
        return Results.BadRequest("Una cuenta se cobra con un medio que no espera a Mercado Pago.");
    var cuenta = await db.CuentasPendientes.FirstOrDefaultAsync(c => c.Id == id);
    if (cuenta == null) return Results.NotFound();
    var cliente = await db.Clientes.AsNoTracking().FirstAsync(c => c.Id == cuenta.IdCliente);
    try
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var (pago, linea) = ServicioCuentas.Pagar(cuenta, cliente.Nombre, pedido.Importe, sesion.IdUsuario);
        var resultado = new ResultadoCobro { Subtotal = linea.SubTotal, Total = linea.SubTotal, MetodoPago = medio.Descripcion };
        resultado.Lineas.Add(linea);
        var venta = await RegistrarVenta.Guardar(db, sesion.IdLocal.Value, sesion.IdUsuario, sesion.NroCaja.Value, resultado,
            [new PagoSolicitado(medio.Id, linea.SubTotal)]);
        await db.SaveChangesAsync();
        pago.IdInformeVenta = venta.IdInformeVenta;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(new { venta.IdInformeVenta, cuenta.Saldo, cuenta.Estado });
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict("La cuenta cambió mientras cobrabas. Volvé a abrirla."); }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/cuentas/{id:int}/incobrable", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAnularCuenta(sesion.Rol ?? "")) return Results.Forbid();
    var cuenta = await db.CuentasPendientes.FirstOrDefaultAsync(c => c.Id == id);
    if (cuenta == null) return Results.NotFound();
    try
    {
        ServicioCuentas.Incobrable(cuenta, sesion.NombreUsuario ?? "", DateTimeOffset.UtcNow);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict("La cuenta cambió. Volvé a abrirla."); }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/mercadopago/cuenta", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var apps = await db.CuentasMercadoPago.Where(c => c.IdLocal == sesion.IdLocal).Select(c => c.App).ToListAsync();
    var vinculada = apps.Contains(AppMercadoPago.Mostrador);
    var vinculadaPoint = apps.Contains(AppMercadoPago.Point);
    var puestos = await db.PuestosMercadoPago.OrderBy(p => p.NroCaja)
        .Select(p => new { p.NroCaja, listo = p.IdExterno != "", p.UrlQr, p.IdLector })
        .ToListAsync();
    return Results.Ok(new { vinculada, vinculadaPoint, puestos });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/mercadopago/lectores", async (AppDbContext db, SesionActual sesion, ClienteMercadoPagoLocal mp, IDataProtectionProvider proteccion, IConfiguration config, ILoggerFactory logs) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    try
    {
        var lectores = await CobrosMercadoPagoApp.ListarLectores(db, mp, proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito), config, sesion.IdLocal.Value);
        return Results.Ok(lectores.Select(l => new
        {
            id = l.Id,
            serial = ServicioCobroMercadoPago.SerialLector(l.Id),
            modelo = ServicioCobroMercadoPago.ModeloLector(l.Id),
            modo = l.Modo
        }));
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    catch (Exception ex)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudieron listar los lectores del local {IdLocal}", sesion.IdLocal.Value);
        return Results.Json("Mercado Pago no pudo listar los lectores.", statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/mercadopago/conectar", async (string? app, HttpContext http, SesionActual sesion, AppDbContext db, IDataProtectionProvider proteccion, IConfiguration config, IWebHostEnvironment env) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.IdUsuario is not int idUsuario) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    var appMp = string.IsNullOrWhiteSpace(app) ? AppMercadoPago.Mostrador : app;
    if (!AppMercadoPago.Valida(appMp)) return Results.BadRequest("App de Mercado Pago desconocida.");
    try
    {
        var clientId = CobrosMercadoPagoApp.Exigir(config, CobrosMercadoPagoApp.ClaveConfig(appMp, "ClientId"));
        var redirect = RedirectMercadoPago(config);
        var ahora = DateTimeOffset.UtcNow;
        var uso = UsoConexionMercadoPago.Nuevo(sesion.IdLocal.Value, idUsuario, ahora);
        db.UsosConexionMercadoPago.Add(uso);
        await db.SaveChangesAsync();
        http.Response.Cookies.Append(UsoConexionMercadoPago.Cookie, uso.Id.ToString(), new CookieOptions
        {
            HttpOnly = true,
            Secure = !env.IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromMinutes(UsoConexionMercadoPago.Minutos),
            Path = "/",
            IsEssential = true
        });
        var state = proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito).Protect($"{appMp}:{uso.Id}");
        return Results.Ok(new { url = ClienteMercadoPagoLocal.UrlAutorizacion(clientId, redirect, state) });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/mercadopago/vuelta", async (HttpContext http, string? code, string? state, AppDbContext db, AlcanceDatos alcance, SesionActual sesion, ClienteMercadoPagoLocal mp, IDataProtectionProvider proteccion, IConfiguration config, ILoggerFactory logs) =>
{
    var web = string.IsNullOrWhiteSpace(config["App:UrlWeb"]) ? "http://localhost:4200" : config["App:UrlWeb"]!.TrimEnd('/');
    var error = Results.Redirect($"{web}/configuracion?mp=error");
    if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state)) return error;
    try
    {
        var texto = proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito).Unprotect(state);
        var partes = texto.Split(':', 2);
        var appMp = partes.Length == 2 ? partes[0] : AppMercadoPago.Mostrador;
        if (!AppMercadoPago.Valida(appMp) || !Guid.TryParse(partes[^1], out var idUso)) return error;
        Guid? idCookie = http.Request.Cookies.TryGetValue(UsoConexionMercadoPago.Cookie, out var cruda) && Guid.TryParse(cruda, out var cookie)
            ? cookie
            : null;
        alcance.AbrirTodo();
        await alcance.Aplicar(db.Database.GetDbConnection(), sesion);
        var ahora = DateTimeOffset.UtcNow;
        var uso = await db.UsosConexionMercadoPago.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(u => u.Id == idUso);
        if (uso == null || !uso.PuedeCanjear(idCookie, ahora)) return error;
        var marcados = await db.UsosConexionMercadoPago.IgnoreQueryFilters()
            .Where(u => u.Id == idUso && u.UsadoEn == null && u.Vence >= ahora)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.UsadoEn, ahora));
        if (marcados != 1) return error;
        var token = await mp.CanjearCodigo(
            CobrosMercadoPagoApp.Exigir(config, CobrosMercadoPagoApp.ClaveConfig(appMp, "ClientId")),
            CobrosMercadoPagoApp.Exigir(config, CobrosMercadoPagoApp.ClaveConfig(appMp, "ClientSecret")),
            code,
            RedirectMercadoPago(config));
        var protector = proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito);
        var cuenta = await db.CuentasMercadoPago.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.IdLocal == uso.IdLocal && c.App == appMp);
        if (cuenta == null)
        {
            cuenta = new CuentaMercadoPago { IdLocal = uso.IdLocal, App = appMp };
            db.CuentasMercadoPago.Add(cuenta);
        }
        CobrosMercadoPagoApp.GuardarToken(protector, cuenta, token);
        await db.SaveChangesAsync();
        return Results.Redirect($"{web}/configuracion?mp=ok");
    }
    catch (Exception ex)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo vincular la cuenta del local");
        return error;
    }
}).RequireRateLimiting("api");

app.MapPost("/mercadopago/puestos/{nro:int}", async (int nro, AppDbContext db, SesionActual sesion, ClienteMercadoPagoLocal mp, IDataProtectionProvider proteccion, IConfiguration config, ILoggerFactory logs) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    if (nro < 1 || nro > await CantidadCajasLocal(db)) return Results.BadRequest("Ese puesto no existe.");
    try
    {
        var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
        await CobrosMercadoPagoApp.PrepararPuesto(db, mp, proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito), config, sesion.IdLocal.Value, nro, local.Nombre);
        var puesto = await db.PuestosMercadoPago.FirstAsync(p => p.NroCaja == nro);
        return Results.Ok(new { puesto.NroCaja, listo = true, puesto.UrlQr, puesto.IdLector });
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    catch (Exception ex)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo preparar el puesto {Nro}", nro);
        return Results.Json("Mercado Pago no pudo preparar el puesto.", statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/mercadopago/puestos/{nro:int}", async (int nro, LectorMercadoPagoPedido pedido, AppDbContext db, SesionActual sesion, ClienteMercadoPagoLocal mp, IDataProtectionProvider proteccion, IConfiguration config, ILoggerFactory logs) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarLocal(sesion.Rol ?? "")) return Results.Forbid();
    if (nro < 1 || nro > await CantidadCajasLocal(db)) return Results.BadRequest("Ese puesto no existe.");
    try
    {
        var activado = await CobrosMercadoPagoApp.GuardarLector(db, mp, proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito), config, sesion.IdLocal.Value, nro, pedido.IdLector ?? "");
        return Results.Ok(new { activado });
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    catch (Exception ex)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo guardar el lector del puesto {Nro}", nro);
        return Results.Json("Mercado Pago no pudo guardar el lector.", statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/ventas/mercadopago", async (VentaPedido pedido, AppDbContext db, SesionActual sesion, ClienteMercadoPagoLocal mp, IDataProtectionProvider proteccion, IConfiguration config, ILoggerFactory logs) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    var localVenta = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    if (!ServicioAbono.Estado(localVenta, DateTimeOffset.UtcNow).PuedeOperarCaja)
        return Results.Json("El local está vencido. Pagá el abono para seguir cobrando.", statusCode: StatusCodes.Status402PaymentRequired);
    if (pedido.CobrarAlCosto && !Permisos.PuedeCobrarAlCosto(sesion.Rol ?? ""))
        return Results.Forbid();
    try
    {
        var productos = await db.Productos.AsNoTracking().Include(p => p.Talles).ToListAsync();
        var rigido = (await db.Configuracion.FirstOrDefaultAsync(c => c.Clave == "StockRigido"))?.Valor == "1";
        var hoy = DiaArgentina.Hoy();
        var resultado = ServicioCobro.Cobrar(new PedidoCobro
        {
            Ofertas = await OfertasVigentes.DelDia(db, sesion.IdLocal.Value, hoy),
            Combos = await OfertasVigentes.CombosDelDia(db, sesion.IdLocal.Value, hoy),
            Hoy = hoy,
            SinOfertas = pedido.SinOfertas,
            ProductosDelLocal = productos,
            Items = pedido.Items.Select(i => new ItemCarrito
            {
                IdProducto = i.IdProducto,
                Codigo = i.Codigo,
                Nombre = i.Nombre,
                Cantidad = i.Cantidad,
                PrecioUnitario = i.PrecioUnitario,
                PorKilo = i.PorKilo,
                IdTalleProducto = i.IdTalleProducto,
                Talle = i.Talle
            }).ToList(),
            DescuentoPorcentaje = pedido.DescuentoPorcentaje,
            CobrarAlCosto = pedido.CobrarAlCosto,
            StockRigido = rigido,
            Reservado = await ReservasTienda.DelLocal(db, sesion.IdLocal.Value),
            ReservadoPorTalle = await ReservasTienda.PorTalle(db, sesion.IdLocal.Value)
        });
        var (pagos, _) = await CerrarTotal(db, resultado, pedido.Pagos, pedido.MetodoPago);
        if (pedido.IdPedidoEspera is int idEspera)
            ServicioPedidosEspera.ExigirBorrado(await db.PedidosEspera.DelPuesto(sesion.NroCaja.Value)
                .CountAsync(p => p.Id == idEspera));
        var cobro = await CobrosMercadoPagoApp.Iniciar(
            db, mp, proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito), config,
            sesion.IdLocal.Value, sesion.NroCaja.Value, sesion.IdUsuario,
            new PedidoGuardado
            {
                Items = pedido.Items.Select(i => new ItemCarrito
                {
                    IdProducto = i.IdProducto,
                    Codigo = i.Codigo,
                    Nombre = i.Nombre,
                    Cantidad = i.Cantidad,
                    PrecioUnitario = i.PrecioUnitario,
                    PorKilo = i.PorKilo,
                    IdTalleProducto = i.IdTalleProducto,
                    Talle = i.Talle
                }).ToList(),
                Pagos = pagos,
                DescuentoPorcentaje = pedido.DescuentoPorcentaje,
                DescuentoMedioPorcentaje = resultado.DescuentoMedioPorcentaje,
                RecargoMedioPorcentaje = resultado.RecargoMedioPorcentaje,
                CobrarAlCosto = pedido.CobrarAlCosto,
                IdPedidoEspera = pedido.IdPedidoEspera,
                SinOfertas = pedido.SinOfertas
            },
            resultado.Total);
        return Results.Ok(VistaCobro(cobro));
    }
    catch (PedidoYaCobrado ex) { return Results.Conflict(ex.Message); }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    catch (Exception ex)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo crear la orden del local {IdLocal}", sesion.IdLocal);
        return Results.Json("Mercado Pago no pudo crear el cobro.", statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/ventas/mercadopago/abierto", async (AppDbContext db, SesionActual sesion, ClienteMercadoPagoLocal mp, IDataProtectionProvider proteccion, IConfiguration config) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    var cobro = await CobrosMercadoPagoApp.Abierto(
        db, mp, proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito), config,
        sesion.IdLocal.Value, sesion.NroCaja.Value);
    return cobro == null ? Results.NoContent() : Results.Ok(VistaCobro(cobro));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/ventas/mercadopago/{id:int}", async (int id, AppDbContext db, SesionActual sesion, ClienteMercadoPagoLocal mp, IDataProtectionProvider proteccion, IConfiguration config) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    try
    {
        var cobro = await CobrosMercadoPagoApp.Consultar(db, mp, proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito), config, id, sesion.IdLocal.Value);
        return cobro == null ? Results.NotFound() : Results.Ok(VistaCobro(cobro));
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    catch (Exception)
    {
        return Results.Json("No se pudo consultar el cobro.", statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/ventas/mercadopago/{id:int}/cancelar", async (int id, AppDbContext db, SesionActual sesion, ClienteMercadoPagoLocal mp, IDataProtectionProvider proteccion, IConfiguration config) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    try
    {
        var cobro = await CobrosMercadoPagoApp.Cancelar(db, mp, proteccion.CreateProtector(CobrosMercadoPagoApp.Proposito), config, id, sesion.IdLocal.Value);
        return cobro == null ? Results.NotFound() : Results.Ok(VistaCobro(cobro));
    }
    catch (ErrorNegocio ex) { return Results.BadRequest(ex.Message); }
    catch (Exception)
    {
        return Results.Json("No se pudo cancelar el cobro.", statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/ventas", async (AppDbContext db, SesionActual sesion, DateOnly? desde, DateOnly? hasta, string? medio, int? nroCaja, int? idCierre, bool? soloRevisar, bool? incluirAnuladas, int pagina = 1, int tamano = 50) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    tamano = Math.Clamp(tamano, 1, maxPagina);
    pagina = Math.Max(1, pagina);
    IQueryable<InformeVenta> q = db.InformeVenta;
    if (incluirAnuladas != true)
        q = q.Where(v => !v.Anulada);
    if (idCierre is > 0)
        q = q.Where(v => v.IdCierre == idCierre);
    else if (soloRevisar != true) // revisar abarca todos los días
    {
        var diaDesde = desde ?? DiaArgentina.Hoy();
        var diaHasta = hasta ?? diaDesde;
        var (ini, _) = DiaArgentina.Rango(diaDesde);
        var (_, fin) = DiaArgentina.Rango(diaHasta);
        q = q.Where(v => v.Fecha >= ini && v.Fecha < fin);
    }
    if (nroCaja is > 0)
        q = q.Where(v => v.NroCaja == nroCaja);
    if (sesion.Rol == Roles.Empleado)
    {
        if (await EmpleadoVeVentasCaja(db, sesion) && sesion.NroCaja != null)
            q = q.Where(v => v.NroCaja == sesion.NroCaja.Value);
        else
            q = q.Where(v => v.IdUsuario == sesion.IdUsuario);
    }
    if (!string.IsNullOrWhiteSpace(medio))
        q = q.Where(v => v.MetodoPago == medio || db.PagosVenta.Any(p => p.IdInformeVenta == v.IdInformeVenta && p.DescripcionMetodoPago == medio));
    if (soloRevisar == true)
        q = q.Where(v => v.StockEnConflicto || v.NotaRevision != null);
    q = q.OrderByDescending(v => v.Fecha);
    var total = await q.CountAsync();
    var suma = await q.Where(v => !v.Anulada).SumAsync(v => (decimal?)v.Total) ?? 0;
    var items = await q.Skip((pagina - 1) * tamano).Take(tamano)
        .Select(v => new { v.IdInformeVenta, v.Fecha, v.Total, v.MetodoPago, v.Descuento, v.PrecioCosto, v.NroCaja, v.EsTiendaOnline, v.IdCierre, v.StockEnConflicto, v.NotaRevision, v.Anulada, v.FechaAnulacion, v.UsuarioAnulacion })
        .ToListAsync();
    var verCostoListado = Permisos.PuedeVerCostoEnInforme(sesion.Rol ?? "");
    var visibles = items.Select(v => new
    {
        v.IdInformeVenta,
        v.Fecha,
        v.Total,
        v.MetodoPago,
        v.Descuento,
        PrecioCosto = verCostoListado ? v.PrecioCosto : null,
        v.NroCaja,
        v.EsTiendaOnline,
        v.IdCierre,
        v.StockEnConflicto,
        v.NotaRevision,
        v.Anulada,
        v.FechaAnulacion,
        v.UsuarioAnulacion
    });
    return Results.Ok(new { total, suma, pagina, tamano, items = visibles });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/ventas/{id:int}", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var venta = await db.InformeVenta.Include(v => v.Detalles).Include(v => v.Pagos).FirstOrDefaultAsync(v => v.IdInformeVenta == id);
    if (venta == null) return Results.NotFound();
    if (sesion.Rol == Roles.Empleado && venta.IdUsuario != sesion.IdUsuario
        && !(await EmpleadoVeVentasCaja(db, sesion) && sesion.NroCaja != null && venta.NroCaja == sesion.NroCaja.Value))
        return Results.NotFound();
    var verCosto = Permisos.PuedeVerCostoEnInforme(sesion.Rol ?? "");
    var facturaVenta = await OperacionesFiscales.FacturaDeVenta(db, id);
    var configFiscal = facturaVenta == null ? null : await db.ConfiguracionesFiscales.AsNoTracking().FirstOrDefaultAsync();
    return Results.Ok(new
    {
        venta.IdInformeVenta,
        factura = facturaVenta is var (f, _) ? new
        {
            f.Tipo, f.Estado, f.PuntoVenta, f.Numero, f.Cae, f.VencimientoCae,
            qr = configFiscal == null ? null : QrArca.Url(configFiscal, f)
        } : null,
        venta.Fecha,
        venta.Total,
        venta.Subtotal,
        venta.MetodoPago,
        venta.Descuento,
        PrecioCosto = verCosto ? venta.PrecioCosto : null,
        venta.NroCaja,
        venta.EsTiendaOnline,
        venta.IdCierre,
        venta.StockEnConflicto,
        venta.NotaRevision,
        venta.Anulada,
        venta.FechaAnulacion,
        venta.UsuarioAnulacion,
        pagos = venta.Pagos.Select(p => new { p.IdMetodoPago, p.DescripcionMetodoPago, p.Importe }),
        items = venta.Detalles.Select(d => new
        {
            d.IdInformeVentaDetalle,
            d.IdProducto,
            d.Codigo,
            d.Nombre,
            d.Cantidad,
            d.Precio,
            costo = verCosto ? d.Costo : null,
            d.SubTotal,
            d.DescripcionOferta,
            d.IdTalleProducto,
            d.Talle
        }),
        ticket = venta.Detalles.Count > 0 ? ServicioTicket.DeVenta(venta) : null
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/ventas/{id:int}/revisada", async (int id, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeRevisarVentas(sesion.Rol ?? "")) return Results.Forbid();
    var venta = await db.InformeVenta.FirstOrDefaultAsync(v => v.IdInformeVenta == id);
    if (venta == null) return Results.NotFound();
    venta.MarcarRevisada();
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapDelete("/ventas/{id:int}", async (int id, AppDbContext db, SesionActual sesion, IClienteArca arca, CancellationToken ct) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeAnularVenta(sesion.Rol ?? "")) return Results.Forbid();
    var venta = await db.InformeVenta.Include(v => v.Detalles).FirstOrDefaultAsync(v => v.IdInformeVenta == id);
    if (venta == null) return Results.NotFound();
    var productos = await db.Productos.Include(p => p.Talles).ToListAsync();
    try
    {
        var facturada = await OperacionesFiscales.FacturaDeVenta(db, id, ct);
        ServicioAnularVenta.Anular(venta, productos, sesion.NombreUsuario ?? "sistema", facturada != null, sesion.Rol ?? "");
        if (facturada is var (factura, fila))
            await OperacionesFiscales.EmitirNotaCredito(db, arca, factura, fila, ct);
        var pagoCuenta = await db.PagosCuenta.FirstOrDefaultAsync(p => p.IdInformeVenta == id);
        if (pagoCuenta != null)
        {
            var cuenta = await db.CuentasPendientes.Include(c => c.Pagos).FirstAsync(c => c.Id == pagoCuenta.IdCuentaPendiente);
            ServicioCuentas.DevolverPago(cuenta, cuenta.Pagos.First(p => p.Id == pagoCuenta.Id));
        }
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    catch (DbUpdateConcurrencyException)
    {
        return Results.Conflict("La cuenta de ese pago cambió. Volvé a intentar.");
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/estadisticas", async (
    AppDbContext db,
    AlcanceDatos alcance,
    SesionActual sesion,
    int? idLocal,
    bool? todos,
    DateOnly? desde,
    DateOnly? hasta,
    string? mes) =>
{
    if (!Permisos.PuedeVerEstadisticas(sesion.Rol ?? ""))
        return Results.Forbid();

    var accesibles = await LocalesAccesibles(db, sesion);
    if (accesibles.Count == 0)
        return Results.Ok(new { resumen = new ResumenEstadisticas(), periodo = new { }, locales = Array.Empty<object>() });

    List<int> localesObjetivo;
    if (todos == true)
    {
        localesObjetivo = accesibles;
    }
    else if (idLocal.HasValue)
    {
        if (!accesibles.Contains(idLocal.Value))
            return Results.Forbid();
        localesObjetivo = [idLocal.Value];
    }
    else if (sesion.IdLocal.HasValue && accesibles.Contains(sesion.IdLocal.Value))
    {
        localesObjetivo = [sesion.IdLocal.Value];
    }
    else
    {
        localesObjetivo = [accesibles[0]];
    }

    var hoy = DiaArgentina.Hoy();
    DateTimeOffset ini;
    DateTimeOffset fin;

    if (!string.IsNullOrWhiteSpace(mes) && DateTime.TryParseExact(mes, ["yyyy-MM", "yyyy-M"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var fechaMes))
    {
        var primerDiaMes = new DateOnly(fechaMes.Year, fechaMes.Month, 1);
        var ultimoDiaMes = primerDiaMes.AddMonths(1).AddDays(-1);
        (ini, _) = DiaArgentina.Rango(primerDiaMes);
        (_, fin) = DiaArgentina.Rango(ultimoDiaMes);
    }
    else if (desde.HasValue || hasta.HasValue)
    {
        var diaDesde = desde ?? hoy;
        var diaHasta = hasta ?? diaDesde;
        if (diaHasta < diaDesde) (diaDesde, diaHasta) = (diaHasta, diaDesde);
        (ini, _) = DiaArgentina.Rango(diaDesde);
        (_, fin) = DiaArgentina.Rango(diaHasta);
    }
    else
    {
        var primerDiaMes = new DateOnly(hoy.Year, hoy.Month, 1);
        (ini, _) = DiaArgentina.Rango(primerDiaMes);
        (_, fin) = DiaArgentina.Rango(hoy);
    }

    var (iniHoy, finHoy) = DiaArgentina.Rango(hoy);
    alcance.PermitirLectura(localesObjetivo);
    await alcance.Aplicar(db.Database.GetDbConnection(), sesion);

    var ventasPeriodo = await db.InformeVenta
        .IgnoreQueryFilters()
        .Where(v => !v.Anulada && localesObjetivo.Contains(v.IdLocal) && v.Fecha >= ini && v.Fecha < fin)
        .Include(v => v.Detalles)
        .Include(v => v.Pagos)
        .ToListAsync();

    List<InformeVenta> ventasHoy;
    if (ini == iniHoy && fin == finHoy)
    {
        ventasHoy = ventasPeriodo;
    }
    else
    {
        ventasHoy = await db.InformeVenta
            .IgnoreQueryFilters()
            .Where(v => !v.Anulada && localesObjetivo.Contains(v.IdLocal) && v.Fecha >= iniHoy && v.Fecha < finHoy)
            .Include(v => v.Detalles)
            .ToListAsync();
    }

    var productos = await db.Productos
        .IgnoreQueryFilters()
        .Where(p => localesObjetivo.Contains(p.IdLocal))
        .ToListAsync();

    var grupos = await db.GrupoProductos
        .IgnoreQueryFilters()
        .Where(g => localesObjetivo.Contains(g.IdLocal))
        .ToListAsync();

    var locales = await db.Locales
        .Where(l => accesibles.Contains(l.IdLocal))
        .ToListAsync();

    var configsUmbral = await db.Configuracion
        .IgnoreQueryFilters()
        .Where(c => localesObjetivo.Contains(c.IdLocal) && c.Clave == "UmbralStockBajo")
        .ToListAsync();

    var umbralesPorLocal = localesObjetivo.ToDictionary(
        id => id,
        id =>
        {
            var conf = configsUmbral.FirstOrDefault(c => c.IdLocal == id);
            return decimal.TryParse(conf?.Valor, out var u) && u >= 0 ? u : 5m;
        });

    var configsFactor = await db.Configuracion
        .IgnoreQueryFilters()
        .Where(c => localesObjetivo.Contains(c.IdLocal)
            && (c.Clave == "FactorGanancia" || c.Clave == "FactorGananciaSector" || c.Clave == "FactorGananciaGenerico"))
        .ToListAsync();
    var factoresPorLocal = localesObjetivo.ToDictionary(
        id => id,
        id => new FactoresGananciaLibre(
            FactorLibre(configsFactor, id, "FactorGananciaSector"),
            FactorLibre(configsFactor, id, "FactorGananciaGenerico"),
            FactorLibre(configsFactor, id, "FactorGanancia")));

    var cuentasFiadas = await db.CuentasPendientes
        .IgnoreQueryFilters()
        .AsNoTracking()
        .Where(c => localesObjetivo.Contains(c.IdLocal)
            && ((c.Fecha >= ini && c.Fecha < fin) || (c.Fecha >= iniHoy && c.Fecha < finHoy)))
        .Include(c => c.Lineas)
        .ToListAsync();
    var cuentasAbiertas = await db.CuentasPendientes
        .IgnoreQueryFilters()
        .AsNoTracking()
        .Where(c => localesObjetivo.Contains(c.IdLocal) && c.Estado == EstadoCuenta.Abierta)
        .ToListAsync();
    var idsClientes = cuentasAbiertas.Select(c => c.IdCliente).Distinct().ToList();
    var nombresClientes = await db.Clientes
        .IgnoreQueryFilters()
        .Where(c => idsClientes.Contains(c.Id))
        .ToDictionaryAsync(c => c.Id, c => c.Nombre);
    var deudaPorCliente = ServicioCuentas.DeudaPorCliente(cuentasAbiertas, nombresClientes);

    var resumen = ServicioEstadisticas.Calcular(
        ventasPeriodo,
        ventasHoy,
        productos,
        grupos,
        locales,
        umbralesPorLocal,
        factoresPorLocal: factoresPorLocal,
        fiadoPeriodo: ServicioCuentas.UnidadesFiadas(cuentasFiadas.Where(c => c.Fecha >= ini && c.Fecha < fin)),
        fiadoHoy: ServicioCuentas.UnidadesFiadas(cuentasFiadas.Where(c => c.Fecha >= iniHoy && c.Fecha < finHoy)));

    return Results.Ok(new
    {
        resumen,
        periodo = new
        {
            desde = ini,
            hasta = fin,
            hoy = iniHoy
        },
        locales = locales.Select(l => new { l.IdLocal, l.Nombre }),
        deuda = new { total = deudaPorCliente.Sum(d => d.Saldo), porCliente = deudaPorCliente }
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/cajas", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    var (ini, fin) = DiaArgentina.Rango(DiaArgentina.Hoy());
    var puesto = sesion.NroCaja.Value;
    var abiertas = db.InformeVenta.Where(v =>
        !v.Anulada && v.Fecha >= ini && v.Fecha < fin && v.IdCierre == null && v.NroCaja == puesto);
    var pendientesHoy = new
    {
        tickets = await abiertas.CountAsync(),
        total = await abiertas.SumAsync(v => (decimal?)v.Total) ?? 0
    };
    var items = await db.Cajas.Where(c => c.MetodoPago == "Total")
        .OrderByDescending(c => c.IdCierre)
        .Take(20)
        .Select(c => new { c.IdCierre, c.NroCaja, c.Fecha, c.NombreCierre, c.Total, c.CantidadVentas })
        .ToListAsync();
    return Results.Ok(new { nroCaja = puesto, pendientesHoy, items });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/cajas/abiertas", async (AppDbContext db, SesionActual sesion, DateOnly? fecha) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.EsDuenoOperativo(sesion.Rol ?? "")) return Results.Forbid();
    var (ini, fin) = DiaArgentina.Rango(fecha ?? DiaArgentina.Hoy());
    var cajas = await db.InformeVenta
        .Where(v => !v.Anulada && v.Fecha >= ini && v.Fecha < fin && v.IdCierre == null)
        .GroupBy(v => v.NroCaja)
        .Select(g => new { nroCaja = g.Key, tickets = g.Count(), total = g.Sum(v => v.Total) })
        .OrderBy(c => c.nroCaja)
        .ToListAsync();
    return Results.Ok(cajas);
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/configuracion/cajas", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var cantidad = await CantidadCajasLocal(db);
    return Results.Ok(new { cantidad });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPut("/configuracion/cajas", async (CantidadCajasPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (!Permisos.PuedeConfigurarCajas(sesion.Rol ?? "")) return Results.Forbid();
    if (pedido.Cantidad < 1) return Results.BadRequest("La cantidad mínima es 1.");
    var fila = await db.Configuracion.FirstOrDefaultAsync(c => c.Clave == "CantidadCajas");
    if (fila == null)
    {
        fila = new Configuracion { IdLocal = sesion.IdLocal.Value, Clave = "CantidadCajas", Valor = pedido.Cantidad.ToString() };
        db.Configuracion.Add(fila);
    }
    else
        fila.Valor = pedido.Cantidad.ToString();
    await db.SaveChangesAsync();
    return Results.Ok(new { cantidad = pedido.Cantidad });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/cajas/puestos", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var cantidad = await CantidadCajasLocal(db);
    var ocupaciones = await db.OcupacionesCaja
        .OrderBy(o => o.NroCaja)
        .Select(o => new { o.NroCaja, o.NombreUsuario, o.IdUsuario })
        .ToListAsync();
    return Results.Ok(new { cantidad, ocupaciones });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/cajas/puestos/{nro:int}/elegir", async (int nro, AppDbContext db, SesionActual sesion, JwtServicio jwt) =>
{
    if (sesion.IdLocal == null || sesion.IdUsuario == null) return Results.BadRequest("Elegí un local.");
    var cantidad = await CantidadCajasLocal(db);
    if (nro < 1 || nro > cantidad)
        return Results.BadRequest($"Elegí una caja entre 1 y {cantidad}.");
    var u = await db.Usuarios.IgnoreQueryFilters().FirstAsync(x => x.Id == sesion.IdUsuario);
    var otros = await db.OcupacionesCaja
        .Where(o => o.NroCaja == nro && o.IdUsuario != sesion.IdUsuario)
        .Select(o => o.NombreUsuario)
        .ToListAsync();
    var mias = await db.OcupacionesCaja.Where(o => o.IdUsuario == sesion.IdUsuario).ToListAsync();
    db.OcupacionesCaja.RemoveRange(mias);
    db.OcupacionesCaja.Add(new OcupacionCaja
    {
        IdLocal = sesion.IdLocal.Value,
        NroCaja = nro,
        IdUsuario = sesion.IdUsuario.Value,
        NombreUsuario = u.NombreUsuario,
        Desde = DateTimeOffset.UtcNow
    });
    await db.SaveChangesAsync();
    string? aviso = otros.Count == 0
        ? null
        : $"{string.Join(", ", otros)} está usando la Caja {nro}";
    return Results.Ok(new
    {
        token = jwt.Emitir(u, sesion.IdLocal, nro),
        nroCaja = nro,
        aviso
    });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/cajas/filtros", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var personas = await db.Cajas.Where(c => c.MetodoPago == "Total" && c.NombreCierre != "")
        .Select(c => c.NombreCierre)
        .Distinct()
        .OrderBy(n => n)
        .Take(maxPagina)
        .ToListAsync();
    var medios = await db.Cajas.Where(c => c.MetodoPago != "Total" && c.TipoDesglose == TipoDesgloseCaja.Medio)
        .Select(c => c.MetodoPago)
        .Distinct()
        .OrderBy(m => m)
        .Take(maxPagina)
        .ToListAsync();
    return Results.Ok(new { personas, medios });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/cajas/consulta", async (
    AppDbContext db,
    SesionActual sesion,
    DateOnly? desde,
    DateOnly? hasta,
    string? quien,
    string? medio,
    int pagina = 1,
    int tamano = 50) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    tamano = Math.Clamp(tamano, 1, maxPagina);
    pagina = Math.Max(1, pagina);
    var hoy = DiaArgentina.Hoy();
    var (mesIni, mesFin) = ServicioConsultaCajas.MesActual(hoy);
    var diaDesde = desde ?? mesIni;
    var diaHasta = hasta ?? mesFin;
    if (diaHasta < diaDesde)
        return Results.BadRequest("La fecha hasta no puede ser anterior a desde.");
    var (ini, _) = DiaArgentina.Rango(diaDesde);
    var (_, fin) = DiaArgentina.Rango(diaHasta);
    var enRango = await db.Cajas.Where(c => c.Fecha >= ini && c.Fecha < fin).ToListAsync();
    var filtradas = ServicioConsultaCajas.FiltrarTotales(enRango, quien, medio);
    var total = filtradas.Count;
    var items = filtradas
        .Skip((pagina - 1) * tamano)
        .Take(tamano)
        .Select(c => new { c.IdCierre, c.NroCaja, c.Fecha, c.NombreCierre, c.Total, c.CantidadVentas })
        .ToList();
    var paraUnificar = string.IsNullOrWhiteSpace(medio)
        ? filtradas
        : ServicioConsultaCajas.FiltrarTotales(enRango, quien, null);
    var unificables = ServicioUnificarCajas.GruposUnificables(paraUnificar)
        .Select(g => new { g.NroCaja, g.NombreCierre, dia = g.Dia.ToString("yyyy-MM-dd"), idsCierre = g.IdsCierre })
        .ToList();
    return Results.Ok(new { total, pagina, tamano, items, unificables });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/cajas/unificar", async (UnificarCajasPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (pedido.IdsCierre == null || pedido.IdsCierre.Count < 2)
        return Results.BadRequest("Elegí al menos dos cierres.");
    var ids = pedido.IdsCierre.Distinct().ToList();
    var filas = await db.Cajas.Where(c => ids.Contains(c.IdCierre)).ToListAsync();
    try
    {
        var r = ServicioUnificarCajas.Unificar(filas, ids);
        db.Cajas.RemoveRange(filas);
        db.Cajas.AddRange(r.Filas);
        var ventas = await db.InformeVenta.Where(v => v.IdCierre != null && ids.Contains(v.IdCierre.Value)).ToListAsync();
        foreach (var v in ventas)
            v.IdCierre = r.IdCierre;
        await db.SaveChangesAsync();
        return Results.Ok(new
        {
            r.IdCierre,
            eliminados = r.IdsEliminados,
            filas = r.Filas.Select(c => new { c.MetodoPago, c.CantidadVentas, c.Total })
        });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/cajas/apertura/actual", async (AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    var nro = sesion.NroCaja.Value;
    var actual = await db.AperturasCaja.AsNoTracking()
        .Where(a => a.NroCaja == nro && a.IdCierre == null)
        .OrderByDescending(a => a.Fecha)
        .FirstOrDefaultAsync();
    if (actual != null)
    {
        var lineas = await db.FondosCajaLineas.AsNoTracking()
            .Where(f => f.IdAperturaCaja == actual.Id)
            .OrderBy(f => f.Id)
            .Select(f => new { f.IdMetodoPago, f.DescripcionMetodoPago, f.Importe })
            .ToListAsync();
        return Results.Ok(new
        {
            abierta = true,
            nroCaja = nro,
            apertura = new { actual.Id, actual.Fecha, actual.NombreUsuario, lineas },
            ultimoCierre = Array.Empty<object>()
        });
    }
    var ultimoIdCierre = await db.FondosCajaLineas.AsNoTracking()
        .Where(f => f.Tipo == ServicioFondoCaja.Cierre && f.NroCaja == nro && f.IdCierre != null)
        .MaxAsync(f => (int?)f.IdCierre);
    var ultimo = ultimoIdCierre == null
        ? []
        : await db.FondosCajaLineas.AsNoTracking()
            .Where(f => f.Tipo == ServicioFondoCaja.Cierre && f.IdCierre == ultimoIdCierre)
            .OrderBy(f => f.Id)
            .Select(f => new { f.IdMetodoPago, f.DescripcionMetodoPago, f.Importe })
            .ToListAsync();
    return Results.Ok(new { abierta = false, nroCaja = nro, apertura = (object?)null, ultimoCierre = ultimo });
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/cajas/apertura", async (AbrirCajaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    var nro = sesion.NroCaja.Value;
    if (await db.AperturasCaja.AnyAsync(a => a.NroCaja == nro && a.IdCierre == null))
        return Results.BadRequest("La caja ya está abierta.");
    var ids = pedido.Lineas.Select(l => l.IdMetodoPago).Distinct().ToList();
    var medios = await db.MetodosPago.AsNoTracking().Where(m => ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Descripcion);
    if (medios.Count != ids.Count)
        return Results.BadRequest("Algún medio de pago no existe.");
    var nombre = sesion.IdUsuario == null
        ? ""
        : (await db.Usuarios.IgnoreQueryFilters().FirstAsync(u => u.Id == sesion.IdUsuario)).NombreUsuario;
    try
    {
        var (apertura, lineas) = ServicioFondoCaja.CrearApertura(
            sesion.IdLocal.Value, nro, sesion.IdUsuario, nombre, DateTimeOffset.UtcNow,
            pedido.Lineas.Select(l => (l.IdMetodoPago, medios[l.IdMetodoPago], l.Importe)));
        db.AperturasCaja.Add(apertura);
        await db.SaveChangesAsync();
        foreach (var l in lineas)
            l.IdAperturaCaja = apertura.Id;
        db.FondosCajaLineas.AddRange(lineas);
        await db.SaveChangesAsync();
        return Results.Ok(new
        {
            apertura.Id,
            apertura.Fecha,
            apertura.NombreUsuario,
            lineas = lineas.Select(l => new { l.IdMetodoPago, l.DescripcionMetodoPago, l.Importe })
        });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/cajas/cierres/{idCierre:int}", async (int idCierre, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    var filas = await db.Cajas.Where(c => c.IdCierre == idCierre).OrderBy(c => c.IdCaja).ToListAsync();
    if (filas.Count == 0) return Results.NotFound();
    return Results.Ok(await VistaCierre(db, idCierre, filas));
}).RequireAuthorization().RequireRateLimiting("api");

app.MapGet("/cajas/{nro:int}", async (int nro, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    // Compat: si existe IdCierre = nro, devolver ese cierre; si no, último Total del puesto.
    var porId = await db.Cajas.Where(c => c.IdCierre == nro).OrderBy(c => c.IdCaja).ToListAsync();
    if (porId.Count > 0)
        return Results.Ok(await VistaCierre(db, nro, porId));
    return Results.NotFound();
}).RequireAuthorization().RequireRateLimiting("api");

app.MapPost("/cajas/cerrar", async (CerrarCajaPedido pedido, AppDbContext db, SesionActual sesion) =>
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.NroCaja == null) return Results.BadRequest("Elegí una caja.");
    var dia = pedido.Fecha ?? DiaArgentina.Hoy();
    var (ini, fin) = DiaArgentina.Rango(dia);
    var ventas = await db.InformeVenta.Where(v => v.Fecha >= ini && v.Fecha < fin).ToListAsync();
    var idsVentas = ventas.Select(v => v.IdInformeVenta).ToList();
    var pagosPorVenta = await db.PagosVenta.Where(p => idsVentas.Contains(p.IdInformeVenta))
        .GroupBy(p => p.IdInformeVenta)
        .ToDictionaryAsync(g => g.Key, g => (IReadOnlyList<PagoVenta>)g.ToList());
    var puedeCerrarTodas = Permisos.EsDuenoOperativo(sesion.Rol ?? "");
    var puestosAbiertos = ventas.Where(v => v.IdCierre == null).Select(v => v.NroCaja).Distinct().OrderBy(n => n).ToList();
    var puestos = pedido.Todas && puedeCerrarTodas
        ? puestosAbiertos
        : puestosAbiertos.Where(n => n == sesion.NroCaja.Value).ToList();
    var idCierre = (await db.Cajas.MaxAsync(c => (int?)c.IdCierre) ?? 0) + 1;
    var nombre = sesion.IdUsuario == null
        ? ""
        : (await db.Usuarios.IgnoreQueryFilters().FirstAsync(u => u.Id == sesion.IdUsuario)).NombreUsuario;
    var idsUsuarios = ventas.Where(v => v.IdUsuario != null).Select(v => v.IdUsuario!.Value).Distinct().ToList();
    var nombres = await db.Usuarios.IgnoreQueryFilters()
        .Where(u => idsUsuarios.Contains(u.Id))
        .ToDictionaryAsync(u => u.Id, u => u.NombreUsuario);
    var tipo = string.Equals(pedido.Desglose, "usuario", StringComparison.OrdinalIgnoreCase)
        ? TipoDesgloseCaja.Usuario
        : TipoDesgloseCaja.Medio;
    try
    {
        var fondosPorPuesto = (pedido.Fondos ?? []).ToDictionary(f => f.NroCaja, f => f.Lineas);
        var idsMediosFondo = fondosPorPuesto.Values.SelectMany(l => l).Select(l => l.IdMetodoPago).Distinct().ToList();
        var mediosFondo = idsMediosFondo.Count == 0
            ? new Dictionary<int, string>()
            : await db.MetodosPago.AsNoTracking().Where(m => idsMediosFondo.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Descripcion);
        var resultados = new List<ResultadoCierre>();
        foreach (var puesto in puestos)
        {
            var r = ServicioCierre.Cerrar(
                ventas,
                puesto,
                idCierre++,
                sesion.IdLocal.Value,
                sesion.IdUsuario,
                nombre,
                DateTimeOffset.UtcNow,
                tipo,
                nombres,
                pagosPorVenta);
            resultados.Add(r);
            db.Cajas.AddRange(r.Filas);
            var aperturaAbierta = await db.AperturasCaja
                .Where(a => a.NroCaja == puesto && a.IdCierre == null)
                .OrderByDescending(a => a.Fecha)
                .FirstOrDefaultAsync();
            if (aperturaAbierta != null)
                aperturaAbierta.IdCierre = r.IdCierre;
            if (fondosPorPuesto.TryGetValue(puesto, out var lineasFondo) && lineasFondo.Count > 0)
            {
                if (lineasFondo.Any(l => !mediosFondo.ContainsKey(l.IdMetodoPago)))
                    throw new ErrorNegocio("Algún medio de pago del fondo de caja no existe.");
                db.FondosCajaLineas.AddRange(ServicioFondoCaja.CrearCierre(
                    sesion.IdLocal.Value, r.IdCierre, puesto,
                    lineasFondo.Select(l => (l.IdMetodoPago, mediosFondo[l.IdMetodoPago], l.Importe))));
            }
        }
        if (resultados.Count == 0)
            throw new ErrorNegocio("No hay ventas para cerrar en ese día.");
        await db.SaveChangesAsync();
        var primero = resultados[0];
        return Results.Ok(new
        {
            idCierre = primero.IdCierre,
            nroCaja = primero.NroCaja,
            filas = primero.Filas.Select(c => new { c.MetodoPago, c.CantidadVentas, c.Total }),
            cierres = resultados.Select(r => new { r.IdCierre, r.NroCaja })
        });
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}).RequireAuthorization().RequireRateLimiting("api");

app.Run();

static async Task<decimal> UmbralStockBajo(AppDbContext db)
{
    var valor = (await db.Configuracion.FirstOrDefaultAsync(c => c.Clave == "UmbralStockBajo"))?.Valor;
    return decimal.TryParse(valor, out var umbral) && umbral >= 0 ? umbral : 5;
}

static IQueryable<Producto> FiltrarProductos(IQueryable<Producto> consulta, FiltroProductos f, decimal umbral, AppDbContext? db = null)
{
    if (f.Sector == true || string.Equals(f.Tipo, "sector", StringComparison.OrdinalIgnoreCase))
        consulta = consulta.Where(p => p.ProductoSector);
    else if (f.Sector == false || string.Equals(f.Tipo, "comun", StringComparison.OrdinalIgnoreCase))
        consulta = consulta.Where(p => !p.ProductoSector);
    if (f.IdGrupo is > 0)
        consulta = consulta.Where(p => p.IdGrupoProducto == f.IdGrupo);
    else if (f.SinGrupo == true)
        consulta = consulta.Where(p => p.IdGrupoProducto == 0);
    if (f.IdProveedor is > 0)
        consulta = consulta.Where(p => p.IdProveedor == f.IdProveedor);
    if (f.IdCategoria is > 0)
    {
        var idCat = f.IdCategoria.Value;
        consulta = db == null
            ? consulta.Where(p => p.IdCategoria == idCat)
            : consulta.Where(p => p.IdCategoria == idCat
                || (p.IdGrupoProducto != 0 && db.GrupoProductos.Any(g => g.IdGrupoProducto == p.IdGrupoProducto && g.IdCategoria == idCat)));
    }
    else if (f.IdCategoria == -1)
    {
        consulta = db == null
            ? consulta.Where(p => p.IdCategoria == null)
            : consulta.Where(p => p.IdCategoria == null
                && (p.IdGrupoProducto == 0 || !db.GrupoProductos.Any(g => g.IdGrupoProducto == p.IdGrupoProducto && g.IdCategoria != null)));
    }
    if (f.Publicado is bool soloPublicados)
        consulta = consulta.Where(p => p.Publicado == soloPublicados);
    if (f.StockBajo == true)
        consulta = consulta.Where(p => !p.ProductoSector && p.Cantidad <= umbral);
    if (!string.IsNullOrWhiteSpace(f.Codigo))
        consulta = consulta.Where(ServicioTalles.TieneCodigo(f.Codigo));
    else if (Busqueda.Patron(f.Q) is string patron)
        consulta = consulta.Where(p => EF.Functions.ILike(p.Nombre, patron) || EF.Functions.ILike(p.Codigo, patron));
    return consulta;
}

static List<int> IdsDeLista(string? lista, int maximo) =>
    (lista ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Take(maximo)
        .Select(t => int.TryParse(t, out var id) ? id : 0)
        .Where(id => id > 0)
        .Distinct()
        .ToList();

/// <summary>0 es «sin categoría propia». Una de otro local no se encuentra por el filtro de <c>IdLocal</c>.</summary>
static async Task<Categoria?> CategoriaElegida(AppDbContext db, int idCategoria)
{
    if (idCategoria == 0) return null;
    return await db.Categorias.FirstOrDefaultAsync(c => c.Id == idCategoria)
        ?? throw new ErrorNegocio("La categoría no existe.");
}

static async Task<int> CopiarCatalogoAlLocal(AppDbContext db, int idDueno, int idLocalDestino, AltaLocalAdminPedido pedido, string usuario)
{
    if (pedido.IdLocalOrigen <= 0) return 0;
    var propio = await db.UsuarioLocales.AnyAsync(x => x.IdUsuario == idDueno && x.IdLocal == pedido.IdLocalOrigen);
    if (!propio) throw new ErrorNegocio("Ese local no es de este dueño.");

    var idOrigen = pedido.IdLocalOrigen;
    var grupos = await db.GrupoProductos.IgnoreQueryFilters().Where(g => g.IdLocal == idOrigen).ToListAsync();
    var proveedores = await db.Proveedores.IgnoreQueryFilters().Where(p => p.IdLocal == idOrigen).ToListAsync();
    var productos = await db.Productos.IgnoreQueryFilters().Where(p => p.IdLocal == idOrigen).ToListAsync();
    var copia = ServicioAdmin.CopiarCatalogo(grupos, proveedores, productos, idLocalDestino, pedido.CopiarStock, DateTimeOffset.UtcNow, usuario);
    db.GrupoProductos.AddRange(copia.Grupos);
    db.Proveedores.AddRange(copia.Proveedores);
    await db.SaveChangesAsync();
    foreach (var item in copia.Productos)
    {
        if (copia.GrupoPorIdOrigen.TryGetValue(item.IdGrupoOrigen, out var grupo))
            item.Producto.IdGrupoProducto = grupo.IdGrupoProducto;
        if (copia.ProveedorPorIdOrigen.TryGetValue(item.IdProveedorOrigen, out var proveedor))
            item.Producto.IdProveedor = proveedor.Id;
        db.Productos.Add(item.Producto);
    }
    return copia.Productos.Count;
}

static async Task<IResult> EmitirPagoContratacion(Local local, AppDbContext db, ClienteMercadoPago mp, ILoggerFactory logs, IConfiguration config, int idPlan)
{
    (PlanAbono plan, decimal importe, int meses, DescuentoAbono? _) elegido;
    try
    {
        elegido = await ConsultaPlanes.Resolver(db, local.IdLocal, idPlan);
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
    var ahora = DateTimeOffset.UtcNow;
    var vigente = await PreferenciaContratacion(db, local.IdLocal, ahora);
    if (vigente != null && vigente.IdPlan == elegido.plan.Id && vigente.Importe == elegido.importe)
        return Results.Ok(new { local.IdLocal, local.Nombre, urlPago = vigente.UrlPago });
    if (vigente != null)
    {
        vigente.Estado = Abono.Rechazado;
        await db.SaveChangesAsync();
    }

    var abono = ServicioAbono.NuevoAbono(local.IdLocal, Abono.OrigenMp, ahora, elegido.importe, elegido.meses, elegido.plan.Id);
    db.Abonos.Add(abono);
    await db.SaveChangesAsync();
    try
    {
        var web = config["App:UrlWeb"];
        if (string.IsNullOrWhiteSpace(web)) throw new InvalidOperationException("Falta App:UrlWeb.");
        var preferencia = await mp.CrearPreferencia(abono, local.Nombre, $"{web.TrimEnd('/')}/locales");
        abono.IdPreferenciaMp = preferencia.Id;
        abono.UrlPago = preferencia.UrlPago;
        await db.SaveChangesAsync();
        return Results.Ok(new { local.IdLocal, local.Nombre, urlPago = abono.UrlPago });
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
    {
        logs.CreateLogger("MercadoPago").LogError(ex, "No se pudo crear la preferencia del local {IdLocal}", local.IdLocal);
        abono.Estado = Abono.Rechazado;
        await db.SaveChangesAsync();
        return Results.Json(ErrorMercadoPago, statusCode: StatusCodes.Status502BadGateway);
    }
}

static async Task<Abono?> PreferenciaContratacion(AppDbContext db, int idLocal, DateTimeOffset ahora)
{
    var desde = ahora.AddMinutes(-30);
    return await db.Abonos.IgnoreQueryFilters()
        .Where(a => a.IdLocal == idLocal && a.Estado == Abono.Pendiente && a.Origen == Abono.OrigenMp && a.UrlPago != null && a.FechaCreacion > desde)
        .OrderByDescending(a => a.FechaCreacion)
        .FirstOrDefaultAsync();
}

static async Task<Abono?> AbonoPendiente(AppDbContext db, DateTimeOffset ahora)
{
    var desde = ahora.AddMinutes(-30);
    return await db.Abonos
        .Where(a => a.Estado == Abono.Pendiente && a.Origen == Abono.OrigenMp && a.UrlPago != null && a.FechaCreacion > desde)
        .OrderByDescending(a => a.FechaCreacion)
        .FirstOrDefaultAsync();
}

static async Task<Abono?> AbonoGestionPendiente(AppDbContext db, DateTimeOffset ahora)
{
    var desde = ahora.AddMinutes(-30);
    return await db.Abonos
        .Where(a => a.Estado == Abono.Pendiente && a.Origen == Abono.OrigenGestion && a.UrlPago != null && a.FechaCreacion > desde)
        .OrderByDescending(a => a.FechaCreacion)
        .FirstOrDefaultAsync();
}

static async Task<int> CantidadCajasLocal(AppDbContext db)
{
    var valor = (await db.Configuracion.FirstOrDefaultAsync(c => c.Clave == "CantidadCajas"))?.Valor;
    return int.TryParse(valor, out var n) && n >= 1 ? n : 1;
}

static async Task<bool> EmpleadoVeVentasCaja(AppDbContext db, SesionActual sesion) =>
    Permisos.PuedeVerVentasDeLaCaja(sesion.Rol ?? "",
        (await db.Configuracion.FirstOrDefaultAsync(c => c.Clave == Permisos.ClaveEmpleadoVeVentasCaja))?.Valor == "1");

static async Task<ConfiguracionLocalPedido> LeerConfiguracionLocal(AppDbContext db, Local local)
{
    var filas = await db.Configuracion.ToListAsync();
    var valores = filas.ToDictionary(c => c.Clave, c => c.Valor, StringComparer.OrdinalIgnoreCase);
    var defaults = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["FactorGanancia"] = "1",
        ["FactorGananciaSector"] = "1",
        ["FactorGananciaGenerico"] = "1",
        ["IVA"] = "1.21",
        ["StockRigido"] = "0",
        ["UmbralStockBajo"] = "5",
        ["EmpleadoPuedeModificarPrecios"] = "0",
        ["EmpleadoPuedeFiar"] = "0",
        [PermisoPedidosTienda.Clave] = "0",
        [Permisos.ClaveEmpleadoVeVentasCaja] = "0",
        [Permisos.ClaveEmpleadoPuedeSumarStock] = "0",
        ["FormatoTicket"] = "POS-80",
        ["ImprimirTicketAlCobrar"] = "1",
        ["PermitirCantidadesNegativas"] = "0",
        ["CantidadCajas"] = "1"
    };
    foreach (var (clave, valor) in defaults)
    {
        if (valores.ContainsKey(clave)) continue;
        var fila = new Configuracion { IdLocal = local.IdLocal, Clave = clave, Valor = valor };
        db.Configuracion.Add(fila);
        valores[clave] = valor;
    }
    return new ConfiguracionLocalPedido
    {
        NombreLocal = local.Nombre,
        FactorGanancia = DecimalConfig(valores["FactorGanancia"], 1),
        FactorGananciaSector = DecimalConfig(valores["FactorGananciaSector"], 1),
        FactorGananciaGenerico = DecimalConfig(valores["FactorGananciaGenerico"], 1),
        Iva = DecimalConfig(valores["IVA"], 1.21m),
        StockRigido = BoolConfig(valores["StockRigido"]),
        UmbralStockBajo = DecimalConfig(valores["UmbralStockBajo"], 5),
        EmpleadoPuedeModificarPrecios = BoolConfig(valores["EmpleadoPuedeModificarPrecios"]),
        EmpleadoPuedeFiar = BoolConfig(valores["EmpleadoPuedeFiar"]),
        EmpleadoVePedidosTienda = BoolConfig(valores[PermisoPedidosTienda.Clave]),
        EmpleadoVeVentasCaja = BoolConfig(valores[Permisos.ClaveEmpleadoVeVentasCaja]),
        EmpleadoPuedeSumarStock = BoolConfig(valores[Permisos.ClaveEmpleadoPuedeSumarStock]),
        FormatoTicket = ServicioTicket.FormatoODefault(valores["FormatoTicket"]),
        ImprimirTicketAlCobrar = BoolConfig(valores["ImprimirTicketAlCobrar"]),
        PermitirCantidadesNegativas = BoolConfig(valores["PermitirCantidadesNegativas"]),
        CantidadCajas = IntConfig(valores["CantidadCajas"], 1)
    };
}

static string? DataUrl(PlantillaCartel? plantilla) =>
    plantilla == null ? null : $"data:{plantilla.TipoContenido};base64,{Convert.ToBase64String(plantilla.Datos)}";

static byte[] DecodificarBase64(string imagen)
{
    var texto = imagen ?? "";
    var coma = texto.IndexOf(',');
    if (texto.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && coma > 0)
        texto = texto[(coma + 1)..];
    try
    {
        return Convert.FromBase64String(texto.Trim());
    }
    catch (FormatException)
    {
        throw new ErrorNegocio("El archivo no es válido.");
    }
}

static async Task<ConfiguracionLocalPedido> ConfiguracionDelLocal(AppDbContext db, SesionActual sesion)
{
    var local = await db.Locales.FirstAsync(l => l.IdLocal == sesion.IdLocal);
    return await LeerConfiguracionLocal(db, local);
}

static async Task<(List<Producto> Productos, List<GrupoProductos> Grupos, List<ProductoProveedor> Vinculos, ConfiguracionLocalPedido Config)>
    CargarListaProveedor(AppDbContext db, SesionActual sesion, int idProveedor, List<FilaLista> filas)
{
    var codigos = filas.Select(f => f.Codigo.Trim()).Where(c => c.Length > 0).Distinct().ToList();
    var productos = await db.Productos.Where(p => codigos.Contains(p.Codigo)).ToListAsync();
    var idsGrupo = productos.Select(p => p.IdGrupoProducto).Where(g => g > 0).Distinct().ToList();
    var miembros = await db.Productos.Where(p => idsGrupo.Contains(p.IdGrupoProducto)).ToListAsync();
    var todos = productos.Union(miembros).ToList();
    var grupos = await db.GrupoProductos.Where(g => idsGrupo.Contains(g.IdGrupoProducto)).ToListAsync();
    var ids = todos.Select(p => p.Id).ToList();
    var vinculos = await db.ProductosProveedor.Where(v => v.IdProveedor == idProveedor && ids.Contains(v.IdProducto)).ToListAsync();
    return (todos, grupos, vinculos, await ConfiguracionDelLocal(db, sesion));
}

static async Task<List<Producto>> ProductosPorCodigo(AppDbContext db, IEnumerable<FilaCatalogo> filas)
{
    var codigos = filas.Select(f => f.Codigo.Trim()).Where(c => c.Length > 0).Distinct().ToList();
    return await db.Productos.Where(p => codigos.Contains(p.Codigo)).ToListAsync();
}

static async Task<string> TelefonoVentas(AppDbContext db) =>
    await LocalesTienda.AjustePublico(db, Ajuste.TelefonoVentas) ?? "";

static Task<bool> EnviarConfirmacion(IHttpClientFactory clientes, string apiKey, string desde, string para, string enlace) =>
    EnviarCorreo(clientes, apiKey, desde, para, "Confirmá tu cuenta de TiendaCaja",
        "Abrí este enlace para activar la cuenta. Vence en 48 horas.\n\n" + enlace + "\n");

static async Task<bool> EnviarCorreoArrepentimiento(
    IHttpClientFactory clientes, IConfiguration config, ILoggerFactory logs, Arrepentimiento tramite, string asunto)
{
    var apiKey = config["Resend:ApiKey"];
    var desde = config["Resend:Desde"];
    if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(desde))
        return false;
    var plazo = tramite.DentroDePlazo == true ? "Está dentro de los 10 días."
        : tramite.DentroDePlazo == false ? "Está fuera de los 10 días."
        : "No pudimos asociar un pago o pedido para calcular el plazo.";
    var texto = $"Hola {tramite.Nombre},\n\n{asunto}.\nCódigo: {tramite.Codigo}\nEstado: {tramite.Estado}\n{plazo}\n";
    if (!string.IsNullOrEmpty(tramite.Motivo)) texto += $"Motivo: {tramite.Motivo}\n";
    if (!string.IsNullOrEmpty(tramite.Nota)) texto += $"Nota: {tramite.Nota}\n";
    try
    {
        return await EnviarCorreo(clientes, apiKey, desde, tramite.Correo, $"TiendaCaja · {asunto}", texto);
    }
    catch (Exception ex)
    {
        logs.CreateLogger("Correo").LogError(ex, "No se pudo mandar el mail del arrepentimiento {Codigo}", tramite.Codigo);
        return false;
    }
}

static async Task<bool> EnviarCorreo(IHttpClientFactory clientes, string apiKey, string desde, string para, string asunto, string texto)
{
    var req = new HttpRequestMessage(HttpMethod.Post, "emails");
    req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + apiKey);
    req.Content = JsonContent.Create(new
    {
        from = desde,
        to = new[] { para },
        subject = asunto,
        text = texto
    });
    using var resp = await clientes.CreateClient("resend").SendAsync(req);
    return resp.IsSuccessStatusCode;
}

static (string SiteKey, string Secreto)? ClavesCaptcha(IConfiguration config, IWebHostEnvironment env)
{
    var site = config["Turnstile:SiteKey"];
    var secreto = config["Turnstile:Secret"];
    if (ServicioCaptcha.EstaActivo(site, secreto))
        return (site!, secreto!);
    if (!env.IsDevelopment())
        return null;
    return ("1x00000000000000000000AA", "1x0000000000000000000000000000000AA");
}

static async Task<bool> CaptchaValido(IHttpClientFactory clientes, string secreto, string token, string? ip)
{
    var cuerpo = new FormUrlEncodedContent(new Dictionary<string, string>
    {
        ["secret"] = secreto,
        ["response"] = token,
        ["remoteip"] = ip ?? ""
    });
    using var resp = await clientes.CreateClient("turnstile").PostAsync("turnstile/v0/siteverify", cuerpo);
    if (!resp.IsSuccessStatusCode) return false;
    using var json = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
    return json.RootElement.TryGetProperty("success", out var exito) && exito.ValueKind == JsonValueKind.True;
}

static string AperturaContacto(IDataProtectionProvider proteccion) =>
    proteccion.CreateProtector("contacto-apertura")
        .Protect(DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());

static TimeSpan? EdadApertura(IDataProtectionProvider proteccion, string? apertura)
{
    if (string.IsNullOrWhiteSpace(apertura) || apertura.Length > 400)
        return null;
    try
    {
        var texto = proteccion.CreateProtector("contacto-apertura").Unprotect(apertura);
        if (!long.TryParse(texto, out var unix))
            return null;
        return DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeSeconds(unix);
    }
    catch (System.Security.Cryptography.CryptographicException)
    {
        return null;
    }
}

static async Task<bool> FormularioContactoActivo(AppDbContext db)
{
    var valor = await LocalesTienda.AjustePublico(db, Ajuste.FormularioContacto);
    return ServicioContacto.EstaActivo(valor);
}

static async Task PurgarMensajesLeidos(AppDbContext db)
{
    var ahora = DateTimeOffset.UtcNow;
    var limite = ahora.AddDays(-ServicioContacto.DiasHastaBorrar);
    var vencidos = await db.MensajesContacto.Where(m => m.Leido != null && m.Leido <= limite).ToListAsync();
    if (vencidos.Count == 0) return;
    db.MensajesContacto.RemoveRange(vencidos);
    await db.SaveChangesAsync();
}

static async Task<string> EmailVentas(AppDbContext db) =>
    await LocalesTienda.AjustePublico(db, Ajuste.EmailVentas) ?? ServicioAdmin.EmailVentasGenerico;

static async Task AsegurarEmailVentas(AppDbContext db)
{
    if (await db.Ajustes.AnyAsync(a => a.Clave == Ajuste.EmailVentas)) return;
    db.Ajustes.Add(new Ajuste { Clave = Ajuste.EmailVentas, Valor = ServicioAdmin.EmailVentasGenerico });
    await db.SaveChangesAsync();
}

static async Task GuardarAjuste(AppDbContext db, string clave, string valor)
{
    var ajuste = await db.Ajustes.FirstOrDefaultAsync(a => a.Clave == clave);
    if (ajuste == null)
        db.Ajustes.Add(new Ajuste { Clave = clave, Valor = valor });
    else
        ajuste.Valor = valor;
}

static async Task AsegurarTelefonoVentas(AppDbContext db, string? configurado)
{
    if (await db.Ajustes.AnyAsync(a => a.Clave == Ajuste.TelefonoVentas)) return;
    if (string.IsNullOrWhiteSpace(configurado)) return;
    try
    {
        db.Ajustes.Add(new Ajuste { Clave = Ajuste.TelefonoVentas, Valor = ServicioAdmin.GuardarTelefonoVentas(configurado) });
        await db.SaveChangesAsync();
    }
    catch (ErrorNegocio)
    {
    }
}

static async Task<IResult> CambiarActivoLocal(int idLocal, bool activo, ClaveAdminPedido pedido, AppDbContext db, SesionActual sesion, IConfiguration config)
{
    if (!Permisos.PuedeAdministrarPlataforma(sesion.Rol ?? "")) return Results.Forbid();
    var local = await db.Locales.FirstOrDefaultAsync(l => l.IdLocal == idLocal);
    if (local == null) return Results.NotFound();
    try
    {
        ServicioAdmin.ValidarClaveSecreta(pedido.Clave, config["Admin:Clave"]);
        if (activo) ServicioAdmin.Activar(local);
        else ServicioAdmin.Desactivar(local);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
    catch (ErrorNegocio ex)
    {
        return Results.BadRequest(ex.Message);
    }
}

static string? UrlContacto(string telefono, string texto = "Hola")
{
    if (string.IsNullOrWhiteSpace(telefono)) return null;
    try
    {
        return ServicioOrdenCompra.UrlWhatsApp(telefono, texto);
    }
    catch (ErrorNegocio)
    {
        return null;
    }
}

static object OrdenDto(OrdenCompra orden) => new
{
    orden.Id,
    orden.IdProveedor,
    orden.Fecha,
    orden.NombreUsuario,
    orden.Recibida,
    orden.FechaRecepcion,
    orden.NombreUsuarioRecepcion,
    lineas = orden.Lineas.OrderBy(l => l.Id)
        .Select(l => new { l.Id, l.IdProducto, l.Nombre, l.Cantidad, l.CantidadRecibida, l.NombrePack, l.UnidadesPack, descripcion = ServicioOrdenCompra.Descripcion(l) })
};

static string? ValidarProveedorPedido(ProveedorPedido pedido)
{
    var nombre = pedido.Nombre?.Trim() ?? "";
    if (nombre.Length == 0) return "El nombre es obligatorio.";
    if (nombre.Length > 200 || (pedido.TipoProductos?.Length ?? 0) > 200) return "Nombre o tipo de productos demasiado largo.";
    pedido.TipoProductos ??= "";
    pedido.Telefono = pedido.Telefono?.Trim() ?? "";
    if (pedido.Telefono.Length == 0) return null;
    if (pedido.Telefono.Length > 30) return "El teléfono es demasiado largo.";
    try
    {
        ServicioOrdenCompra.NormalizarTelefono(pedido.Telefono);
        return null;
    }
    catch (ErrorNegocio ex)
    {
        return ex.Message;
    }
}

static void GuardarConfiguracion(AppDbContext db, int idLocal, string clave, object valor)
{
    var fila = db.Configuracion.Local.FirstOrDefault(c => c.IdLocal == idLocal && c.Clave == clave);
    if (fila == null)
    {
        fila = new Configuracion { IdLocal = idLocal, Clave = clave };
        db.Configuracion.Add(fila);
    }
    fila.Valor = valor switch
    {
        bool b => b ? "1" : "0",
        decimal d => d.ToString(CultureInfo.InvariantCulture),
        _ => Convert.ToString(valor, CultureInfo.InvariantCulture) ?? ""
    };
}

static decimal FactorLibre(List<Configuracion> filas, int idLocal, string clave)
{
    var valor = filas.FirstOrDefault(c => c.IdLocal == idLocal && c.Clave == clave)?.Valor;
    return decimal.TryParse(valor, NumberStyles.Any, CultureInfo.InvariantCulture, out var factor) && factor > 0
        ? factor
        : 1m;
}

static decimal DecimalConfig(string valor, decimal defecto) =>
    decimal.TryParse(valor, NumberStyles.Any, CultureInfo.InvariantCulture, out var resultado) ? resultado : defecto;

static bool BoolConfig(string valor) => valor is "1" or "true" or "True";

static int IntConfig(string valor, int defecto) =>
    int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out var resultado) && resultado >= 1 ? resultado : defecto;

static async Task<InformeVenta?> VentaYaRecibida(AppDbContext db, int idLocal, Guid? idVentaCliente)
{
    if (idVentaCliente == null || idVentaCliente == Guid.Empty) return null;
    var guardadas = await db.InformeVenta.AsNoTracking().Where(v => v.IdVentaCliente == idVentaCliente).ToListAsync();
    return ServicioVentaSinConexion.Existente(guardadas, idLocal, idVentaCliente);
}

static async Task<bool> EsperaMercadoPago(AppDbContext db, VentaPedido pedido)
{
    var ids = pedido.Pagos.Select(p => p.IdMetodoPago).Distinct().ToList();
    if (ids.Count == 0 && !string.IsNullOrWhiteSpace(pedido.MetodoPago))
    {
        var unico = await db.MetodosPago.FirstOrDefaultAsync(m => m.Activo && m.Descripcion == pedido.MetodoPago);
        if (unico != null) ids.Add(unico.Id);
    }
    if (ids.Count == 0) return false;
    var integraciones = await db.MetodosPago.Where(m => ids.Contains(m.Id)).Select(m => m.Integracion).ToListAsync();
    return integraciones.Any(IntegracionPago.EsMercadoPago);
}

static string RedirectMercadoPago(IConfiguration config)
{
    var propia = config["MercadoPago:RedirectUri"];
    if (!string.IsNullOrWhiteSpace(propia)) return propia;
    var api = config["App:UrlApi"];
    if (string.IsNullOrWhiteSpace(api))
        throw new InvalidOperationException("Falta MercadoPago:RedirectUri.");
    return $"{api.TrimEnd('/')}/mercadopago/vuelta";
}

static object VistaCobro(CobroMercadoPago cobro) => new
{
    cobro.Id,
    cobro.Estado,
    cobro.Modo,
    cobro.Importe,
    qrData = cobro.QrData,
    cobro.IdInformeVenta
};

static async Task<bool> PuedeFiar(AppDbContext db, SesionActual sesion)
{
    var habilitado = (await db.Configuracion.FirstOrDefaultAsync(c => c.Clave == "EmpleadoPuedeFiar"))?.Valor == "1";
    return Permisos.PuedeFiar(sesion.Rol ?? "", habilitado);
}

static async Task<Cliente> ClienteDeLaCuenta(AppDbContext db, int idLocal, CuentaPedido pedido)
{
    if (pedido.IdCliente is int id)
        return await db.Clientes.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new ErrorNegocio("El cliente no existe.");
    if (pedido.ClienteNuevo == null)
        throw new ErrorNegocio("Elegí o cargá un cliente.");
    var cliente = ServicioCuentas.NuevoCliente(idLocal, pedido.ClienteNuevo.Nombre, pedido.ClienteNuevo.Telefono);
    db.Clientes.Add(cliente);
    await db.SaveChangesAsync();
    return cliente;
}

static object VistaCuenta(CuentaPendiente cuenta, Cliente cliente) => new
{
    cuenta.Id,
    cuenta.IdCliente,
    cliente = cliente.Nombre,
    telefono = cliente.Telefono,
    cuenta.Fecha,
    cuenta.NroCaja,
    cuenta.NombreUsuario,
    cuenta.Importe,
    cuenta.Saldo,
    cuenta.Estado,
    cuenta.FechaIncobrable,
    cuenta.UsuarioIncobrable,
    lineas = cuenta.Lineas.Select(l => new { l.Id, l.IdProducto, l.Codigo, l.Nombre, l.Cantidad, l.Precio, l.SubTotal, l.DescripcionOferta, l.IdTalleProducto, l.Talle }),
    pagos = cuenta.Pagos.OrderBy(p => p.Fecha).Select(p => new { p.Id, p.Fecha, p.Importe, p.IdInformeVenta }),
    ticket = cuenta.Lineas.Count > 0 ? ServicioTicket.DeCuenta(cuenta, cliente.Nombre) : null
};

static async Task<(string? Error, bool FaltaConfirmar)> GuardarOferta(AppDbContext db, Oferta oferta, OfertaPedido pedido)
{
    oferta.IdProducto = pedido.IdProducto;
    oferta.Tipo = pedido.Tipo;
    oferta.Porcentaje = pedido.Porcentaje;
    oferta.Lleva = pedido.Lleva;
    oferta.Paga = pedido.Paga;
    oferta.PrecioUnidad = pedido.PrecioUnidad;
    oferta.FechaDesde = pedido.FechaDesde;
    oferta.FechaHasta = pedido.SinFin ? DateOnly.MaxValue : pedido.FechaHasta;
    oferta.AnulaConDescuentoCaja = pedido.AnulaConDescuentoCaja;
    oferta.AnulaConAlCosto = pedido.AnulaConAlCosto;
    oferta.PermiteNoAplicarEnCaja = pedido.PermiteNoAplicarEnCaja;
    oferta.EnTienda = pedido.EnTienda;
    var producto = await db.Productos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == pedido.IdProducto);
    var otras = await db.Ofertas.AsNoTracking().Where(o => o.IdProducto == pedido.IdProducto).ToListAsync();
    try
    {
        ServicioOfertas.Validar(oferta, producto, otras);
        if (producto != null && ServicioOfertas.BajoCosto(oferta, producto) && !pedido.ConfirmaBajoCosto)
            return ($"El precio de oferta (${oferta.PrecioUnidad:0.##}) está debajo del costo (${producto.Costo:0.##}). ¿Guardar igual?", true);
        return (null, false);
    }
    catch (ErrorNegocio ex)
    {
        return (ex.Message, false);
    }
}

/// <summary>Productos por proveedor: los del catálogo (IdProveedor) más los vinculados, sin contar dos veces.</summary>
static async Task<Dictionary<int, int>> ProductosPorProveedor(AppDbContext db)
{
    var delCatalogo = await db.Productos.Where(p => p.IdProveedor > 0).Select(p => new { p.IdProveedor, IdProducto = p.Id }).ToListAsync();
    var vinculados = await db.ProductosProveedor.Select(v => new { v.IdProveedor, v.IdProducto }).ToListAsync();
    return delCatalogo.Concat(vinculados).Distinct()
        .GroupBy(x => x.IdProveedor).ToDictionary(g => g.Key, g => g.Count());
}

static async Task<string?> GuardarCombo(AppDbContext db, OfertaCombo combo, ComboPedido pedido)
{
    combo.Nombre = pedido.Nombre.Trim();
    combo.PrecioTotal = pedido.PrecioTotal;
    combo.FechaDesde = pedido.FechaDesde;
    combo.FechaHasta = pedido.SinFin ? DateOnly.MaxValue : pedido.FechaHasta;
    combo.Lineas.Clear();
    combo.Lineas.AddRange(pedido.Lineas.Select(l => new LineaOfertaCombo
    {
        IdLocal = combo.IdLocal,
        IdProducto = l.IdProducto,
        Cantidad = l.Cantidad
    }));
    var ids = combo.Lineas.Select(l => l.IdProducto).ToList();
    var productos = await db.Productos.AsNoTracking().Where(p => ids.Contains(p.Id)).ToListAsync();
    try
    {
        ServicioCombos.Validar(combo, productos);
        return null;
    }
    catch (ErrorNegocio ex)
    {
        return ex.Message;
    }
}

static async Task<object> VistaCierre(AppDbContext db, int idCierre, List<Caja> filas)
{
    var apertura = await db.AperturasCaja.AsNoTracking().FirstOrDefaultAsync(a => a.IdCierre == idCierre);
    var lineasApertura = apertura == null
        ? []
        : await db.FondosCajaLineas.AsNoTracking()
            .Where(f => f.IdAperturaCaja == apertura.Id)
            .OrderBy(f => f.Id)
            .Select(f => new { f.IdMetodoPago, f.DescripcionMetodoPago, f.Importe })
            .ToListAsync();
    var lineasCierre = await db.FondosCajaLineas.AsNoTracking()
        .Where(f => f.Tipo == ServicioFondoCaja.Cierre && f.IdCierre == idCierre)
        .OrderBy(f => f.Id)
        .Select(f => new { f.IdMetodoPago, f.DescripcionMetodoPago, f.Importe })
        .ToListAsync();
    return new
    {
        idCierre,
        nroCaja = filas[0].NroCaja,
        fecha = filas[0].Fecha,
        nombreCierre = filas[0].NombreCierre,
        tipoDesglose = filas[0].TipoDesglose,
        filas = filas.Select(c => new { c.MetodoPago, c.CantidadVentas, c.Total }),
        apertura = apertura == null ? null : new { apertura.Fecha, apertura.NombreUsuario, lineas = lineasApertura },
        fondoCierre = lineasCierre
    };
}

static object VistaMedio(MetodoPago medio) => new
{
    medio.Id,
    medio.Descripcion,
    medio.Activo,
    medio.Integracion,
    medio.DescuentoPorcentaje,
    medio.RecargoPorcentaje
};

static async Task<(List<PagoSolicitado> Pagos, Dictionary<int, MetodoPago> Medios)> CerrarTotal(
    AppDbContext db,
    ResultadoCobro resultado,
    IReadOnlyList<PagoPedido> pagos,
    string metodoPago)
{
    if (pagos.Count == 0)
    {
        var unico = await MetodoUnico(db, metodoPago, resultado.Total);
        var medio = await db.MetodosPago.FirstAsync(m => m.Id == unico[0].IdMetodoPago);
        ServicioDescuentoMedio.AplicarRecargo(resultado, [(medio.Id, medio.RecargoPorcentaje)]);
        ServicioDescuentoMedio.Aplicar(resultado, [(medio.Id, medio.DescuentoPorcentaje)]);
        return ([new PagoSolicitado(medio.Id, resultado.Total)], new Dictionary<int, MetodoPago> { [medio.Id] = medio });
    }

    var solicitados = pagos.Select(p => new PagoSolicitado(p.IdMetodoPago, p.Importe)).ToList();
    var ids = solicitados.Select(p => p.IdMetodoPago).Distinct().ToList();
    var medios = await db.MetodosPago.Where(m => ids.Contains(m.Id) && m.Activo).ToDictionaryAsync(m => m.Id);
    if (medios.Count != ids.Count)
        throw new ErrorNegocio("El medio de pago no existe o está inactivo.");
    ServicioDescuentoMedio.AplicarRecargo(resultado, solicitados.Select(p => (p.IdMetodoPago, medios[p.IdMetodoPago].RecargoPorcentaje)).ToList());
    ServicioDescuentoMedio.Aplicar(resultado, solicitados.Select(p => (p.IdMetodoPago, medios[p.IdMetodoPago].DescuentoPorcentaje)).ToList());
    ServicioPagos.Validar(resultado.Total, solicitados);
    return (solicitados, medios);
}

static async Task<List<PagoSolicitado>> MetodoUnico(AppDbContext db, string descripcion, decimal total)
{
    if (string.IsNullOrWhiteSpace(descripcion))
        throw new ErrorNegocio("Elegí un medio de pago.");
    var medio = await db.MetodosPago.FirstOrDefaultAsync(m => m.Activo && m.Descripcion == descripcion);
    if (medio == null)
        throw new ErrorNegocio("El medio de pago no existe o está inactivo.");
    return [new PagoSolicitado(medio.Id, total)];
}

static async Task<List<int>> LocalesAccesibles(AppDbContext db, SesionActual sesion)
{
    if (sesion.IdUsuario == null) return [];
    return await db.UsuarioLocales.Where(x => x.IdUsuario == sesion.IdUsuario).Select(x => x.IdLocal).ToListAsync();
}

static async Task<List<int>> LocalesDeLaCuenta(AppDbContext db, SesionActual sesion)
{
    if (sesion.IdUsuario == null) return [];
    var vinculos = await db.UsuarioLocales.AsNoTracking()
        .Select(x => new { x.IdUsuario, x.IdLocal })
        .ToListAsync();
    var usuarios = await db.Usuarios.AsNoTracking()
        .Select(u => new { u.Id, u.Rol })
        .ToListAsync();
    var ids = ServicioUsuarios.LocalesDeLaCuenta(
        sesion.IdUsuario.Value,
        sesion.Rol ?? "",
        vinculos.Select(v => (v.IdUsuario, v.IdLocal)),
        usuarios.Select(u => (u.Id, u.Rol))).ToList();
    return await db.Locales.AsNoTracking()
        .Where(l => ids.Contains(l.IdLocal) && l.Activo)
        .Select(l => l.IdLocal)
        .ToListAsync();
}

static async Task<bool> EstaEnLaCuenta(AppDbContext db, int idUsuario, IReadOnlyCollection<int> locales) =>
    await db.UsuarioLocales.AnyAsync(x => x.IdUsuario == idUsuario && locales.Contains(x.IdLocal));

static async Task<IResult> CambiarEstadoUsuario(int id, bool activo, AppDbContext db, SesionActual sesion)
{
    if (sesion.IdLocal == null) return Results.BadRequest("Elegí un local.");
    if (sesion.IdUsuario == id) return Results.BadRequest("No podés desactivar tu propio usuario.");
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    var locales = await LocalesDeLaCuenta(db, sesion);
    if (usuario == null || !await EstaEnLaCuenta(db, id, locales)) return Results.NotFound();
    if (!PuedeEditarUsuario(sesion.Rol, usuario.Rol, usuario.Rol)) return Results.Forbid();
    if (activo) usuario.Activo = true;
    else ServicioUsuarios.Desactivar(usuario);
    await db.SaveChangesAsync();
    return Results.Ok(new { usuario.Id, usuario.Activo });
}

static bool PuedeCrearUsuario(string? rol, string rolObjetivo) =>
    Permisos.PuedeAdministrarUsuarios(rol ?? "") &&
    Permisos.EsRolGestionable(rolObjetivo) &&
    (rolObjetivo != Roles.Socio || Permisos.PuedeAsignarSocio(rol ?? ""));

static bool PuedeEditarUsuario(string? rol, string rolActual, string rolNuevo) =>
    Permisos.PuedeAdministrarUsuarios(rol ?? "") &&
    Permisos.EsRolGestionable(rolActual) &&
    Permisos.EsRolGestionable(rolNuevo) &&
    (rolNuevo != Roles.Socio || Permisos.PuedeAsignarSocio(rol ?? "")) &&
    (rol != Roles.Socio || rolActual == Roles.Empleado);

static string? ValidarUsuarioPedido(UsuarioPedido pedido, bool requiereClave)
{
    if (string.IsNullOrWhiteSpace(pedido.Nombre) || string.IsNullOrWhiteSpace(pedido.NombreUsuario))
        return "Nombre y usuario son obligatorios.";
    if (!Permisos.EsRolGestionable(pedido.Rol))
        return "El rol no es válido.";
    if (pedido.IdsLocal.Distinct().Count() == 0)
        return "Asigná al menos un local.";
    if (requiereClave && string.IsNullOrWhiteSpace(pedido.Clave))
        return "La clave es obligatoria.";
    if (!string.IsNullOrWhiteSpace(pedido.Clave) && !ServicioRegistro.EsClaveValida(pedido.Clave))
        return ServicioRegistro.MensajeClaveInvalida;
    return null;
}

static void CargarEnvLocal()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir != null)
    {
        var archivo = Path.Combine(dir.FullName, ".env");
        if (File.Exists(archivo))
        {
            foreach (var linea in File.ReadAllLines(archivo))
            {
                var t = linea.Trim();
                if (t.Length == 0 || t.StartsWith('#') || !t.Contains('=')) continue;
                var i = t.IndexOf('=');
                var clave = t[..i].Trim();
                var valor = t[(i + 1)..].Trim();
                if (!string.IsNullOrEmpty(clave) && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(clave)))
                    Environment.SetEnvironmentVariable(clave, valor);
            }
            return;
        }
        dir = dir.Parent;
    }
}

