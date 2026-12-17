using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MiPulperiaBarrio.BusinessLogic.Interface;
using MiPulperiaBarrio.Hubs;
using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.Controllers;

public sealed class CircuitosController(IWebHostEnvironment entorno, ICatalogoService catalogos,
    ICircuitosSucursales circuitos, IHubContext<SucursalesHub> hub) : Controller
{
    [HttpPost("/sucursales/{id:long}/pausa-consultas")]
    public async Task<IActionResult> CambiarPausa([FromRoute] long id, [FromForm] bool? pausar, CancellationToken ct)
    {
        if (!entorno.IsDevelopment() || await catalogos.Buscar(Catalogo.Sucursales, id, ct) is not { Activo: true })
            return NotFound();
        if (!ModelState.IsValid || pausar is null)
            return BadRequest();

        await circuitos.CambiarPausa(id, pausar.Value);
        await hub.Clients.All.SendAsync("CircuitosActualizados", ct);
        return RedirectToAction("Index", "Catalogos", new { catalogo = "sucursales" });
    }
}
