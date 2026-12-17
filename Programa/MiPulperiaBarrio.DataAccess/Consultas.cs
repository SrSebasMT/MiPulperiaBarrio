using MiPulperiaBarrio.Models;
using MiPulperiaBarrio.DataAccess.Interface;
using MiPulperiaBarrio.DataAccess.Infraestructura;
using NpgsqlTypes;

namespace MiPulperiaBarrio.DataAccess;

public sealed class Consultas(ContextoBD database) : IConsultaRepository
{
    public async Task<(long Sucursales, long Clientes, long Productos, long ReservasPendientes)> ObtenerTotales(CancellationToken ct)
    {
        await using var cmd = database.CrearComando("""
            SELECT (SELECT count(*) FROM sucursales WHERE activa),
                   (SELECT count(*) FROM clientes WHERE activo),
                   (SELECT count(*) FROM productos WHERE activo),
                   (SELECT count(*) FROM reservas WHERE estado = 'RESERVADO')
            """);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        return (reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), reader.GetInt64(3));
    }

    public async Task<IReadOnlyList<FilaInventario>> Inventario(string buscar, long? sucursalId, CancellationToken ct,
        long? productoId = null, int? limite = null)
    {
        await using var cmd = database.CrearComando("""
            SELECT codigo_producto, producto, sucursal, ubicacion, disponible, reservado,
                   maximo_por_cliente, vigencia_segundos, atributos::text, producto_activo,
                   producto_id, sucursal_id, COALESCE(sucursal_activa, false), existencia_minima
            FROM vw_productos_inventario
            WHERE (@buscar = '' OR position(lower(@buscar) in lower(producto)) > 0
                OR position(lower(@buscar) in lower(codigo_producto)) > 0)
              AND (@producto IS NULL OR producto_id = @producto)
              AND sucursal_id IS NOT DISTINCT FROM @sucursal
            ORDER BY lower(producto), producto_id, sucursal, sucursal_id
            LIMIT @limite
            """);
        cmd.Parameters.AddWithValue("buscar", buscar);
        cmd.Parameters.AddWithValue("sucursal", NpgsqlDbType.Bigint, (object?)sucursalId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("limite", NpgsqlDbType.Integer, (object?)limite ?? DBNull.Value);
        cmd.Parameters.AddWithValue("producto", NpgsqlDbType.Bigint, (object?)productoId ?? DBNull.Value);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var filas = new List<FilaInventario>();
        while (await reader.ReadAsync(ct))
            filas.Add(new(reader.GetString(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetInt64(4), reader.GetInt64(5),
                reader.GetInt32(6), reader.GetInt32(7), reader.GetString(8), reader.GetBoolean(9),
                reader.GetInt64(10), reader.IsDBNull(11) ? null : reader.GetInt64(11), reader.GetBoolean(12),
                reader.GetInt32(13)));
        return filas;
    }

    public async Task<IReadOnlyList<FilaReserva>> Reservas(string buscar, string estado, CancellationToken ct, long? clienteId = null)
    {
        await using var cmd = database.CrearComando("""
            SELECT identificacion, cliente, sucursal, producto, cantidad, reservada_en, vence_en,
                   estado, compra_materializada, reserva_id
            FROM vw_reservas_clientes
            WHERE (@buscar = '' OR position(lower(@buscar) in lower(cliente)) > 0
                OR position(lower(@buscar) in lower(identificacion)) > 0)
              AND (@estado = '' OR estado = @estado)
              AND (@cliente IS NULL OR cliente_id = @cliente)
            ORDER BY reservada_en DESC, reserva_id DESC
            """);
        cmd.Parameters.AddWithValue("buscar", buscar);
        cmd.Parameters.AddWithValue("estado", estado);
        cmd.Parameters.AddWithValue("cliente", NpgsqlDbType.Bigint, (object?)clienteId ?? DBNull.Value);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var filas = new List<FilaReserva>();
        while (await reader.ReadAsync(ct))
            filas.Add(new(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetInt32(4), reader.GetDateTime(5), reader.GetDateTime(6), reader.GetString(7),
                reader.GetBoolean(8), reader.GetInt64(9)));
        return filas;
    }
}
