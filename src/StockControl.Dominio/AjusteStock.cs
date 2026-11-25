namespace StockControl.Dominio;

public static class AjusteStock
{
    public static decimal ARestar(decimal cantidadLeida, decimal cantidadEnMemoria)
    {
        var vendido = cantidadLeida - cantidadEnMemoria;
        return vendido < 0 ? 0 : vendido;
    }

    public static decimal Queda(decimal cantidadEnBase, decimal aRestar)
    {
        var queda = cantidadEnBase - aRestar;
        return queda < 0 ? 0 : queda;
    }
}
