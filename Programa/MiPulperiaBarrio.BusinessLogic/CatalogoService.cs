using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using MiPulperiaBarrio.BusinessLogic.Interface;
using MiPulperiaBarrio.DataAccess.Interface;
using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.BusinessLogic;

public sealed class CatalogoService(ICatalogoRepository datos) : ICatalogoService
{
    public async Task<ListaCatalogo> Listar(Catalogo tipo, string? buscar, string? estado, CancellationToken ct)
    {
        buscar = buscar?.Trim() ?? "";
        estado = estado is "activo" or "inactivo" ? estado : "";
        return new(tipo, buscar, estado, await datos.Listar(tipo, buscar, estado, ct));
    }

    public Task<Registro?> Buscar(Catalogo tipo, long id, CancellationToken ct) => datos.Buscar(tipo, id, ct);

    public Task<bool> CambiarEstado(Catalogo tipo, long id, bool activo, CancellationToken ct) =>
        datos.CambiarEstado(tipo, id, activo, ct);

    public async Task<bool> Guardar(Catalogo tipo, long id, Registro registro, CancellationToken ct)
    {
        registro.Id = id;
        registro.Codigo = (registro.Codigo ?? "").Trim().ToUpperInvariant();
        registro.Nombre = (registro.Nombre ?? "").Trim();
        registro.Ubicacion = registro.Ubicacion?.Trim();
        registro.Correo = string.IsNullOrWhiteSpace(registro.Correo) ? null : registro.Correo.Trim();
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(registro, new ValidationContext(registro), resultados, validateAllProperties: true);
        var errores = resultados
            .SelectMany(r => r.MemberNames.DefaultIfEmpty("").Select(campo => new ErrorCatalogo(campo, r.ErrorMessage!)))
            .ToList();

        if (tipo == Catalogo.Sucursales && string.IsNullOrWhiteSpace(registro.Ubicacion))
            errores.Add(new(nameof(Registro.Ubicacion), "Ingrese la ubicación de la sucursal."));

        if (tipo == Catalogo.Productos)
            ValidarProducto(registro, errores);

        if (errores.Count > 0)
            throw new ValidacionCatalogoException(errores);

        try
        {
            return await datos.Guardar(tipo, registro, ct);
        }
        catch (RestriccionDeCatalogoException ex)
        {
            throw new ValidacionCatalogoException([new(ex.Campo, ex.Message)]);
        }
    }

    private static void ValidarProducto(Registro registro, List<ErrorCatalogo> errores)
    {
        if (registro.Maximo is null or < 1)
            errores.Add(new(nameof(Registro.Maximo), "Ingrese un máximo de al menos una unidad."));
        if (registro.VigenciaSegundos is null or < 1)
            errores.Add(new(nameof(Registro.VigenciaSegundos), "Ingrese una vigencia de al menos un segundo."));
        if (registro.ExistenciaMinima < 1)
            errores.Add(new(nameof(Registro.ExistenciaMinima), "Ingrese una existencia mínima de al menos una unidad."));

        registro.Atributos = string.IsNullOrWhiteSpace(registro.Atributos) ? "{}" : registro.Atributos.Trim();
        try
        {
            using var json = JsonDocument.Parse(registro.Atributos);
            if (json.RootElement.ValueKind != JsonValueKind.Object)
                errores.Add(new(nameof(Registro.Atributos), "Los atributos deben ser un objeto JSON."));
        }
        catch (JsonException)
        {
            errores.Add(new(nameof(Registro.Atributos), "Revise la sintaxis del objeto JSON."));
        }
    }
}
