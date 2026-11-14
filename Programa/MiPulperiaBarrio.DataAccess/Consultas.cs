using MiPulperiaBarrio.Models;
using MiPulperiaBarrio.DataAccess.Interface;
using MiPulperiaBarrio.DataAccess.Infraestructura;

namespace MiPulperiaBarrio.DataAccess;

public sealed class Consultas(ContextoBD database) : IConsultaRepository
{
    public async Task<Resumen> ObtenerResumen(CancellationToken ct)
    {
        await using var cmd = database.CrearComando("""
            SELECT (SELECT count(*) FROM pulperia.sucursales WHERE activa),
                   (SELECT count(*) FROM pulperia.clientes WHERE activo),
                   (SELECT count(*) FROM pulperia.productos WHERE activo),
                   (SELECT count(*) FROM pulperia.reservas WHERE estado = 'RESERVADO')
            """);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        var sucursales = reader.GetInt64(0);
        var clientes = reader.GetInt64(1);
        var productos = reader.GetInt64(2);
        var reservas = reader.GetInt64(3);
        await reader.CloseAsync();
        return new(sucursales, clientes, productos, reservas, await Inventario("", 5, ct));
    }

    public async Task<IReadOnlyList<FilaInventario>> Inventario(string buscar, int? limite, CancellationToken ct)
    {
        await using var cmd = database.CrearComando("""
            SELECT codigo_producto, producto, sucursal, ubicacion, disponible, reservado,
                   maximo_por_cliente, vigencia_minutos, atributos::text, producto_activo
            FROM pulperia.vw_productos_inventario
            WHERE @buscar = '' OR position(lower(@buscar) in lower(producto)) > 0
                OR position(lower(@buscar) in lower(codigo_producto)) > 0
            ORDER BY lower(producto), producto_id, sucursal, sucursal_id
            LIMIT @limite
            """);
        cmd.Parameters.AddWithValue("buscar", buscar);
        cmd.Parameters.AddWithValue("limite", NpgsqlTypes.NpgsqlDbType.Integer, (object?)limite ?? DBNull.Value);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var filas = new List<FilaInventario>();
        while (await reader.ReadAsync(ct))
            filas.Add(new(reader.GetString(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetInt64(4), reader.GetInt64(5),
                reader.GetInt32(6), reader.GetInt32(7), reader.GetString(8), reader.GetBoolean(9)));
        return filas;
    }

    public async Task<IReadOnlyList<FilaReserva>> Reservas(string buscar, string estado, CancellationToken ct)
    {
        await using var cmd = database.CrearComando("""
            SELECT identificacion, cliente, sucursal, producto, cantidad, reservada_en, vence_en, estado, compra_materializada
            FROM pulperia.vw_reservas_clientes
            WHERE (@buscar = '' OR position(lower(@buscar) in lower(cliente)) > 0
                OR position(lower(@buscar) in lower(identificacion)) > 0)
              AND (@estado = '' OR estado = @estado)
            ORDER BY reservada_en DESC, reserva_id DESC
            """);
        cmd.Parameters.AddWithValue("buscar", buscar);
        cmd.Parameters.AddWithValue("estado", estado);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var filas = new List<FilaReserva>();
        while (await reader.ReadAsync(ct))
            filas.Add(new(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetInt32(4), reader.GetDateTime(5), reader.GetDateTime(6), reader.GetString(7), reader.GetBoolean(8)));
        return filas;
    }
}
