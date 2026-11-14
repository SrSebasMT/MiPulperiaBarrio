using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using MiPulperiaBarrio.BusinessLogic.Interface;
using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.Controllers;

[Route("{catalogo:regex(^(sucursales|clientes|productos)$)}")]
public sealed class CatalogosController(ICatalogoService datos) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromRoute] Catalogo catalogo, string? buscar, string? estado, CancellationToken ct)
    {
        return View(await datos.Listar(catalogo, buscar, estado, ct));
    }

    [HttpGet("nuevo")]
    public IActionResult Nuevo([FromRoute] Catalogo catalogo) => Mostrar(catalogo, new Registro());

    [HttpGet("{id:long}/editar")]
    public async Task<IActionResult> Editar([FromRoute] Catalogo catalogo, [FromRoute] long id, CancellationToken ct)
    {
        var registro = await datos.Buscar(catalogo, id, ct);
        return registro is null ? NotFound() : Mostrar(catalogo, registro);
    }

    [HttpPost("nuevo")]
    public Task<IActionResult> Crear([FromRoute] Catalogo catalogo, [FromForm, ValidateNever] Registro registro, CancellationToken ct) =>
        Guardar(catalogo, 0, registro, ct);

    [HttpPost("{id:long}/editar")]
    public Task<IActionResult> Actualizar([FromRoute] Catalogo catalogo, [FromRoute] long id, [FromForm, ValidateNever] Registro registro, CancellationToken ct) =>
        Guardar(catalogo, id, registro, ct);

    [HttpPost("{id:long}/estado")]
    public async Task<IActionResult> CambiarEstado([FromRoute] Catalogo catalogo, [FromRoute] long id, [FromForm] bool? activo, CancellationToken ct)
    {
        if (!ModelState.IsValid || activo is null)
            return BadRequest();

        if (!await datos.CambiarEstado(catalogo, id, activo.Value, ct))
            return NotFound();

        TempData["Mensaje"] = activo.Value ? "El registro se activó." : "El registro se desactivó.";
        return RedirectToAction(nameof(Index), new { catalogo });
    }

    private IActionResult Mostrar(Catalogo tipo, Registro registro) => View("Formulario", new FormularioCatalogo(tipo, registro));

    private async Task<IActionResult> Guardar(Catalogo tipo, long id, Registro registro, CancellationToken ct)
    {
        registro.Id = id;
        // El servicio valida el contenido. MVC conserva los errores de conversión.
        if (!ModelState.IsValid)
            return Mostrar(tipo, registro);

        try
        {
            if (!await datos.Guardar(tipo, id, registro, ct))
                return NotFound();

            TempData["Mensaje"] = id == 0 ? "El registro se creó correctamente." : "Los cambios se guardaron.";
            return RedirectToAction(nameof(Index), new { catalogo = tipo });
        }
        catch (ValidacionCatalogoException ex)
        {
            foreach (var error in ex.Errores)
                ModelState.AddModelError(error.Campo, error.Mensaje);
            return Mostrar(tipo, registro);
        }
    }
}
