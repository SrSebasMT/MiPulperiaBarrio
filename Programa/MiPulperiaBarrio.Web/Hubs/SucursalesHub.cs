using Microsoft.AspNetCore.SignalR;
using MiPulperiaBarrio.BusinessLogic.Interface;

namespace MiPulperiaBarrio.Hubs;

public sealed class SucursalesHub(ICircuitosSucursales circuitos) : Hub
{
    public object ObtenerEstado()
    {
        var noDisponibles = circuitos.NoDisponibles();
        return new
        {
            noDisponibles = noDisponibles.Select(id => id.ToString()).ToArray(),
            pausadas = noDisponibles.Where(circuitos.Pausada).Select(id => id.ToString()).ToArray()
        };
    }
}
