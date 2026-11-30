using Microsoft.Data.Sqlite;

namespace Shop.Core.Customers;

/// <summary>ЛР 7. Реалізація репозиторію на SQLite (ADO.NET без ORM, щоб SQL був явним).</summary>
public sealed class SqliteCustomerRepository(SqliteConnection connection) : ICustomerRepository
{
    public const string Schema = """
        CREATE TABLE IF NOT EXISTS customers (
            id    INTEGER PRIMARY KEY AUTOINCREMENT,
            email TEXT NOT NULL UNIQUE COLLATE NOCASE,
            name  TEXT NOT NULL CHECK (length(name) BETWEEN 1 AND 100)
        );
        """;

    public async Task EnsureSchemaAsync(CancellationToken ct = default)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = Schema;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<long> InsertAsync(Customer customer, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(customer);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO customers (email, name) VALUES ($email, $name) RETURNING id;";
        cmd.Parameters.AddWithValue("$email", customer.Email);
        cmd.Parameters.AddWithValue("$name", customer.Name);
        try
        {
            return (long)(await cmd.ExecuteScalarAsync(ct))!;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19 && ex.Message.Contains("UNIQUE"))
        {
            throw new DuplicateEmailException(customer.Email);
        }
    }

    public async Task<Customer?> FindAsync(long id, CancellationToken ct = default)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT id, email, name FROM customers WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return await ReadSingleAsync(cmd, ct);
    }

    public async Task<Customer?> FindByEmailAsync(string email, CancellationToken ct = default)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT id, email, name FROM customers WHERE email = $email;";
        cmd.Parameters.AddWithValue("$email", email);
        return await ReadSingleAsync(cmd, ct);
    }

    public async Task<IReadOnlyList<Customer>> ListAsync(CancellationToken ct = default)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT id, email, name FROM customers ORDER BY id;";
        var result = new List<Customer>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) result.Add(Map(reader));
        return result;
    }

    public async Task<bool> UpdateAsync(Customer customer, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(customer);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE customers SET email = $email, name = $name WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", customer.Id);
        cmd.Parameters.AddWithValue("$email", customer.Email);
        cmd.Parameters.AddWithValue("$name", customer.Name);
        try
        {
            return await cmd.ExecuteNonQueryAsync(ct) == 1;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19 && ex.Message.Contains("UNIQUE"))
        {
            throw new DuplicateEmailException(customer.Email);
        }
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM customers WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }

    private static async Task<Customer?> ReadSingleAsync(SqliteCommand cmd, CancellationToken ct)
    {
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    private static Customer Map(SqliteDataReader r) => new(r.GetString(1), r.GetString(2)) { Id = r.GetInt64(0) };
}
