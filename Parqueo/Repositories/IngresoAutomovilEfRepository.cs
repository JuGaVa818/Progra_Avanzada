using Microsoft.EntityFrameworkCore;
using Parqueo.Data;

namespace Parqueo.Repositories;

public sealed class IngresoAutomovilEfRepository(ParqueoDbContext context)
    : EfRepositoryBase<IngresoAutomovil>(context), IIngresoAutomovilRepository
{
    public override async Task CrearAsync(
        IngresoAutomovil entity,
        CancellationToken cancellationToken = default)
    {
        await ValidarEntradaAsync(entity, cancellationToken);
        await using var transaction = await Context.Database.BeginTransactionAsync(cancellationToken);
        await Context.Database.ExecuteSqlRawAsync(
            "LOCK TABLE \"PRQ_Ingreso_Automoviles\" IN EXCLUSIVE MODE",
            cancellationToken);

        entity.Consecutivo = (await Context.IngresosAutomoviles
            .MaxAsync(item => (int?)item.Consecutivo, cancellationToken) ?? 0) + 1;
        await base.CrearAsync(entity, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public override async Task<bool> ActualizarAsync(
        IngresoAutomovil entity,
        CancellationToken cancellationToken = default)
    {
        await ValidarEntradaAsync(entity, cancellationToken);
        return await base.ActualizarAsync(entity, cancellationToken);
    }

    public override async Task<IReadOnlyList<IngresoAutomovil>> ObtenerTodosAsync(
        CancellationToken cancellationToken = default) =>
        await Context.IngresosAutomoviles.AsNoTracking()
            .Include(item => item.Automovil)
            .Include(item => item.Parqueo)
            .ToListAsync(cancellationToken);

    public override Task<IngresoAutomovil?> ObtenerPorIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        Context.IngresosAutomoviles
            .Include(item => item.Automovil)
            .Include(item => item.Parqueo)
            .FirstOrDefaultAsync(item => item.Consecutivo == id, cancellationToken);

    public Task<decimal?> ObtenerPrecioPorHoraPorParqueoAsync(
        int idParqueo,
        CancellationToken cancellationToken = default) =>
        Context.Parqueos.AsNoTracking()
            .Where(item => item.Id == idParqueo)
            .Select(item => (decimal?)item.PrecioPorHora)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<EstadisticaPorHora>> ObtenerIngresosPorHoraAsync(
        int idParqueo,
        DateTime fecha,
        CancellationToken cancellationToken = default)
    {
        ValidarParqueoYFecha(idParqueo, fecha);
        var inicio = fecha.Date;
        var fin = inicio.AddDays(1);
        var conteos = await Context.IngresosAutomoviles.AsNoTracking()
            .Where(item => item.IdParqueo == idParqueo &&
                           item.FechaHoraEntrada >= inicio &&
                           item.FechaHoraEntrada < fin)
            .GroupBy(item => item.FechaHoraEntrada.Hour)
            .Select(grupo => new { Hora = grupo.Key, Cantidad = grupo.Count() })
            .ToDictionaryAsync(item => item.Hora, item => item.Cantidad, cancellationToken);
        return EstadisticaPorHora.CompletarHoras(conteos);
    }

    public async Task<IReadOnlyList<EstadisticaPorHora>> ObtenerSalidasPorHoraAsync(
        int idParqueo,
        DateTime fecha,
        CancellationToken cancellationToken = default)
    {
        ValidarParqueoYFecha(idParqueo, fecha);
        var inicio = fecha.Date;
        var fin = inicio.AddDays(1);
        var conteos = await Context.IngresosAutomoviles.AsNoTracking()
            .Where(item => item.IdParqueo == idParqueo &&
                           item.FechaHoraSalida >= inicio &&
                           item.FechaHoraSalida < fin)
            .GroupBy(item => item.FechaHoraSalida!.Value.Hour)
            .Select(grupo => new { Hora = grupo.Key, Cantidad = grupo.Count() })
            .ToDictionaryAsync(item => item.Hora, item => item.Cantidad, cancellationToken);
        return EstadisticaPorHora.CompletarHoras(conteos);
    }

    public async Task<IReadOnlyList<EstadisticaVehiculosPorHora>> ObtenerDesglosePorHoraAsync(
        int idParqueo,
        DateTime fecha,
        bool esIngreso,
        CancellationToken cancellationToken = default)
    {
        ValidarParqueoYFecha(idParqueo, fecha);
        var inicio = fecha.Date;
        var fin = inicio.AddDays(1);

        List<ConteoTipoPorHora> conteos;
        if (esIngreso)
        {
            conteos = await Context.IngresosAutomoviles.AsNoTracking()
                .Where(item => item.IdParqueo == idParqueo &&
                               item.FechaHoraEntrada >= inicio &&
                               item.FechaHoraEntrada < fin)
                .GroupBy(item => new
                {
                    Hora = item.FechaHoraEntrada.Hour,
                    Tipo = item.Automovil!.Tipo
                })
                .Select(grupo => new ConteoTipoPorHora(
                    grupo.Key.Hora, grupo.Key.Tipo, grupo.Count()))
                .ToListAsync(cancellationToken);
        }
        else
        {
            conteos = await Context.IngresosAutomoviles.AsNoTracking()
                .Where(item => item.IdParqueo == idParqueo &&
                               item.FechaHoraSalida >= inicio &&
                               item.FechaHoraSalida < fin)
                .GroupBy(item => new
                {
                    Hora = item.FechaHoraSalida!.Value.Hour,
                    Tipo = item.Automovil!.Tipo
                })
                .Select(grupo => new ConteoTipoPorHora(
                    grupo.Key.Hora, grupo.Key.Tipo, grupo.Count()))
                .ToListAsync(cancellationToken);
        }

        return EstadisticaVehiculosPorHora.Completar(conteos);
    }

    public async Task<IReadOnlyList<IngresoAutomovilConsulta>> ListarPorTipoYFechasAsync(
        string tipo,
        DateTime desde,
        DateTime hasta,
        CancellationToken cancellationToken = default)
    {
        ValidarIntervalo(desde, hasta);
        var pattern = AutomovilEfRepository.LikePattern(tipo);
        var records = await BaseQuery(desde, hasta)
            .Where(item => EF.Functions.ILike(item.Automovil!.Tipo, pattern, "!"))
            .OrderBy(item => item.FechaHoraEntrada)
            .ToListAsync(cancellationToken);
        return await MapearAsync(records, cancellationToken);
    }

    public async Task<IReadOnlyList<IngresoAutomovilConsulta>> ListarPorProvinciaYFechasAsync(
        string provincia,
        DateTime desde,
        DateTime hasta,
        CancellationToken cancellationToken = default)
    {
        ValidarIntervalo(desde, hasta);
        var pattern = AutomovilEfRepository.LikePattern(provincia);
        var records = await BaseQuery(desde, hasta)
            .Where(item => EF.Functions.ILike(item.Parqueo!.NombreProvincia, pattern, "!"))
            .OrderBy(item => item.FechaHoraEntrada)
            .ToListAsync(cancellationToken);
        return await MapearAsync(records, cancellationToken);
    }

    private IQueryable<IngresoAutomovil> BaseQuery(DateTime desde, DateTime hasta) =>
        Context.IngresosAutomoviles.AsNoTracking()
            .Include(item => item.Automovil)
            .Include(item => item.Parqueo)
            .Where(item => item.FechaHoraEntrada >= desde && item.FechaHoraEntrada <= hasta);

    private async Task<IReadOnlyList<IngresoAutomovilConsulta>> MapearAsync(
        IReadOnlyList<IngresoAutomovil> records,
        CancellationToken cancellationToken)
    {
        var precios = new Dictionary<int, decimal?>();
        foreach (var idParqueo in records.Select(item => item.IdParqueo).Distinct())
        {
            precios[idParqueo] = await ObtenerPrecioPorHoraPorParqueoAsync(
                idParqueo, cancellationToken);
        }

        return records.Select(item => new IngresoAutomovilConsulta(
            item.Consecutivo,
            item.Automovil ?? throw new InvalidOperationException(
                $"El ingreso {item.Consecutivo} no tiene automóvil relacionado."),
            item.FechaHoraEntrada,
            item.FechaHoraSalida,
            precios[item.IdParqueo])).ToArray();
    }

    private static void ValidarIntervalo(DateTime desde, DateTime hasta)
    {
        if (desde > hasta)
        {
            throw new ArgumentException("La fecha inicial no puede ser posterior a la final.");
        }
    }

    private static void ValidarParqueoYFecha(int idParqueo, DateTime fecha)
    {
        if (idParqueo <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(idParqueo), "El parqueo debe ser un identificador positivo.");
        }

        if (fecha.Date == DateTime.MaxValue.Date)
        {
            throw new ArgumentOutOfRangeException(
                nameof(fecha), "La fecha indicada no tiene un día siguiente válido.");
        }
    }

    private async Task ValidarEntradaAsync(
        IngresoAutomovil entity,
        CancellationToken cancellationToken)
    {
        if (entity.FechaHoraSalida is { } salida && salida < entity.FechaHoraEntrada)
        {
            throw new ArgumentException("La salida no puede ser anterior a la entrada.");
        }

        if (!await Context.Automoviles.AnyAsync(
                item => item.Id == entity.IdAutomovil, cancellationToken))
        {
            throw new ArgumentException(
                $"No existe el automóvil {entity.IdAutomovil}.");
        }

        if (!await Context.Parqueos.AnyAsync(
                item => item.Id == entity.IdParqueo, cancellationToken))
        {
            throw new ArgumentException(
                $"No existe el parqueo {entity.IdParqueo}.");
        }
    }
}
