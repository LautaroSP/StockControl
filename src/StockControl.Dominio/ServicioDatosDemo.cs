using System.Security.Cryptography;
using System.Text;

namespace StockControl.Dominio;

public sealed class ProductoDemo
{
    public required Producto Producto { get; init; }
    public List<TalleProducto> Talles { get; init; } = [];
    public string? ArchivoImagen { get; init; }
}

public sealed class PedidoDemo
{
    public required PedidoTienda Pedido { get; init; }
    public required string CodigoProducto { get; init; }
}

public sealed class VentaDemo
{
    public required InformeVenta Venta { get; init; }
    public required string CodigoProducto { get; init; }
    public int? Cierre { get; init; }
}

/// <summary>Receta del local de ejemplo. Las fechas salen del día del ingreso.</summary>
public static class ServicioDatosDemo
{
    public const string ArchivoImagen = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.webp";
    public const string ArchivoLogo = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb.webp";
    public const string ArchivoBanner = "cccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccc.webp";

    public static (Usuario Dueno, Local Local) ArmarCuenta(DateTimeOffset ahora, string sufijo)
    {
        var dueno = new Usuario
        {
            Nombre = "Demo",
            NombreUsuario = ServicioDemo.NombreUsuario(sufijo),
            Email = "",
            Rol = Roles.Dueno,
            Activo = true
        };
        ServicioTerminos.Marcar(dueno, ahora);
        var local = new Local
        {
            Nombre = "Kiosco de ejemplo",
            Direccion = "Av. Corrientes 1234, CABA",
            Horario = "Lun a sáb 8 a 21",
            WhatsApp = "1112345678",
            Latitud = -34.603700m,
            Longitud = -58.381600m,
            EstadoTienda = ServicioTienda.Activa,
            LogoTienda = ArchivoLogo,
            BannerTienda = ArchivoBanner,
            VersionTerminosTienda = ServicioTerminos.Version,
            AceptoTerminosTiendaEn = ahora
        };
        return (dueno, local);
    }

    public static List<Categoria> Categorias() =>
    [
        new() { Nombre = "Bebidas" },
        new() { Nombre = "Almacén" },
        new() { Nombre = "Lácteos" },
        new() { Nombre = "Limpieza" },
        new() { Nombre = "Indumentaria" },
        new() { Nombre = "Fiambres" }
    ];

    public static List<ProductoDemo> Productos(DateTimeOffset ahora)
    {
        var lista = new List<ProductoDemo>();
        void Comun(string codigo, string nombre, decimal stock, decimal costo, decimal precio, int categoria, bool publicado = true, bool destacado = false, decimal kilo = 0)
        {
            lista.Add(new ProductoDemo
            {
                Producto = new Producto
                {
                    Codigo = codigo,
                    Nombre = nombre,
                    Cantidad = stock,
                    Costo = costo,
                    Precio = precio,
                    PrecioPorKilo = kilo,
                    Publicado = publicado,
                    Destacado = destacado,
                    FechaModificacion = ahora,
                    UsuarioModificacion = "demo"
                },
                ArchivoImagen = publicado ? ArchivoImagen : null
            });
            _ = categoria;
        }

        Comun("7790001000011", "Agua 500 ml", 40, 400, 800, 0, destacado: true);
        Comun("7790001000028", "Gaseosa 1.5 l", 24, 900, 1800, 0, destacado: true);
        Comun("7790001000035", "Jugo 1 l", 18, 700, 1400, 0);
        Comun("7790001000042", "Cerveza 473 ml", 36, 800, 1600, 0);
        Comun("7790001000059", "Soda 2 l", 20, 500, 1000, 0);
        Comun("7790001000066", "Yerba 1 kg", 15, 2200, 3500, 1, destacado: true);
        Comun("7790001000073", "Azúcar 1 kg", 22, 800, 1400, 1);
        Comun("7790001000080", "Fideos 500 g", 30, 600, 1100, 1);
        Comun("7790001000097", "Arroz 1 kg", 16, 900, 1600, 1);
        Comun("7790001000103", "Aceite 900 ml", 12, 1800, 2900, 1);
        Comun("7790001000110", "Harina 1 kg", 14, 500, 900, 1);
        Comun("7790001000127", "Puré de tomate", 28, 400, 750, 1);
        Comun("7790001000134", "Galletitas", 3, 500, 950, 1);
        Comun("7790001000141", "Leche 1 l", 20, 700, 1300, 2, destacado: true);
        Comun("7790001000158", "Yogur", 10, 450, 850, 2);
        Comun("7790001000165", "Queso cremoso", 8, 2500, 4200, 2, kilo: 8500);
        Comun("7790001000172", "Manteca 200 g", 9, 900, 1600, 2);
        Comun("7790001000189", "Lavandina 1 l", 11, 600, 1100, 3);
        Comun("7790001000196", "Detergente", 13, 700, 1300, 3);
        Comun("7790001000202", "Jabón en polvo", 7, 1500, 2600, 3);
        Comun("7790001000219", "Papel higiénico", 18, 800, 1500, 3);
        Comun("7790001000226", "Trapo de piso", 6, 400, 800, 3);
        Comun("7790001000233", "Jamón cocido", 5, 4000, 0, 5, publicado: false, kilo: 12000);
        Comun("7790001000240", "Salame", 4, 5000, 0, 5, publicado: false, kilo: 14000);
        Comun("7790001000257", "Alfajor", 40, 350, 700, 1);
        Comun("7790001000264", "Chocolate", 16, 800, 1500, 1);
        Comun("7790001000271", "Caramelos", 2, 200, 450, 1);
        Comun("7790001000288", "Café 250 g", 9, 1800, 3200, 1);
        Comun("7790001000295", "Té caja", 12, 600, 1100, 1);

        lista.Add(new ProductoDemo
        {
            Producto = new Producto
            {
                Codigo = "SECTOR-1",
                Nombre = "Fiambre por peso",
                Cantidad = 0,
                Costo = 3000,
                Precio = 0,
                ProductoSector = true,
                FechaModificacion = ahora,
                UsuarioModificacion = "demo"
            }
        });

        var remera = new Producto
        {
            Codigo = "REMERA-1",
            Nombre = "Remera lisa",
            Cantidad = 9,
            Costo = 4000,
            Precio = 9000,
            EsIndumentaria = true,
            TipoTalle = ServicioTalles.Ropa,
            Publicado = true,
            FechaModificacion = ahora,
            UsuarioModificacion = "demo"
        };
        lista.Add(new ProductoDemo
        {
            Producto = remera,
            ArchivoImagen = ArchivoImagen,
            Talles =
            [
                new() { Talle = "S", Orden = 1, Cantidad = 3, Codigo = "REMERA-S" },
                new() { Talle = "M", Orden = 2, Cantidad = 3, Codigo = "REMERA-M" },
                new() { Talle = "L", Orden = 3, Cantidad = 3, Codigo = "REMERA-L" }
            ]
        });

        return lista;
    }

