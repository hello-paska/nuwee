using Microsoft.Data.Sqlite;
using Shop.Core.Customers;
using Shop.IntegrationTests.TestData;

namespace Shop.IntegrationTests.Lab07;

/// <summary>Спільна для класу БД (дорога ініціалізація виконується один раз).</summary>
public sealed class SharedDatabaseFixture : IAsyncLifetime
{
    public IsolatedDatabase Db { get; private set; } = null!;
    public async Task InitializeAsync() => Db = await IsolatedDatabase.CreateAsync();
    public async Task DisposeAsync() => await Db.DisposeAsync();
}

/// <summary>
/// ЛР 7. Друга стратегія ізоляції: одна БД на клас, але кожен тест у транзакції, яку відкочують.
/// </summary>
[Trait("Category", "Integration")]
public class TransactionRollbackTests(SharedDatabaseFixture fixture) : IClassFixture<SharedDatabaseFixture>, IDisposable
{
    private readonly SqliteTransaction _tx = fixture.Db.Connection.BeginTransaction();

    [Fact]
    public async Task InsertInsideTransaction_IsVisibleWithinTest()
    {
        var id = await fixture.Db.InsertAsync(CustomerFactory.Create(name: "Tx"));
        Assert.Equal("Tx", (await fixture.Db.FindAsync(id))!.Name);
    }

    [Fact]
    public async Task EachTestStartsWithEmptyTable()
    {
        // Якби відкат не працював, тут були б записи з інших тестів класу.
        await fixture.Db.InsertAsync(CustomerFactory.Create());
        Assert.Single(await fixture.Db.Customers.ListAsync());
    }

    public void Dispose()
    {
        _tx.Rollback();
        _tx.Dispose();
    }
}
