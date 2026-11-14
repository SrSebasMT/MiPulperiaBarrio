namespace MiPulperiaBarrio.Models;

public sealed record FilaInventario(string Codigo, string Producto, string? Sucursal, string? Ubicacion,
    long Disponible, long Reservado, int Maximo, int Vigencia, string Atributos, bool Activo);
public sealed record FilaReserva(string Identificacion, string Cliente, string Sucursal, string Producto,
    int Cantidad, DateTime Fecha, DateTime Vence, string Estado, bool Compra);
public sealed record VistaInventario(string Buscar, IReadOnlyList<FilaInventario> Filas);
public sealed record VistaReservas(string Buscar, string Estado, IReadOnlyList<FilaReserva> Filas);
public sealed record Resumen(long Sucursales, long Clientes, long Productos, long ReservasPendientes,
    IReadOnlyList<FilaInventario> Inventario);
