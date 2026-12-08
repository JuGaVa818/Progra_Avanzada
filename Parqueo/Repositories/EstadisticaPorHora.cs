namespace Parqueo.Repositories;

public sealed record EstadisticaPorHora(int Hora, int Cantidad)
{
    public static IReadOnlyList<EstadisticaPorHora> CompletarHoras(
        IReadOnlyDictionary<int, int> conteos) =>
        Enumerable.Range(0, 24)
            .Select(hora => new EstadisticaPorHora(
                hora, conteos.TryGetValue(hora, out var cantidad) ? cantidad : 0))
            .ToArray();
}
