using MiPulperiaBarrio.BusinessLogic.Interface;
using MiPulperiaBarrio.DataAccess.Interface;
using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.BusinessLogic;

public sealed class ConsultaService(IConsultaRepository datos, ICatalogoRepository catalogos,
    ICircuitosSucursales circuitos) : IConsultaService
{
    public async Task<Resumen> ObtenerResumen(CancellationToken ct)
    {
        var totales = await datos.ObtenerTotales(ct);
        return new(totales.Sucursales, totales.Clientes, totales.Productos, totales.ReservasPendientes,
            await ConsultarInventario("", null, 5, ct));
    }

    public async Task<VistaInventario> Inventario(string? buscar, CancellationToken ct)
    {
        buscar = buscar?.Trim() ?? "";
        return new(buscar, await ConsultarInventario(buscar, null, int.MaxValue, ct));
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
        return producto is null ? null : new("", await ConsultarInventario("", producto, int.MaxValue, ct), producto);
    }

    public async Task<VistaReservas?> ReservasDeCliente(long id, CancellationToken ct)
    {
        var cliente = await catalogos.Buscar(Catalogo.Clientes, id, ct);
        return cliente is null ? null : new("", "", await datos.Reservas("", "", ct, id), cliente);
    }

    private async Task<TablaInventario> ConsultarInventario(string buscar, Registro? producto, int limite, CancellationToken ct)
    {
        var sucursales = await catalogos.Listar(Catalogo.Sucursales, "", "", ct);
        int? limitePorSucursal = limite == int.MaxValue ? null : limite;
        var filas = new List<FilaInventario>();
        if (producto is null || sucursales.Count == 0)
            filas.AddRange(await datos.Inventario(buscar, null, ct, producto?.Id, limitePorSucursal));
        var noDisponibles = new List<Registro>();

        // El circuito decide antes de consultar cada sucursal.
        foreach (var sucursal in sucursales)
        {
            var existencias = await circuitos.Consultar(sucursal.Id,
                token => datos.Inventario(buscar, sucursal.Id, token, producto?.Id, limitePorSucursal), ct);
            if (existencias is null)
                noDisponibles.Add(sucursal);
            else if (producto is not null && existencias.Count == 0)
                filas.Add(new(producto.Codigo, producto.Nombre, sucursal.Nombre, sucursal.Ubicacion,
                    0, 0, producto.Maximo!.Value, producto.VigenciaSegundos!.Value, producto.Atributos!, producto.Activo,
                    producto.Id, sucursal.Id, sucursal.Activo, producto.ExistenciaMinima));
            else
                filas.AddRange(existencias);
        }

        return new(filas.OrderBy(fila => fila.Producto, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(fila => fila.ProductoId).ThenBy(fila => fila.Sucursal).ThenBy(fila => fila.SucursalId)
            .Take(limite).ToArray(), noDisponibles);
    }
}
