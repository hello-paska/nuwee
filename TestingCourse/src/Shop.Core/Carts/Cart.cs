namespace Shop.Core.Carts;

/// <summary>ЛР 6. Розрахунок вартості однієї позиції (результат першого циклу TDD).</summary>
public static class Cart
{
    public static int Total(int quantity, int unitPrice)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quantity);
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice);
        return checked(quantity * unitPrice);
    }
}

public sealed record CartLine(string Sku, int Quantity, decimal UnitPrice)
{
    public decimal Amount => Quantity * UnitPrice;
}

/// <summary>ЛР 6. Кошик з позиціями (результат другого циклу TDD після рефакторингу).</summary>
public sealed class ShoppingCart
{
    public const decimal DiscountThreshold = 1000m;
    public const decimal DiscountRate = 0.05m;

    private readonly List<CartLine> _lines = [];

    public IReadOnlyList<CartLine> Lines => _lines.AsReadOnly();

    public decimal Subtotal => _lines.Sum(l => l.Amount);

    public decimal Total => ApplyVolumeDiscount(Subtotal);

    public void Add(string sku, int quantity, decimal unitPrice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice);

        var index = _lines.FindIndex(l => l.Sku == sku);
        if (index < 0)
        {
            _lines.Add(new CartLine(sku, quantity, unitPrice));
            return;
        }

        var existing = _lines[index];
        if (existing.UnitPrice != unitPrice)
            throw new InvalidOperationException($"Товар {sku} вже є в кошику за ціною {existing.UnitPrice}.");
        _lines[index] = existing with { Quantity = existing.Quantity + quantity };
    }

    public bool Remove(string sku) => _lines.RemoveAll(l => l.Sku == sku) > 0;

    private static decimal ApplyVolumeDiscount(decimal subtotal) =>
        subtotal >= DiscountThreshold
            ? Math.Round(subtotal * (1 - DiscountRate), 2, MidpointRounding.AwayFromZero)
            : subtotal;
}
