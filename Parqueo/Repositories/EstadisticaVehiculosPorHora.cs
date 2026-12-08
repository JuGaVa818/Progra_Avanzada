namespace Parqueo.Repositories;

public sealed record EstadisticaVehiculosPorHora(
    int Hora,
    int Total,
    int Sedan,
    int CuatroPorCuatro,
    int Otros)
{
    public static IReadOnlyList<EstadisticaVehiculosPorHora> Completar(
        IEnumerable<ConteoTipoPorHora> conteos)
    {
        var porHora = Enumerable.Range(0, 24)
            .ToDictionary(hora => hora, _ => new ConteoAcumulado());

        foreach (var conteo in conteos)
        {
            if (!porHora.TryGetValue(conteo.Hora, out var acumulado))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(conteos), "La hora debe estar entre 0 y 23.");
            }

            acumulado.Total += conteo.Cantidad;
            switch (NormalizarTipo(conteo.Tipo))
            {
                case "sedan":
                    acumulado.Sedan += conteo.Cantidad;
                    break;
                case "4x4":
                    acumulado.CuatroPorCuatro += conteo.Cantidad;
                    break;
                default:
                    acumulado.Otros += conteo.Cantidad;
                    break;
            }
        }

        return porHora.Select(item => new EstadisticaVehiculosPorHora(
            item.Key,
            item.Value.Total,
            item.Value.Sedan,
            item.Value.CuatroPorCuatro,
            item.Value.Otros)).ToArray();
    }

    private static string NormalizarTipo(string tipo) =>
        tipo.Trim().ToLowerInvariant().Replace("á", "a", StringComparison.Ordinal);

    private sealed class ConteoAcumulado
    {
        public int Total { get; set; }
        public int Sedan { get; set; }
        public int CuatroPorCuatro { get; set; }
        public int Otros { get; set; }
    }
}

public sealed record ConteoTipoPorHora(int Hora, string Tipo, int Cantidad);
