using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MiPulperiaBarrio.BusinessLogic.Interface;
using Npgsql;

namespace MiPulperiaBarrio.Controllers;

public sealed class InicioController(IConsultaService datos) : Controller
{
    [HttpGet("/")]
    public async Task<IActionResult> Index(CancellationToken ct) => View(await datos.ObtenerResumen(ct));

    [HttpGet("/inventario")]
    public async Task<IActionResult> Inventario(string? buscar, CancellationToken ct)
    {
        return View(await datos.Inventario(buscar, ct));
    }

    [HttpGet("/reservas")]
    public async Task<IActionResult> Reservas(string? buscar, string? estado, CancellationToken ct)
    {
        return View(await datos.Reservas(buscar, estado, ct));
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