    public static int CategoriaDe(string codigo) => codigo switch
    {
        "7790001000011" or "7790001000028" or "7790001000035" or "7790001000042" or "7790001000059" => 0,
        "7790001000141" or "7790001000158" or "7790001000165" or "7790001000172" => 2,
        "7790001000189" or "7790001000196" or "7790001000202" or "7790001000219" or "7790001000226" => 3,
        "REMERA-1" => 4,
        "7790001000233" or "7790001000240" or "SECTOR-1" => 5,
        _ => 1
    };

    public static List<(string Codigo, Oferta Oferta)> Ofertas(DateTimeOffset ahora)
    {
        var hoy = DiaArgentina.Hoy(ahora);
        return
        [
            ("7790001000011", new Oferta
            {
                Tipo = TipoOferta.Descuento,
                Porcentaje = 15,
                FechaDesde = hoy.AddDays(-15),
                FechaHasta = hoy.AddDays(15),
                EnTienda = true,
                AnulaConAlCosto = true
            }),
            ("7790001000257", new Oferta
            {
                Tipo = TipoOferta.LlevaPaga,
                Lleva = 3,
                Paga = 2,
                FechaDesde = hoy.AddDays(-15),
                FechaHasta = hoy.AddDays(15),
                EnTienda = true,
                AnulaConAlCosto = true
            })
        ];
    }

    public static List<PedidoDemo> Pedidos(DateTimeOffset ahora)
    {
        var estados = new[]
        {
            ServicioPedidosTienda.Nuevo,
            ServicioPedidosTienda.Preparando,
            ServicioPedidosTienda.Listo,
            ServicioPedidosTienda.Entregado,
            ServicioPedidosTienda.Cancelado
        };
        var lista = new List<PedidoDemo>();
        for (var i = 0; i < estados.Length; i++)
        {
            var creado = ahora.AddHours(-(estados.Length - i));
            var pedido = new PedidoTienda
            {
                Numero = i + 1,
                HashCodigo = Hash("demo-pedido-" + (i + 1)),
                Estado = estados[i],
                Nombre = "Cliente " + (i + 1),
                Telefono = "1112345678",
                Email = "",
                Subtotal = 800,
                Total = 800,
                MedioPago = ServicioPagoPedidoTienda.Coordinar,
                EstadoPago = ServicioPagoPedidoTienda.SinPago,
                Creado = creado,
                Entregado = estados[i] == ServicioPedidosTienda.Entregado ? creado.AddMinutes(40) : null,
                Cancelado = estados[i] == ServicioPedidosTienda.Cancelado ? creado.AddMinutes(20) : null
            };
            lista.Add(new PedidoDemo { Pedido = pedido, CodigoProducto = "7790001000011" });
        }
        return lista;
    }

    public static List<VentaDemo> Ventas(DateTimeOffset ahora)
    {
        var hoy = DiaArgentina.Hoy(ahora);
        var medios = new[] { "Efectivo", "Mercado Pago", "Transferencia" };
        var lista = new List<VentaDemo>();
        for (var dia = 29; dia >= 0; dia--)
        {
            var fecha = DiaArgentina.Rango(hoy.AddDays(-dia)).desde.AddHours(11);
            var medio = medios[dia % medios.Length];
            var precio = 800m + dia;
            var venta = new InformeVenta
            {
                Fecha = fecha,
                Total = precio,
                Subtotal = precio,
                MetodoPago = medio,
                NroCaja = 1,
                DetalleAdjunto = true
            };
            lista.Add(new VentaDemo
            {
                Venta = venta,
                CodigoProducto = "7790001000011",
                Cierre = dia is 1 or 2 ? dia : null
            });
        }
        return lista;
    }

    public static string Hash(string valor) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(valor)));
}
