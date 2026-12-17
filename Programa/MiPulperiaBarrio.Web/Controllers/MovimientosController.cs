using Microsoft.AspNetCore.Mvc;
using MiPulperiaBarrio.BusinessLogic.Interface;
using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.Controllers;

public sealed class MovimientosController(IMovimientoService movimientos) : Controller
{
    [HttpGet("/inventario/ingresar")]
    public Task<IActionResult> Ingreso(CancellationToken ct) => Formulario(false, new() { Cantidad = 1 }, ct);

    [HttpPost("/inventario/ingresar")]
    public Task<IActionResult> Ingresar([FromForm, Bind(Prefix = "Datos")] MovimientoInventario datos, CancellationToken ct) =>
        Guardar(false, datos, ct);

    [HttpGet("/reservas/nueva")]
    public Task<IActionResult> NuevaReserva(long? sucursalId, long? productoId, long? clienteId, CancellationToken ct) =>
        Formulario(true, new()
        {
            SucursalId = sucursalId ?? 0,
            ProductoId = productoId ?? 0,
            ClienteId = clienteId,
            Cantidad = 1
        }, ct);

    [HttpPost("/reservas/nueva")]
    public Task<IActionResult> Reservar([FromForm, Bind(Prefix = "Datos")] MovimientoInventario datos, CancellationToken ct) =>
        Guardar(true, datos, ct);

    [HttpGet("/reservas/sucursales-disponibles")]
    public async Task<IActionResult> SucursalesDisponibles(long productoId, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var sucursales = await movimientos.SucursalesParaReserva(productoId, ct);
        return Json(sucursales.Select(sucursal => new { id = sucursal.Id.ToString(), sucursal.Nombre, sucursal.Codigo }));
    }

    [HttpPost("/reservas/{id:long}/comprar")]
    public async Task<IActionResult> Comprar([FromRoute] long id, [FromQuery] long? clienteId, string? buscar, string? estado, CancellationToken ct)
    {
        try
        {
            await movimientos.Comprar(id, ct);
            TempData["Mensaje"] = "La compra se confirmó.";
        }
        catch (OperacionInventarioException ex)
        {
            TempData["ErrorCompra"] = ex.Message;
        }

        return clienteId is > 0
            ? RedirectToAction("Historial", "Inicio", new { id = clienteId })
            : RedirectToAction("Reservas", "Inicio", new { buscar, estado });
    }

    private async Task<IActionResult> Guardar(bool esReserva, MovimientoInventario datos, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return await Formulario(esReserva, datos, ct);

        try
        {
            if (esReserva)
            {
                await movimientos.Reservar(datos, ct);
                TempData["Mensaje"] = "La reserva se registró.";
                return RedirectToAction("Reservas", "Inicio");
            }

            await movimientos.Ingresar(datos, ct);
            TempData["Mensaje"] = "El ingreso de inventario se registró.";
            return RedirectToAction("Inventario", "Inicio");
        }
        catch (OperacionInventarioException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return await Formulario(esReserva, datos, ct);
        }
    }

    private async Task<IActionResult> Formulario(bool esReserva, MovimientoInventario datos, CancellationToken ct) =>
        View("Formulario", await movimientos.PrepararFormulario(esReserva, datos, ct));
}
