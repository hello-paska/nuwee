namespace Shop.Core.Customers;

public sealed record Customer(string Email, string Name)
{
    public long Id { get; init; }
}

/// <summary>ЛР 7. Контракт репозиторію клієнтів (CRUD).</summary>
public interface ICustomerRepository
{
    Task<long> InsertAsync(Customer customer, CancellationToken ct = default);
    Task<Customer?> FindAsync(long id, CancellationToken ct = default);
    Task<Customer?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task<IReadOnlyList<Customer>> ListAsync(CancellationToken ct = default);
    Task<bool> UpdateAsync(Customer customer, CancellationToken ct = default);
    Task<bool> DeleteAsync(long id, CancellationToken ct = default);
}

public sealed class DuplicateEmailException(string email)
    : Exception($"Клієнт з email '{email}' вже існує.");
