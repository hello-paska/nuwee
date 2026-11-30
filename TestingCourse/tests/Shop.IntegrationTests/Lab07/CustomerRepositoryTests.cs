using Shop.Core.Customers;
using Shop.IntegrationTests.TestData;

namespace Shop.IntegrationTests.Lab07;

/// <summary>ЛР 7. Інтеграційні тести CRUD із справжньою SQLite. Кожен тест — окрема БД.</summary>
[Trait("Category", "Integration")]
public class CustomerRepositoryTests
{
    private static Task<IsolatedDatabase> CreateIsolatedDatabaseAsync() => IsolatedDatabase.CreateAsync();

    [Fact]
    public async Task Insert_ThenRead_ReturnsRecord()
    {
        await using var db = await CreateIsolatedDatabaseAsync();
        var id = await db.InsertAsync(new Customer("sample@example.test", "sample"));
        var actual = await db.FindAsync(id);
        Assert.NotNull(actual);
        Assert.Equal("sample", actual.Name);
    }

    [Fact]
    public async Task Find_UnknownId_ReturnsNull()
    {
        await using var db = await CreateIsolatedDatabaseAsync();
        Assert.Null(await db.FindAsync(999));
    }

    [Fact]
    public async Task List_ReturnsRecordsInInsertOrder()
    {
        await using var db = await CreateIsolatedDatabaseAsync();
        await db.InsertAsync(CustomerFactory.Create(name: "A"));
        await db.InsertAsync(CustomerFactory.Create(name: "B"));
        var all = await db.Customers.ListAsync();
        Assert.Equal(["A", "B"], all.Select(c => c.Name));
    }

    [Fact]
    public async Task Update_ChangesStoredValues()
    {
        await using var db = await CreateIsolatedDatabaseAsync();
        var id = await db.InsertAsync(CustomerFactory.Create(name: "Old"));
        var updated = await db.Customers.UpdateAsync(new Customer("new@example.test", "New") { Id = id });
        Assert.True(updated);
        var actual = await db.FindAsync(id);
        Assert.Equal(("new@example.test", "New"), (actual!.Email, actual.Name));
    }

    [Fact]
    public async Task Update_UnknownId_ReturnsFalse()
    {
        await using var db = await CreateIsolatedDatabaseAsync();
        Assert.False(await db.Customers.UpdateAsync(new Customer("x@example.test", "X") { Id = 12345 }));
    }

    [Fact]
    public async Task Delete_RemovesRecord_AndIsIdempotent()
    {
        await using var db = await CreateIsolatedDatabaseAsync();
        var id = await db.InsertAsync(CustomerFactory.Create());
        Assert.True(await db.Customers.DeleteAsync(id));
        Assert.Null(await db.FindAsync(id));
        Assert.False(await db.Customers.DeleteAsync(id));
    }

    [Fact]
    public async Task Insert_DuplicateEmail_CaseInsensitive_IsRejected()
    {
        await using var db = await CreateIsolatedDatabaseAsync();
        await db.InsertAsync(new Customer("dup@example.test", "First"));
        await Assert.ThrowsAsync<DuplicateEmailException>(() => db.InsertAsync(new Customer("DUP@example.test", "Second")));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Insert_NameLengthOutsideConstraint_IsRejectedByDatabase(int length)
    {
        await using var db = await CreateIsolatedDatabaseAsync();
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(
            () => db.InsertAsync(CustomerFactory.Create(name: new string('x', length))));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Insert_NameLengthOnConstraintBoundary_IsAccepted(int length)
    {
        await using var db = await CreateIsolatedDatabaseAsync();
        var id = await db.InsertAsync(CustomerFactory.Create(name: new string('x', length)));
        Assert.Equal(length, (await db.FindAsync(id))!.Name.Length);
    }

    [Fact]
    public async Task FindByEmail_UsesCaseInsensitiveCollation()
    {
        await using var db = await CreateIsolatedDatabaseAsync();
        var id = await db.InsertAsync(new Customer("Case@Example.test", "Case"));
        var actual = await db.Customers.FindByEmailAsync("case@example.test");
        Assert.Equal(id, actual?.Id);
    }

    [Fact]
    public async Task Dispose_DeletesDatabaseFile()
    {
        var db = await CreateIsolatedDatabaseAsync();
        var path = db.FilePath;
        Assert.True(File.Exists(path));
        await db.DisposeAsync();
        Assert.False(File.Exists(path));
    }
}
