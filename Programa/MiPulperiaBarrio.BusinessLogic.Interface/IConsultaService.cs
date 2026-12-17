using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.BusinessLogic.Interface;

public interface IConsultaService
{
    Task<Resumen> ObtenerResumen(CancellationToken ct);
    Task<VistaInventario> Inventario(string? buscar, CancellationToken ct);
    Task<VistaReservas> Reservas(string? buscar, string? estado, CancellationToken ct);
    Task<VistaInventario?> ExistenciasDeProducto(long id, CancellationToken ct);
    Task<VistaReservas?> ReservasDeCliente(long id, CancellationToken ct);
}
