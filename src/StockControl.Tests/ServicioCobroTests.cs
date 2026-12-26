using StockControl.Dominio;

namespace StockControl.Tests;

public class ServicioCobroTests
{
    private static Producto Comun(int id = 1, decimal stock = 10, decimal precio = 1500, decimal costo = 1000) =>
        new()
        {
            Id = id,
            IdLocal = 1,
            Codigo = "779",
            Nombre = "Coca",
            Cantidad = stock,
            Precio = precio,
            Costo = costo
        };

    [Fact]
    public void Cobrar_descuenta_stock_del_producto_comun()
    {
        var prod = Comun();
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items = [new ItemCarrito { IdProducto = 1, Codigo = "779", Nombre = "Coca", Cantidad = 2, PrecioUnitario = 1500 }],
            MetodoPago = "Efectivo"
        });

        Assert.Equal(8, prod.Cantidad);
        Assert.Equal(3000, r.Total);
    }

    [Fact]
    public void Sector_no_mueve_stock()
    {
        var prod = Comun();
        prod.ProductoSector = true;
        prod.Codigo = "SEC-1";
        ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items = [new ItemCarrito { IdProducto = 1, Codigo = "SEC-1", Nombre = "Fiambre", Cantidad = 1, PrecioUnitario = 800 }],
            MetodoPago = "Efectivo"
        });
        Assert.Equal(10, prod.Cantidad);
    }

    [Fact]
    public void Sector_con_cantidad_distinta_de_1_queda_en_1()
    {
        var prod = Comun();
        prod.ProductoSector = true;
        prod.Codigo = "SEC-1";
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items = [new ItemCarrito { IdProducto = 1, Codigo = "SEC-1", Nombre = "Fiambre", Cantidad = 3, PrecioUnitario = 800 }],
            MetodoPago = "Efectivo"
        });
        Assert.Equal(1, r.Lineas[0].Cantidad);
        Assert.Equal(800, r.Total);
        Assert.Equal(10, prod.Cantidad);
    }

    [Fact]
    public void Sector_por_kilo_conserva_el_peso()
    {
        var prod = Comun();
        prod.ProductoSector = true;
        prod.Codigo = "SEC-1";
        prod.PrecioPorKilo = 3500;
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items =
            [
                new ItemCarrito
                {
                    IdProducto = 1,
                    Codigo = "SEC-1",
                    Nombre = "Fiambre",
                    Cantidad = 0.350m,
                    PrecioUnitario = 3500,
                    PorKilo = true
                }
            ],
            MetodoPago = "Efectivo"
        });
        Assert.Equal(0.350m, r.Lineas[0].Cantidad);
        Assert.Equal(1225m, r.Total);
        Assert.Equal(10, prod.Cantidad);
    }

    [Fact]
    public void Sector_con_PorKilo_sin_precio_por_kilo_queda_en_1()
    {
        var prod = Comun();
        prod.ProductoSector = true;
        prod.Codigo = "SEC-1";
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items =
            [
                new ItemCarrito
                {
                    IdProducto = 1,
                    Codigo = "SEC-1",
                    Nombre = "Fiambre",
                    Cantidad = 0.350m,
                    PrecioUnitario = 800,
                    PorKilo = true
                }
            ],
            MetodoPago = "Efectivo"
        });
        Assert.Equal(1, r.Lineas[0].Cantidad);
        Assert.Equal(800, r.Total);
    }

    [Fact]
    public void Dos_lineas_del_mismo_sector_se_cobran_aparte()
    {
        var prod = Comun();
        prod.ProductoSector = true;
        prod.Codigo = "SEC-1";
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items =
            [
                new ItemCarrito { IdProducto = 1, Codigo = "SEC-1", Nombre = "Fiambre", Cantidad = 1, PrecioUnitario = 800 },
                new ItemCarrito { IdProducto = 1, Codigo = "SEC-1", Nombre = "Fiambre", Cantidad = 1, PrecioUnitario = 500 }
            ],
            MetodoPago = "Efectivo"
        });
        Assert.Equal(2, r.Lineas.Count);
        Assert.Equal(1, r.Lineas[0].Cantidad);
        Assert.Equal(1, r.Lineas[1].Cantidad);
        Assert.Equal(1300, r.Total);
        Assert.Equal(10, prod.Cantidad);
    }

    [Fact]
    public void Por_kilo_usa_el_precio_cargado_y_descuenta_stock_del_comun()
    {
        var prod = Comun(precio: 1500, costo: 1000);
        prod.PrecioPorKilo = 3500;
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items =
            [
                new ItemCarrito
                {
                    IdProducto = 1,
                    Codigo = "779",
                    Nombre = "Coca",
                    Cantidad = 0.350m,
                    PrecioUnitario = 3500,
                    PorKilo = true
                }
            ],
            DescuentoPorcentaje = 50,
            MetodoPago = "Efectivo"
        });

        Assert.Equal(9.650m, prod.Cantidad);
        Assert.Equal(1225m, r.Total);
    }

    [Fact]
    public void Generico_no_mueve_stock()
    {
        var prod = Comun();
        ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items =
            [
                new ItemCarrito
                {
                    IdProducto = 0,
                    Codigo = "GENERIC-abc",
                    Nombre = "Suelto",
                    Cantidad = 1,
                    PrecioUnitario = 100
                }
            ],
            MetodoPago = "Efectivo"
        });
        Assert.Equal(10, prod.Cantidad);
    }

    [Fact]
    public void Stock_rigido_bloquea_si_no_alcanza()
    {
        var prod = Comun(stock: 1);
        Assert.Throws<ErrorNegocio>(() => ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items = [new ItemCarrito { IdProducto = 1, Codigo = "779", Nombre = "Coca", Cantidad = 2, PrecioUnitario = 1500 }],
            StockRigido = true,
            MetodoPago = "Efectivo"
        }));
        Assert.Equal(1, prod.Cantidad);
    }

    [Fact]
    public void Descuento_sobre_margen()
    {
        var prod = Comun(precio: 1500, costo: 1000);
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items = [new ItemCarrito { IdProducto = 1, Codigo = "779", Nombre = "Coca", Cantidad = 1, PrecioUnitario = 1500 }],
            DescuentoPorcentaje = 50,
            MetodoPago = "Efectivo"
        });
        Assert.Equal(1250, r.Total);
    }

    [Fact]
    public void Cobrar_al_costo_usa_el_costo()
    {
        var prod = Comun(precio: 1500, costo: 1000);
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items = [new ItemCarrito { IdProducto = 1, Codigo = "779", Nombre = "Coca", Cantidad = 2, PrecioUnitario = 1500 }],
            CobrarAlCosto = true,
            MetodoPago = "Efectivo"
        });
        Assert.Equal(2000, r.Total);
    }

    [Fact]
    public void Cobrar_al_costo_ignora_descuento()
    {
        var prod = Comun(precio: 1500, costo: 1000);
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items = [new ItemCarrito { IdProducto = 1, Codigo = "779", Nombre = "Coca", Cantidad = 1, PrecioUnitario = 1500 }],
            CobrarAlCosto = true,
            DescuentoPorcentaje = 50,
            MetodoPago = "Efectivo"
        });
        Assert.Equal(1000, r.Total);
    }

    [Fact]
    public void Descuento_no_aplica_a_sector()
    {
        var prod = Comun(precio: 1500, costo: 1000);
        prod.ProductoSector = true;
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [prod],
            Items = [new ItemCarrito { IdProducto = 1, Codigo = "SEC-1", Nombre = "Fiambre", Cantidad = 1, PrecioUnitario = 800 }],
            DescuentoPorcentaje = 50,
            MetodoPago = "Efectivo"
        });
        Assert.Equal(800, r.Total);
    }

    [Fact]
    public void Cobrar_rechaza_cantidad_negativa_si_no_esta_habilitada()
    {
        var agua = Comun(precio: 1100, stock: 5);
        Assert.Throws<ErrorNegocio>(() => ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [agua],
            Items = [new ItemCarrito { IdProducto = 1, Codigo = "779", Nombre = "Agua", Cantidad = -1, PrecioUnitario = 1100 }],
            MetodoPago = "Efectivo"
        }));
        Assert.Equal(5, agua.Cantidad);
    }

    [Fact]
    public void Cobrar_devolucion_suma_stock_y_descuenta_del_total()
    {
        var agua = Comun(precio: 1100, stock: 5);
        var gaseosa = new Producto { Id = 2, Codigo = "780", Nombre = "Gaseosa", Precio = 1500, Costo = 900, Cantidad = 10 };
        var r = ServicioCobro.Cobrar(new PedidoCobro
        {
            ProductosDelLocal = [agua, gaseosa],
            Items =
            [
                new ItemCarrito { IdProducto = 1, Codigo = "779", Nombre = "Agua", Cantidad = -1, PrecioUnitario = 1100 },
                new ItemCarrito { IdProducto = 2, Codigo = "780", Nombre = "Gaseosa", Cantidad = 1, PrecioUnitario = 1500 }
            ],
            PermitirCantidadesNegativas = true,
            StockRigido = true,
            MetodoPago = "Efectivo"
        });
        Assert.Equal(6, agua.Cantidad);
        Assert.Equal(9, gaseosa.Cantidad);
        Assert.Equal(-1100, r.Lineas[0].SubTotal);
        Assert.Equal(400, r.Total);
    }

    [Fact]
    public void Validar_pagos_permite_importe_negativo_o_cero_en_devolucion()
    {
        ServicioPagos.Validar(-1100, [new PagoSolicitado(1, -1100)]);
        ServicioPagos.Validar(0, [new PagoSolicitado(1, 0)]);
        Assert.Throws<ErrorNegocio>(() => ServicioPagos.Validar(-1100, [new PagoSolicitado(1, -500), new PagoSolicitado(2, -600)]));
    }
}
