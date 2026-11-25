namespace StockControl.Dominio;

public static class RedesProxy
{
    public static IReadOnlyList<string> Leer(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return [];

        var redes = texto.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (redes.Any(r => r is "0.0.0.0/0" or "::/0"))
            throw new InvalidOperationException("Proxy:Redes no puede ser toda la red.");

        foreach (var red in redes)
        {
            if (!System.Net.IPNetwork.TryParse(red, out _))
                throw new InvalidOperationException("Proxy:Redes tiene una red inválida.");
        }

        return redes;
    }
}
