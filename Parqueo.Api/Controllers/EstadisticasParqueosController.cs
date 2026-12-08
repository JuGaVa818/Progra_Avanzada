using Microsoft.AspNetCore.Mvc;
using Parqueo.Repositories;

namespace Parqueo.Api.Controllers;

[ApiController]
[Route("api/parqueos/{idParqueo:int}/estadisticas")]
public sealed class EstadisticasParqueosController(
    IParqueoRepository parqueos,
    IIngresoAutomovilRepository ingresos) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<EstadisticaParqueoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EstadisticaParqueoResponse>> ObtenerPorHoraAsync(
        int idParqueo,
        [FromQuery] DateOnly? fecha,
        [FromQuery] string? movimiento,
        CancellationToken cancellationToken)
    {
        if (idParqueo <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Identificador de parqueo inválido.",
                Detail = "El identificador debe ser un entero positivo."
            });
        }

        if (fecha is null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Fecha requerida.",
                Detail = "Indique la fecha con formato yyyy-MM-dd."
            });
        }

        var parqueo = await parqueos.ObtenerPorIdAsync(idParqueo, cancellationToken);
        if (parqueo is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Parqueo no encontrado.",
                Detail = $"No existe un parqueo con identificador {idParqueo}."
            });
        }

        var fechaConsulta = fecha.Value.ToDateTime(TimeOnly.MinValue);
        IReadOnlyList<EstadisticaPorHora> estadisticas;
        var tipoMovimiento = movimiento?.Trim().ToLowerInvariant();
        switch (tipoMovimiento)
        {
            case "ingresos":
                estadisticas = await ingresos.ObtenerIngresosPorHoraAsync(
                    idParqueo, fechaConsulta, cancellationToken);
                break;
            case "salidas":
                estadisticas = await ingresos.ObtenerSalidasPorHoraAsync(
                    idParqueo, fechaConsulta, cancellationToken);
                break;
            default:
                return BadRequest(new ProblemDetails
                {
                    Title = "Tipo de movimiento inválido.",
                    Detail = "Use movimiento=ingresos o movimiento=salidas."
                });
        }

        return Ok(new EstadisticaParqueoResponse(
            idParqueo, fecha.Value, tipoMovimiento, estadisticas));
    }

    [HttpGet("monitoreo")]
    [ProducesResponseType<MonitoreoParqueoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MonitoreoParqueoResponse>> ObtenerMonitoreoAsync(
        int idParqueo,
        [FromQuery] DateOnly? fecha,
        [FromQuery] string? movimiento,
        CancellationToken cancellationToken)
    {
        if (idParqueo <= 0 || fecha is null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Parámetros de consulta inválidos.",
                Detail = "Indique un parqueo positivo y una fecha con formato yyyy-MM-dd."
            });
        }

        var parqueo = await parqueos.ObtenerPorIdAsync(idParqueo, cancellationToken);
        if (parqueo is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Parqueo no encontrado.",
                Detail = $"No existe un parqueo con identificador {idParqueo}."
            });
        }

        var tipoMovimiento = movimiento?.Trim().ToLowerInvariant();
        if (tipoMovimiento is not ("ingresos" or "salidas"))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Tipo de movimiento inválido.",
                Detail = "Use movimiento=ingresos o movimiento=salidas."
            });
        }

        var estadisticas = await ingresos.ObtenerDesglosePorHoraAsync(
            idParqueo,
            fecha.Value.ToDateTime(TimeOnly.MinValue),
            tipoMovimiento == "ingresos",
            cancellationToken);

        return Ok(new MonitoreoParqueoResponse(
            idParqueo, fecha.Value, tipoMovimiento, estadisticas));
    }
}

public sealed record EstadisticaParqueoResponse(
    int IdParqueo,
    DateOnly Fecha,
    string Movimiento,
    IReadOnlyList<EstadisticaPorHora> Horas);

public sealed record MonitoreoParqueoResponse(
    int IdParqueo,
    DateOnly Fecha,
    string Movimiento,
    IReadOnlyList<EstadisticaVehiculosPorHora> Horas);
