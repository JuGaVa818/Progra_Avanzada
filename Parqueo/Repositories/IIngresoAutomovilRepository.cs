namespace Parqueo.Repositories;

public interface IIngresoAutomovilRepository : IRepository<IngresoAutomovil>
{
    Task<IReadOnlyList<EstadisticaVehiculosPorHora>> ObtenerDesglosePorHoraAsync(
        int idParqueo,
        DateTime fecha,
        bool esIngreso,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EstadisticaPorHora>> ObtenerIngresosPorHoraAsync(
        int idParqueo,
        DateTime fecha,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EstadisticaPorHora>> ObtenerSalidasPorHoraAsync(
        int idParqueo,
        DateTime fecha,
        CancellationToken cancellationToken = default);

    Task<decimal?> ObtenerPrecioPorHoraPorParqueoAsync(
        int idParqueo,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IngresoAutomovilConsulta>> ListarPorTipoYFechasAsync(
        string tipo,
        DateTime desde,
        DateTime hasta,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IngresoAutomovilConsulta>> ListarPorProvinciaYFechasAsync(
        string provincia,
        DateTime desde,
        DateTime hasta,
        CancellationToken cancellationToken = default);
}
