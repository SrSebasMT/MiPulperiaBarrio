using Npgsql;

namespace MiPulperiaBarrio.DataAccess.Infraestructura;

public sealed class ContextoBD(string cadenaConexion) : IAsyncDisposable
{
    private readonly NpgsqlDataSource fuente = NpgsqlDataSource.Create(cadenaConexion);

    public NpgsqlCommand CrearComando(string sql) => fuente.CreateCommand(sql);

    public ValueTask DisposeAsync() => fuente.DisposeAsync();
}
