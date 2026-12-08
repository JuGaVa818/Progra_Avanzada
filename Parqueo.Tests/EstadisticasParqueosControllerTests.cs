using Microsoft.AspNetCore.Mvc;
using Parqueo.Api.Controllers;
using Parqueo.Repositories;

namespace Parqueo.Tests;

public sealed class EstadisticasParqueosControllerTests
{
    [Theory]
    [InlineData("ingresos", true)]
    [InlineData("salidas", false)]
    public async Task EndpointUsesTheRequestedHourlyStatistic(
        string movimiento,
        bool consultarIngresos)
    {
        var repository = new EstadisticasRepositoryFake();
        var controller = new EstadisticasParqueosController(
            new ParqueoRepositoryFake(new Parqueo { Id = 1 }),
            repository);

        var response = await controller.ObtenerPorHoraAsync(
            1, new DateOnly(2026, 10, 1), movimiento, CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(response.Result);
        var payload = Assert.IsType<EstadisticaParqueoResponse>(result.Value);
        Assert.Equal(consultarIngresos, repository.UltimaConsultaFueIngreso);
        Assert.Equal(new DateOnly(2026, 10, 1), payload.Fecha);
        Assert.Equal(24, payload.Horas.Count);
    }

    [Fact]
    public async Task EndpointRejectsUnsupportedMovement()
    {
        var controller = new EstadisticasParqueosController(
            new ParqueoRepositoryFake(new Parqueo { Id = 1 }),
            new EstadisticasRepositoryFake());

        var response = await controller.ObtenerPorHoraAsync(
            1, new DateOnly(2026, 10, 1), "reservas", CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(response.Result);
    }

    [Fact]
    public async Task MonitoringEndpointReturnsGroupedHourlySeries()
    {
        var repository = new EstadisticasRepositoryFake();
        var controller = new EstadisticasParqueosController(
            new ParqueoRepositoryFake(new Parqueo { Id = 1 }),
            repository);

        var response = await controller.ObtenerMonitoreoAsync(
            1, new DateOnly(2026, 10, 1), "salidas", CancellationToken.None);

        var result = Assert.IsType<OkObjectResult>(response.Result);
        var payload = Assert.IsType<MonitoreoParqueoResponse>(result.Value);
        Assert.False(repository.UltimaConsultaDesgloseFueIngreso);
        Assert.Equal(24, payload.Horas.Count);
    }

    private sealed class EstadisticasRepositoryFake : IIngresoAutomovilRepository
    {
        public bool? UltimaConsultaFueIngreso { get; private set; }
        public bool? UltimaConsultaDesgloseFueIngreso { get; private set; }

        public Task<IReadOnlyList<EstadisticaVehiculosPorHora>> ObtenerDesglosePorHoraAsync(
            int idParqueo,
            DateTime fecha,
            bool esIngreso,
            CancellationToken cancellationToken = default) =>
            GuardarTipoConsulta(esIngreso);

        public Task<IReadOnlyList<EstadisticaPorHora>> ObtenerIngresosPorHoraAsync(
            int idParqueo,
            DateTime fecha,
            CancellationToken cancellationToken = default)
        {
            UltimaConsultaFueIngreso = true;
            return Task.FromResult(EstadisticaPorHora.CompletarHoras(
                new Dictionary<int, int>()));
        }

        public Task<IReadOnlyList<EstadisticaPorHora>> ObtenerSalidasPorHoraAsync(
            int idParqueo,
            DateTime fecha,
            CancellationToken cancellationToken = default)
        {
            UltimaConsultaFueIngreso = false;
            return Task.FromResult(EstadisticaPorHora.CompletarHoras(
                new Dictionary<int, int>()));
        }

        private Task<IReadOnlyList<EstadisticaVehiculosPorHora>> GuardarTipoConsulta(
            bool esIngreso)
        {
            UltimaConsultaDesgloseFueIngreso = esIngreso;
            return Task.FromResult(EstadisticaVehiculosPorHora.Completar([]));
        }

        public Task<decimal?> ObtenerPrecioPorHoraPorParqueoAsync(
            int idParqueo,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<decimal?>(null);

        public Task<IReadOnlyList<IngresoAutomovilConsulta>> ListarPorTipoYFechasAsync(
            string tipo,
            DateTime desde,
            DateTime hasta,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<IngresoAutomovilConsulta>>([]);

        public Task<IReadOnlyList<IngresoAutomovilConsulta>> ListarPorProvinciaYFechasAsync(
            string provincia,
            DateTime desde,
            DateTime hasta,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<IngresoAutomovilConsulta>>([]);

        public Task<IReadOnlyList<IngresoAutomovil>> ObtenerTodosAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<IngresoAutomovil>>([]);

        public Task<IngresoAutomovil?> ObtenerPorIdAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IngresoAutomovil?>(null);

        public Task CrearAsync(
            IngresoAutomovil entity,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<bool> ActualizarAsync(
            IngresoAutomovil entity,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task<bool> EliminarAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
    }

    private sealed class ParqueoRepositoryFake(Parqueo? parqueo) : IParqueoRepository
    {
        public Task<IReadOnlyList<Parqueo>> BuscarAsync(
            string? provincia,
            string? nombre,
            decimal? precioMinimo,
            decimal? precioMaximo,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Parqueo>>([]);

        public Task<IReadOnlyList<Parqueo>> ObtenerTodosAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Parqueo>>(
                parqueo is null ? [] : [parqueo]);

        public Task<Parqueo?> ObtenerPorIdAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(parqueo?.Id == id ? parqueo : null);

        public Task CrearAsync(
            Parqueo entity,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<bool> ActualizarAsync(
            Parqueo entity,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task<bool> EliminarAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
    }
}
