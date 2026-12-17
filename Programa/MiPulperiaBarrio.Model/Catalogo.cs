using System.ComponentModel.DataAnnotations;

namespace MiPulperiaBarrio.Models;

public enum Catalogo { Sucursales, Clientes, Productos }

public sealed class Registro
{
    public long Id { get; set; }

    [Display(Name = "Referencia")]
    [Required(ErrorMessage = "Ingrese la referencia.")]
    [RegularExpression(@"[a-zA-Z0-9-]+", ErrorMessage = "Use letras, números y guiones.")]
    public string Codigo { get; set; } = "";

    [Required(ErrorMessage = "Ingrese el nombre.")]
    public string Nombre { get; set; } = "";

    public string? Ubicacion { get; set; }

    [EmailAddress(ErrorMessage = "Ingrese un correo válido.")]
    public string? Correo { get; set; }

    public int? Maximo { get; set; }
    public int? VigenciaSegundos { get; set; } = 15;
    public int ExistenciaMinima { get; set; } = 1;
    public string? Atributos { get; set; }
    public bool Activo { get; set; } = true;
}

public sealed record ListaCatalogo(Catalogo Tipo, string Buscar, string Estado, IReadOnlyList<Registro> Filas);
public sealed record FormularioCatalogo(Catalogo Tipo, Registro Registro);

public static class EtiquetasCatalogo
{
    public static string Singular(this Catalogo tipo) => tipo switch
    {
        Catalogo.Sucursales => "sucursal",
        Catalogo.Clientes => "cliente",
        _ => "producto"
    };

    public static string Referencia(this Catalogo tipo) =>
        tipo == Catalogo.Clientes ? "Identificación" : "Código";
}
