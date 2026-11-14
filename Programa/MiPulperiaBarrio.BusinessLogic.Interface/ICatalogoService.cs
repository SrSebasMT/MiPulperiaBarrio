using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.BusinessLogic.Interface;

public interface ICatalogoService
{
    Task<ListaCatalogo> Listar(Catalogo tipo, string? buscar, string? estado, CancellationToken ct);
    Task<Registro?> Buscar(Catalogo tipo, long id, CancellationToken ct);
    Task<bool> Guardar(Catalogo tipo, long id, Registro registro, CancellationToken ct);
    Task<bool> CambiarEstado(Catalogo tipo, long id, bool activo, CancellationToken ct);
}

public sealed class ValidacionCatalogoException(IReadOnlyList<ErrorCatalogo> errores)
    : Exception("Hay valores inválidos en el catálogo.")
{
    public IReadOnlyList<ErrorCatalogo> Errores { get; } = errores;
}

public sealed record ErrorCatalogo(string Campo, string Mensaje);
