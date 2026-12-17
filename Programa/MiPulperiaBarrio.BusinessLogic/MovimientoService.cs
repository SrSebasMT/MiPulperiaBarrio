using MiPulperiaBarrio.BusinessLogic.Interface;
using MiPulperiaBarrio.DataAccess.Interface;
using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.BusinessLogic;

public sealed class MovimientoService(IMovimientoRepository movimientos, ICatalogoRepository catalogos,
    IConsultaRepository consultas, ICircuitosSucursales circuitosSucursales, ICircuitoReservasClientes circuitosClientes)
    : IMovimientoService
{
    public async Task<FormularioMovimiento> PrepararFormulario(bool esReserva, MovimientoInventario datos, CancellationToken ct)
    {
        var sucursales = esReserva
            ? await SucursalesParaReserva(datos.ProductoId, ct)
            : await catalogos.Listar(Catalogo.Sucursales, "", "activo", ct);
        var productos = await catalogos.Listar(Catalogo.Productos, "", "activo", ct);
        var clientes = esReserva ? await catalogos.Listar(Catalogo.Clientes, "", "activo", ct) : [];
        return new(esReserva, datos, sucursales, productos, clientes);
    }

    public async Task<IReadOnlyList<Registro>> SucursalesParaReserva(long productoId, CancellationToken ct)
    {
        if (productoId <= 0)
            return [];

        var activas = await catalogos.Listar(Catalogo.Sucursales, "", "activo", ct);
        var disponibles = new List<Registro>();
        foreach (var sucursal in activas)
        {
            var existencias = await circuitosSucursales.Consultar(sucursal.Id,
                token => consultas.Inventario("", sucursal.Id, token, productoId, limite: 1), ct);
            if (existencias?.FirstOrDefault() is { Activo: true, SucursalActiva: true } fila
                && fila.Disponible > fila.ExistenciaMinima)
                disponibles.Add(sucursal);
        }
        return disponibles;
    }

    public async Task Ingresar(MovimientoInventario datos, CancellationToken ct)
    {
        ValidarMovimiento(datos);
        if (!await movimientos.Ingresar(datos.SucursalId, datos.ProductoId, datos.Cantidad, ct))
            throw new OperacionInventarioException("Seleccioná una sucursal y un producto activos.");
    }

    public async Task Reservar(MovimientoInventario datos, CancellationToken ct)
    {
        ValidarMovimiento(datos);
        if (datos.ClienteId is not > 0)
            throw new OperacionInventarioException("Seleccioná un cliente.");

        var clienteId = datos.ClienteId.Value;
        var bloqueo = await movimientos.BloqueoReservas(clienteId, ct);
        await circuitosClientes.Reservar(clienteId, bloqueo, token =>
        {
            if (circuitosSucursales.NoDisponibles().Contains(datos.SucursalId))
                throw new OperacionInventarioException("La sucursal no está disponible para reservar en este momento.");
            return movimientos.Reservar(clienteId, datos.SucursalId, datos.ProductoId, datos.Cantidad, token);
        }, ct);
    }

    public async Task Comprar(long reservaId, CancellationToken ct)
    {
        if (!await movimientos.Comprar(reservaId, ct))
            throw new OperacionInventarioException("La reserva ya venció, fue cerrada o ya no está disponible.");
    }

    public Task<int> CancelarVencidas(CancellationToken ct) => movimientos.CancelarVencidas(100, ct);

    private static void ValidarMovimiento(MovimientoInventario datos)
    {
        if (datos.SucursalId <= 0 || datos.ProductoId <= 0)
            throw new OperacionInventarioException("Seleccioná la sucursal y el producto.");
        if (datos.Cantidad <= 0)
            throw new OperacionInventarioException("Ingresá una cantidad mayor que cero.");
    }
}
