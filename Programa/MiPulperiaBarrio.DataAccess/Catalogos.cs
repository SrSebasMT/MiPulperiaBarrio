using MiPulperiaBarrio.Models;
using MiPulperiaBarrio.DataAccess.Interface;
using MiPulperiaBarrio.DataAccess.Infraestructura;
using Npgsql;
using NpgsqlTypes;

namespace MiPulperiaBarrio.DataAccess;

public sealed class Catalogos(ContextoBD database) : ICatalogoRepository
{
    private sealed record Tabla(string Nombre, string Referencia, string Estado, string Extras)
    {
        public string Columnas => $"id, {Referencia}, nombre, {Estado}{Extras}";
    }

    private static Tabla ObtenerTabla(Catalogo tipo) => tipo switch
    {
        Catalogo.Sucursales => new("sucursales", "codigo", "activa", ", ubicacion"),
        Catalogo.Clientes => new("clientes", "identificacion", "activo", ", correo"),
        Catalogo.Productos => new("productos", "codigo", "activo",
            ", maximo_por_cliente, vigencia_segundos, jsonb_pretty(atributos), existencia_minima"),
        _ => throw new ArgumentOutOfRangeException(nameof(tipo))
    };

    public async Task<IReadOnlyList<Registro>> Listar(Catalogo tipo, string buscar, string estado, CancellationToken ct)
    {
        var tabla = ObtenerTabla(tipo);
        await using var cmd = database.CrearComando($"""
            SELECT {tabla.Columnas}
            FROM {tabla.Nombre}
            WHERE (@buscar = '' OR position(lower(@buscar) in lower(nombre)) > 0
                   OR position(lower(@buscar) in lower({tabla.Referencia})) > 0)
              AND (@estado = '' OR {tabla.Estado} = (@estado = 'activo'))
            ORDER BY lower(nombre), id
            """);
        cmd.Parameters.AddWithValue("buscar", buscar);
        cmd.Parameters.AddWithValue("estado", estado);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var filas = new List<Registro>();
        while (await reader.ReadAsync(ct))
            filas.Add(Leer(tipo, reader));
        return filas;
    }

    public async Task<Registro?> Buscar(Catalogo tipo, long id, CancellationToken ct)
    {
        var tabla = ObtenerTabla(tipo);
        await using var cmd = database.CrearComando($"SELECT {tabla.Columnas} FROM {tabla.Nombre} WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Leer(tipo, reader) : null;
    }

    public async Task<bool> Guardar(Catalogo tipo, Registro registro, CancellationToken ct)
    {
        var tabla = ObtenerTabla(tipo);
        var columnas = tipo switch
        {
            Catalogo.Sucursales => new[] { "ubicacion" },
            Catalogo.Clientes => new[] { "correo" },
            _ => new[] { "maximo_por_cliente", "vigencia_segundos", "atributos", "existencia_minima" }
        };
        columnas = [tabla.Referencia, "nombre", .. columnas];

        // Los identificadores provienen del catálogo fijo. Los valores se envían como parámetros.
        var sql = registro.Id == 0
            ? $"INSERT INTO {tabla.Nombre} ({string.Join(", ", columnas)}) VALUES ({string.Join(", ", columnas.Select(col => "@" + col))})"
            : $"UPDATE {tabla.Nombre} SET {string.Join(", ", columnas.Select(col => $"{col} = @{col}"))} WHERE id = @id";
        await using var cmd = database.CrearComando(sql);
        if (registro.Id != 0)
            cmd.Parameters.AddWithValue("id", registro.Id);
        cmd.Parameters.AddWithValue(tabla.Referencia, registro.Codigo);
        cmd.Parameters.AddWithValue("nombre", registro.Nombre);
        switch (tipo)
        {
            case Catalogo.Sucursales:
                cmd.Parameters.AddWithValue("ubicacion", registro.Ubicacion!);
                break;
            case Catalogo.Clientes:
                cmd.Parameters.AddWithValue("correo", NpgsqlDbType.Text, (object?)registro.Correo ?? DBNull.Value);
                break;
            case Catalogo.Productos:
                cmd.Parameters.AddWithValue("maximo_por_cliente", registro.Maximo!.Value);
                cmd.Parameters.AddWithValue("vigencia_segundos", registro.VigenciaSegundos!.Value);
                cmd.Parameters.AddWithValue("atributos", NpgsqlDbType.Jsonb, registro.Atributos!);
                cmd.Parameters.AddWithValue("existencia_minima", registro.ExistenciaMinima);
                break;
        }
        try
        {
            return await cmd.ExecuteNonQueryAsync(ct) == 1;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new RestriccionDeCatalogoException(nameof(Registro.Codigo),
                $"Ya existe un registro con este valor de {tipo.Referencia().ToLowerInvariant()}.", ex);
        }
        catch (PostgresException ex) when (ex.SqlState is PostgresErrorCodes.CheckViolation
            or PostgresErrorCodes.InvalidTextRepresentation or PostgresErrorCodes.NumericValueOutOfRange
            or PostgresErrorCodes.UntranslatableCharacter)
        {
            throw new RestriccionDeCatalogoException("", "La base de datos rechazó un valor. Revise el formato y el rango de los campos.", ex);
        }
    }

    public async Task<bool> CambiarEstado(Catalogo tipo, long id, bool activo, CancellationToken ct)
    {
        var tabla = ObtenerTabla(tipo);
        await using var cmd = database.CrearComando($"UPDATE {tabla.Nombre} SET {tabla.Estado} = @activo WHERE id = @id");
        cmd.Parameters.AddWithValue("activo", activo);
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }

    private static Registro Leer(Catalogo tipo, NpgsqlDataReader reader)
    {
        var fila = new Registro
        {
            Id = reader.GetInt64(0),
            Codigo = reader.GetString(1),
            Nombre = reader.GetString(2),
            Activo = reader.GetBoolean(3)
        };
        switch (tipo)
        {
            case Catalogo.Sucursales:
                fila.Ubicacion = reader.GetString(4);
                break;
            case Catalogo.Clientes:
                fila.Correo = reader.IsDBNull(4) ? null : reader.GetString(4);
                break;
            case Catalogo.Productos:
                fila.Maximo = reader.GetInt32(4);
                fila.VigenciaSegundos = reader.GetInt32(5);
                fila.Atributos = reader.GetString(6);
                fila.ExistenciaMinima = reader.GetInt32(7);
                break;
        }
        return fila;
    }
}
