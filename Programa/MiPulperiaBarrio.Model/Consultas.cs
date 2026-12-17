namespace MiPulperiaBarrio.Models;

public sealed record FilaInventario(string Codigo, string Producto, string? Sucursal, string? Ubicacion,
    long Disponible, long Reservado, int Maximo, int VigenciaSegundos, string Atributos, bool Activo,
    long ProductoId, long? SucursalId, bool SucursalActiva, int ExistenciaMinima);
public sealed record FilaReserva(string Identificacion, string Cliente, string Sucursal, string Producto,
    int Cantidad, DateTime Fecha, DateTime Vence, string Estado, bool Compra, long Id);
public sealed record TablaInventario(IReadOnlyList<FilaInventario> Filas, IReadOnlyList<Registro> NoDisponibles);
public sealed record VistaInventario(string Buscar, TablaInventario Tabla, Registro? Producto = null);
public sealed record VistaReservas(string Buscar, string Estado, IReadOnlyList<FilaReserva> Filas, Registro? Cliente = null);
public sealed record Resumen(long Sucursales, long Clientes, long Productos, long ReservasPendientes,
    TablaInventario Inventario);
