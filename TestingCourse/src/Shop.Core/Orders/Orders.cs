using System.Collections.Concurrent;

namespace Shop.Core.Orders;

public sealed record OrderLine(string Sku, int Quantity, decimal UnitPrice);

public sealed record Order(int Id, long CustomerId, IReadOnlyList<OrderLine> Lines, decimal Total, string Status);

public sealed record CreateOrderLine(string? Sku, int Quantity);

public sealed record CreateOrderRequest(long CustomerId, IReadOnlyList<CreateOrderLine>? Lines);

/// <summary>Каталог товарів демонстраційного магазину.</summary>
public static class Catalog
{
    public static readonly IReadOnlyDictionary<string, decimal> Prices = new Dictionary<string, decimal>
    {
        ["BOOK-001"] = 350m,
        ["PEN-002"] = 25.50m,
        ["MUG-003"] = 199.99m,
    };
}

/// <summary>ЛР 8. Валідація запиту на створення замовлення. Повертає словник поле → повідомлення.</summary>
public static class OrderValidator
{
    public const int MaxLines = 20;
    public const int MaxQuantity = 100;

    public static Dictionary<string, string[]> Validate(CreateOrderRequest? request, Func<long, bool> customerExists)
    {
        var errors = new Dictionary<string, string[]>();
        if (request is null)
        {
            errors["body"] = ["Тіло запиту є обов'язковим."];
            return errors;
        }
        if (request.CustomerId <= 0 || !customerExists(request.CustomerId))
            errors["customerId"] = ["Клієнта не знайдено."];
        if (request.Lines is null || request.Lines.Count == 0)
            errors["lines"] = ["Замовлення має містити хоча б один товар."];
        else if (request.Lines.Count > MaxLines)
            errors["lines"] = [$"Не більше {MaxLines} позицій."];
        else
        {
            for (var i = 0; i < request.Lines.Count; i++)
            {
                var line = request.Lines[i];
                if (line.Sku is null || !Catalog.Prices.ContainsKey(line.Sku))
                    errors[$"lines[{i}].sku"] = ["Невідомий товар."];
                if (line.Quantity is < 1 or > MaxQuantity)
                    errors[$"lines[{i}].quantity"] = [$"Кількість має бути від 1 до {MaxQuantity}."];
            }
        }
        return errors;
    }
}

public interface IOrderStore
{
    Order Create(long customerId, IReadOnlyList<OrderLine> lines);
    Order? Find(int id);
    IReadOnlyList<Order> List(long? customerId = null);
}

public sealed class InMemoryOrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<int, Order> _orders = new();
    private int _nextId;

    public Order Create(long customerId, IReadOnlyList<OrderLine> lines)
    {
        var id = Interlocked.Increment(ref _nextId);
        var total = lines.Sum(l => l.Quantity * l.UnitPrice);
        var order = new Order(id, customerId, lines, total, "Created");
        _orders[id] = order;
        return order;
    }

    public Order? Find(int id) => _orders.GetValueOrDefault(id);

    public IReadOnlyList<Order> List(long? customerId = null) =>
        _orders.Values.Where(o => customerId is null || o.CustomerId == customerId).OrderBy(o => o.Id).ToList();
}
