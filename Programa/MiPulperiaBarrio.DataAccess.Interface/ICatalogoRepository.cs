using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.DataAccess.Interface;

public interface ICatalogoRepository
{
    Task<IReadOnlyList<Registro>> Listar(Catalogo tipo, string buscar, string estado, CancellationToken ct);
    Task<Registro?> Buscar(Catalogo tipo, long id, CancellationToken ct);
    Task<bool> Guardar(Catalogo tipo, Registro registro, CancellationToken ct);
    Task<bool> CambiarEstado(Catalogo tipo, long id, bool activo, CancellationToken ct);
}

public sealed class RestriccionDeCatalogoException(string campo, string mensaje, Exception inner)
    : Exception(mensaje, inner)
{
    public string Campo { get; } = campo;
}
