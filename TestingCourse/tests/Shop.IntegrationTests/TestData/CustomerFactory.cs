using Shop.Core.Customers;

namespace Shop.IntegrationTests.TestData;

/// <summary>ЛР 11. Фабрика (з методички): унікальний email за замовчуванням.</summary>
public static class CustomerFactory
{
    public static Customer Create(string? email = null, string? name = null) =>
        new(email ?? $"test-{Guid.NewGuid():N}@example.test", name ?? "Test Customer");
}

/// <summary>
/// ЛР 11. Генератор правдоподібних даних з відтворюваним зерном.
/// Зерно береться з TEST_SEED або генерується і має бути виведене в лог тесту — тоді збій можна повторити.
/// </summary>
public sealed class TestDataGenerator
{
    private static readonly string[] FirstNames = ["Олена", "Ігор", "Марія", "Андрій", "Софія", "Тарас", "Ірина", "Богдан"];
    private static readonly string[] LastNames = ["Коваль", "Петренко", "Шевчук", "Мельник", "Бондар", "Ткаченко"];

    private readonly Random _random;

    public TestDataGenerator(int? seed = null)
    {
        Seed = seed
               ?? (int.TryParse(Environment.GetEnvironmentVariable("TEST_SEED"), out var s) ? s : Random.Shared.Next());
        _random = new Random(Seed);
    }

    public int Seed { get; }

    public string Name() => $"{FirstNames[_random.Next(FirstNames.Length)]} {LastNames[_random.Next(LastNames.Length)]}";

    public int Quantity() => _random.Next(1, 10);
}

/// <summary>ЛР 11. Builder: явно показує, які властивості важливі для конкретного тесту.</summary>
public sealed class CustomerBuilder
{
    private readonly TestDataGenerator _gen;
    private string? _email;
    private string? _name;

    public CustomerBuilder(TestDataGenerator gen) => _gen = gen;

    public CustomerBuilder WithEmail(string email) { _email = email; return this; }
    public CustomerBuilder WithName(string name) { _name = name; return this; }

    /// <summary>Email робимо унікальним НЕ через Random (повторюється при тому ж зерні), а через Guid.</summary>
    public Customer Build() => new(_email ?? $"test-{Guid.NewGuid():N}@example.test", _name ?? _gen.Name());
}

/// <summary>
/// ЛР 11. Облік створених записів і видалення лише «своїх» даних після тесту.
/// </summary>
public sealed class CustomerCleanup(ICustomerRepository repository) : IAsyncDisposable
{
    private readonly List<long> _created = [];

    public IReadOnlyList<long> Created => _created;

    public async Task<long> InsertAsync(Customer customer)
    {
        var id = await repository.InsertAsync(customer);
        _created.Add(id);
        return id;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var id in Enumerable.Reverse(_created)) await repository.DeleteAsync(id);
        _created.Clear();
    }
}
