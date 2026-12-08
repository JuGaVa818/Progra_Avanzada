using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace Parqueo.Mvc.Controllers;

[Route("monitoreo")]
public sealed class MonitoreoController(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<MonitoreoController> logger) : Controller
{
    [HttpGet("")]
    public IActionResult Index()
    {
        ViewData["HubUrl"] = configuration["ParqueoApi:HubUrl"]
            ?? throw new InvalidOperationException(
                "Configure ParqueoApi:HubUrl para conectar SignalR con la API.");
        return View();
    }

    [HttpGet("provincias")]
    public Task<IActionResult> ObtenerProvinciasAsync(
        CancellationToken cancellationToken) =>
        ReenviarJsonAsync("api/parqueos/provincias", cancellationToken);

    [HttpGet("parqueos")]
    public Task<IActionResult> ObtenerParqueosAsync(
        [FromQuery] string provincia,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(provincia))
        {
            return Task.FromResult<IActionResult>(BadRequest(new ProblemDetails
            {
                Title = "Provincia requerida.",
                Detail = "Seleccione una provincia."
            }));
        }

        var query = $"api/parqueos?provincia={Uri.EscapeDataString(provincia.Trim())}";
        return ReenviarJsonAsync(query, cancellationToken);
    }

    [HttpGet("datos")]
    public Task<IActionResult> ObtenerDatosAsync(
        [FromQuery] int idParqueo,
        [FromQuery] DateOnly fecha,
        [FromQuery] string movimiento,
        CancellationToken cancellationToken)
    {
        if (idParqueo <= 0 ||
            movimiento is not ("ingresos" or "salidas"))
        {
            return Task.FromResult<IActionResult>(BadRequest(new ProblemDetails
            {
                Title = "Filtros inválidos.",
                Detail = "Seleccione un parqueo y un movimiento válido."
            }));
        }

        var fechaTexto = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var ruta = $"api/parqueos/{idParqueo}/estadisticas/monitoreo" +
                   $"?fecha={fechaTexto}&movimiento={movimiento}";
        return ReenviarJsonAsync(ruta, cancellationToken);
    }

    [HttpGet("error")]
    public IActionResult Error() =>
        Problem("Ocurrió un error al mostrar el monitoreo de parqueos.");

    private async Task<IActionResult> ReenviarJsonAsync(
        string ruta,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClientFactory.CreateClient("ParqueoApi")
                .GetAsync(ruta, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Parqueo.Api respondió HTTP {StatusCode} para {Route}.",
                    (int)response.StatusCode, ruta);
                return StatusCode((int)response.StatusCode, new ProblemDetails
                {
                    Title = "No fue posible consultar el API de parqueos.",
                    Detail = $"El API respondió HTTP {(int)response.StatusCode}."
                });
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            return Content(json, "application/json");
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "No fue posible conectar con Parqueo.Api.");
            return StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails
            {
                Title = "API de parqueos no disponible.",
                Detail = "Verifique que Parqueo.Api esté iniciado y accesible."
            });
        }
    }
}
