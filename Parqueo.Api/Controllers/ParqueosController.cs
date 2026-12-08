using Microsoft.AspNetCore.Mvc;
using Parqueo.Repositories;

namespace Parqueo.Api.Controllers;

[ApiController]
[Route("api/parqueos")]
public sealed class ParqueosController(IParqueoRepository parqueos) : ControllerBase
{
    [HttpGet("provincias")]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<string>>> ObtenerProvinciasAsync(
        CancellationToken cancellationToken)
    {
        var lista = await parqueos.ObtenerTodosAsync(cancellationToken);
        return Ok(lista.Select(item => item.NombreProvincia)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item)
            .ToArray());
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<Parqueo>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<Parqueo>>> ObtenerPorProvinciaAsync(
        [FromQuery] string provincia,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(provincia))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Provincia requerida.",
                Detail = "Seleccione una provincia para listar sus parqueos."
            });
        }

        var lista = await parqueos.ObtenerTodosAsync(cancellationToken);
        return Ok(lista.Where(item => string.Equals(
                item.NombreProvincia, provincia.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => item.Nombre)
            .ToArray());
    }
}
