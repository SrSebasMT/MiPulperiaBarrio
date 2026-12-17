using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.DataAccess.Interface;

public interface IConsultaRepository
{
    Task<Resumen> ObtenerResumen(CancellationToken ct);
    Task<IReadOnlyList<FilaInventario>> Inventario(string buscar, int? limite, CancellationToken ct, long? productoId = null);
    Task<IReadOnlyList<FilaReserva>> Reservas(string buscar, string estado, CancellationToken ct, long? clienteId = null);
}
