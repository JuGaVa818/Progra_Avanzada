using Microsoft.AspNetCore.SignalR;

namespace Parqueo.Api.Hubs;

public sealed class MonitoreoHub : Hub
{
    public Task UnirseAlParqueo(int idParqueo)
    {
        if (idParqueo <= 0)
        {
            throw new HubException("El identificador del parqueo debe ser positivo.");
        }

        return Groups.AddToGroupAsync(
            Context.ConnectionId, GrupoParqueo(idParqueo));
    }

    public Task SalirDelParqueo(int idParqueo) =>
        Groups.RemoveFromGroupAsync(
            Context.ConnectionId, GrupoParqueo(idParqueo));

    public static string GrupoParqueo(int idParqueo) =>
        $"parqueo-{idParqueo}";
}
