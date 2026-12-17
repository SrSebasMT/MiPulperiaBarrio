using MiPulperiaBarrio.DataAccess.Infraestructura;
using MiPulperiaBarrio.DataAccess.Interface;
using MiPulperiaBarrio.Models;
using Npgsql;

namespace MiPulperiaBarrio.DataAccess;

public sealed class Movimientos(ContextoBD database) : IMovimientoRepository
{
    public async Task<bool> Ingresar(long sucursalId, long productoId, int cantidad, CancellationToken ct)
    {
        await using var cmd = database.CrearComando("""
            INSERT INTO ingresos_inventario (sucursal_id, producto_id, cantidad)
            SELECT s.id, p.id, @cantidad
            FROM productos p CROSS JOIN sucursales s
            WHERE p.id = @producto AND p.activo AND s.id = @sucursal AND s.activa
            """);
        AgregarParametros(cmd, sucursalId, productoId, cantidad);
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task Reservar(long clienteId, long sucursalId, long productoId, int cantidad, CancellationToken ct)
    {
        await using var cmd = database.CrearComando("""
            INSERT INTO reservas (cliente_id, sucursal_id, producto_id, cantidad)
            SELECT @cliente, @sucursal, @producto, @cantidad
            FROM inventarios
            WHERE sucursal_id = @sucursal AND producto_id = @producto
            """);
        AgregarParametros(cmd, sucursalId, productoId, cantidad);
        cmd.Parameters.AddWithValue("cliente", clienteId);

        try
        {
            if (await cmd.ExecuteNonQueryAsync(ct) == 0)
                throw new OperacionInventarioException("Este producto no tiene existencias asignadas en la sucursal.");
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.RaiseException)
        {
            throw new OperacionInventarioException(ex.MessageText);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new OperacionInventarioException("Verificá el cliente, la sucursal y el producto seleccionados.");
        }
    }

    public async Task<bool> Comprar(long reservaId, CancellationToken ct)
    {
        await using var cmd = database.CrearComando("""
            UPDATE reservas
            SET estado = 'COMPRADO'
            WHERE id = @id AND estado = 'RESERVADO' AND vence_en > statement_timestamp()
            """);
        cmd.Parameters.AddWithValue("id", reservaId);
        try
        {
            return await cmd.ExecuteNonQueryAsync(ct) == 1;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.RaiseException
                                          && ex.MessageText == "La reserva ya venció")
        {
            return false;
        }
    }

    public async Task<int> CancelarVencidas(int maximo, CancellationToken ct)
    {
        await using var cmd = database.CrearComando("""
            WITH vencidas AS (
                SELECT id
                FROM reservas
                WHERE estado = 'RESERVADO' AND vence_en <= statement_timestamp()
                ORDER BY vence_en, id
                LIMIT @maximo
                FOR UPDATE SKIP LOCKED
            )
            UPDATE reservas r
            SET estado = 'CANCELADO'
            FROM vencidas v
            WHERE r.id = v.id
            """);
        cmd.Parameters.AddWithValue("maximo", maximo);
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    private static void AgregarParametros(NpgsqlCommand cmd, long sucursalId, long productoId, int cantidad)
    {
        cmd.Parameters.AddWithValue("sucursal", sucursalId);
        cmd.Parameters.AddWithValue("producto", productoId);
        cmd.Parameters.AddWithValue("cantidad", cantidad);
    }
}
