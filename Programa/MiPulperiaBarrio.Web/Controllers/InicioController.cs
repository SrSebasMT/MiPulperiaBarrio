using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MiPulperiaBarrio.BusinessLogic.Interface;
using MiPulperiaBarrio.Models;
using Npgsql;

namespace MiPulperiaBarrio.Controllers;

public sealed class InicioController(IConsultaService datos) : Controller
{
    [HttpGet("/")]
    public async Task<IActionResult> Index(CancellationToken ct, bool soloTabla = false)
    {
        var resumen = await datos.ObtenerResumen(ct);
        return soloTabla ? TablaInventario(resumen.Inventario, completo: false) : View(resumen);
    }

    [HttpGet("/inventario")]
    public async Task<IActionResult> Inventario(string? buscar, CancellationToken ct, bool soloTabla = false)
    {
        var vista = await datos.Inventario(buscar, ct);
        return soloTabla ? TablaInventario(vista.Tabla, completo: true) : View(vista);
    }

    [HttpGet("/reservas")]
    public async Task<IActionResult> Reservas(string? buscar, string? estado, CancellationToken ct, bool soloTabla = false)
    {
        var vista = await datos.Reservas(buscar, estado, ct);
        return soloTabla ? TablaReservas(vista) : View(vista);
    }

    [HttpGet("/productos/{id:long}/existencias")]
    public async Task<IActionResult> Existencias(long id, CancellationToken ct, bool soloTabla = false)
    {
        var vista = await datos.ExistenciasDeProducto(id, ct);
        if (vista is null)
            return NotFound();

        return soloTabla ? TablaInventario(vista.Tabla, completo: true) : View(nameof(Inventario), vista);
    }

    [HttpGet("/clientes/{id:long}/reservas")]
    public async Task<IActionResult> Historial(long id, CancellationToken ct, bool soloTabla = false)
    {
        var vista = await datos.ReservasDeCliente(id, ct);
        if (vista is null)
            return NotFound();

        return soloTabla ? TablaReservas(vista) : View(nameof(Reservas), vista);
    }

    private PartialViewResult TablaReservas(VistaReservas vista)
    {
        Response.Headers.CacheControl = "no-store";
        return PartialView("_TablaReservas", vista);
    }

    private PartialViewResult TablaInventario(TablaInventario tabla, bool completo)
    {
        Response.Headers.CacheControl = "no-store";
        ViewData["Completo"] = completo;
        return PartialView("_Inventario", tabla);
    }

    [Route("/error")]
    [IgnoreAntiforgeryToken]
    public IActionResult Error()
    {
        var error = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
        if (error is NpgsqlException)
        {
            Response.StatusCode = 503;
            return View("Error", "No se pudo consultar PostgreSQL. Verifique la conexión del perfil activo y que el esquema del proyecto esté preparado.");
        }

        Response.StatusCode = 500;
        return View("Error", "Ocurrió un error al procesar la solicitud. Vuelva a intentarlo.");
    }
}
