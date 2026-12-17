using MiPulperiaBarrio.BusinessLogic.Interface;
using MiPulperiaBarrio.DataAccess.Interface;
using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.BusinessLogic;

public sealed class ConsultaService(IConsultaRepository datos, ICatalogoRepository catalogos) : IConsultaService
{
    public Task<Resumen> ObtenerResumen(CancellationToken ct) => datos.ObtenerResumen(ct);

    public async Task<VistaInventario> Inventario(string? buscar, CancellationToken ct)
    {
        buscar = buscar?.Trim() ?? "";
        return new(buscar, await datos.Inventario(buscar, null, ct));
    }

    public async Task<VistaReservas> Reservas(string? buscar, string? estado, CancellationToken ct)
    {
        buscar = buscar?.Trim() ?? "";
        estado = estado is "RESERVADO" or "COMPRADO" or "CANCELADO" ? estado : "";
        return new(buscar, estado, await datos.Reservas(buscar, estado, ct));
    }

    public async Task<VistaInventario?> ExistenciasDeProducto(long id, CancellationToken ct)
    {
        var producto = await catalogos.Buscar(Catalogo.Productos, id, ct);
        return producto is null ? null : new("", await datos.Inventario("", null, ct, id), producto);
    }

    public async Task<VistaReservas?> ReservasDeCliente(long id, CancellationToken ct)
    {
        var cliente = await catalogos.Buscar(Catalogo.Clientes, id, ct);
        return cliente is null ? null : new("", "", await datos.Reservas("", "", ct, id), cliente);
    }
}
