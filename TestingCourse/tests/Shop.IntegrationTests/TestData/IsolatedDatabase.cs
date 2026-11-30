using Microsoft.Data.Sqlite;
using Shop.Core.Customers;

namespace Shop.IntegrationTests.TestData;

/// <summary>
/// ЛР 7. Окрема файлова БД SQLite на кожен тест.
/// Протокол очищення: закрити з'єднання → очистити пул → видалити файл (DisposeAsync).
/// </summary>
public sealed class IsolatedDatabase : IAsyncDisposable
{
    private IsolatedDatabase(string path, SqliteConnection connection)
    {
        FilePath = path;
        Connection = connection;
        Customers = new SqliteCustomerRepository(connection);
    }

    public string FilePath { get; }
    public SqliteConnection Connection { get; }
    public SqliteCustomerRepository Customers { get; }

    public static async Task<IsolatedDatabase> CreateAsync()
    {
        var path = Path.Combine(Path.GetTempPath(), $"shop-test-{Guid.NewGuid():N}.db");
        var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        await connection.OpenAsync();
        var db = new IsolatedDatabase(path, connection);
        await db.Customers.EnsureSchemaAsync();
        return db;
    }

    // Делегування, щоб тест читався так само, як у методичці: db.InsertAsync / db.FindAsync
    public Task<long> InsertAsync(Customer c) => Customers.InsertAsync(c);
    public Task<Customer?> FindAsync(long id) => Customers.FindAsync(id);

    public async ValueTask DisposeAsync()
    {
        await Connection.DisposeAsync();
        SqliteConnection.ClearAllPools();
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }
}
