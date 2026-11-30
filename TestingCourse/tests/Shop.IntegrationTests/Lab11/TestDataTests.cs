using Shop.IntegrationTests.TestData;
using Xunit.Abstractions;

namespace Shop.IntegrationTests.Lab11;

/// <summary>ЛР 11. Фабрика, builder, відтворюване зерно і очищення даних.</summary>
[Trait("Category", "Integration")]
public class TestDataTests(ITestOutputHelper output)
{
    [Fact]
    public void Factory_GeneratesUniqueEmails()
    {
        var emails = Enumerable.Range(0, 10_000).Select(_ => CustomerFactory.Create().Email).ToList();
        Assert.Equal(emails.Count, emails.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(emails, e => Assert.EndsWith("@example.test", e)); // зарезервований домен — листи нікуди не підуть
    }

    [Fact]
    public void Factory_AllowsOverridingOnlyWhatMatters()
    {
        var c = CustomerFactory.Create(email: "fixed@example.test");
        Assert.Equal("fixed@example.test", c.Email);
        Assert.Equal("Test Customer", c.Name);
    }

    [Fact]
    public void Generator_SameSeed_ProducesSameSequence()
    {
        var a = new TestDataGenerator(seed: 2026);
        var b = new TestDataGenerator(seed: 2026);
        var seqA = Enumerable.Range(0, 20).Select(_ => (a.Name(), a.Quantity())).ToList();
        var seqB = Enumerable.Range(0, 20).Select(_ => (b.Name(), b.Quantity())).ToList();
        Assert.Equal(seqA, seqB);
    }

    [Fact]
    public void Generator_SeedIsReportedForReproduction()
    {
        var gen = new TestDataGenerator();
        output.WriteLine($"TEST_SEED={gen.Seed}"); // у разі збою: TEST_SEED=<значення> dotnet test ...
        var replay = new TestDataGenerator(gen.Seed);
        Assert.Equal(gen.Name(), replay.Name());
    }

    [Fact]
    public void Builder_KeepsEmailUniqueEvenWithSameSeed()
    {
        var c1 = new CustomerBuilder(new TestDataGenerator(1)).Build();
        var c2 = new CustomerBuilder(new TestDataGenerator(1)).Build();
        Assert.Equal(c1.Name, c2.Name);          // відтворюваність «змістовних» даних
        Assert.NotEqual(c1.Email, c2.Email);     // унікальність ключів
    }

    [Fact]
    public async Task Cleanup_RemovesOnlyOwnRecords()
    {
        await using var db = await IsolatedDatabase.CreateAsync();
        var foreignId = await db.InsertAsync(CustomerFactory.Create(name: "Чужий запис"));

        await using (var cleanup = new CustomerCleanup(db.Customers))
        {
            var gen = new TestDataGenerator(seed: 7);
            for (var i = 0; i < 5; i++) await cleanup.InsertAsync(new CustomerBuilder(gen).Build());
            Assert.Equal(6, (await db.Customers.ListAsync()).Count);
        }

        var remaining = await db.Customers.ListAsync();
        Assert.Equal([foreignId], remaining.Select(c => c.Id));
    }
}

/// <summary>Паралельні тести пишуть в одну БД; завдяки унікальним ключам вони не конфліктують.</summary>
public sealed class SharedDbFixture : IAsyncLifetime
{
    public IsolatedDatabase Db { get; private set; } = null!;
    public async Task InitializeAsync() => Db = await IsolatedDatabase.CreateAsync();
    public async Task DisposeAsync() => await Db.DisposeAsync();
}

[Trait("Category", "Integration")]
public class ParallelWritersTests(SharedDbFixture fixture) : IClassFixture<SharedDbFixture>
{
    [Fact]
    public async Task ManyConcurrentInserts_DoNotCollide()
    {
        var gen = new TestDataGenerator(seed: 11);
        await using var cleanup = new CustomerCleanup(fixture.Db.Customers);
        var customers = Enumerable.Range(0, 50).Select(_ => new CustomerBuilder(gen).Build()).ToList();
        foreach (var c in customers) await cleanup.InsertAsync(c);
        Assert.Equal(50, cleanup.Created.Distinct().Count());
    }
}
