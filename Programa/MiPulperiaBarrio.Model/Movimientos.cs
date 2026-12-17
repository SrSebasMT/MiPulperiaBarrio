using System.ComponentModel.DataAnnotations;

namespace MiPulperiaBarrio.Models;

public sealed class MovimientoInventario
{
    [Display(Name = "Sucursal")]
    public long SucursalId { get; set; }

    [Display(Name = "Producto")]
    public long ProductoId { get; set; }

    [Display(Name = "Cliente")]
    public long? ClienteId { get; set; }

    [Display(Name = "Cantidad")]
    public int Cantidad { get; set; }
}

public sealed record FormularioMovimiento(
    bool EsReserva,
    MovimientoInventario Datos,
    IReadOnlyList<Registro> Sucursales,
    IReadOnlyList<Registro> Productos,
    IReadOnlyList<Registro> Clientes);

public sealed class OperacionInventarioException(string mensaje) : Exception(mensaje);
