namespace Shop.Core.Carts;

public static class Cart
{
    public static int Total(int quantity, int unitPrice)
    {
        if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));
        return checked(quantity * unitPrice);
    }
}

public sealed record CartLine(string Sku, int Quantity, decimal UnitPrice);

public sealed class ShoppingCart
{
    private readonly List<CartLine> _lines = new();

    public IReadOnlyList<CartLine> Lines => _lines;

    public decimal Subtotal
    {
        get
        {
            decimal sum = 0;
            foreach (var l in _lines) sum += l.Quantity * l.UnitPrice;
            return sum;
        }
    }

    public decimal Total
    {
        get
        {
            decimal sum = 0;
            foreach (var l in _lines) sum += l.Quantity * l.UnitPrice;
            if (sum >= 1000m) sum = Math.Round(sum * 0.95m, 2, MidpointRounding.AwayFromZero);
            return sum;
        }
    }

    public void Add(string sku, int quantity, decimal unitPrice)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        var index = _lines.FindIndex(l => l.Sku == sku);
        if (index < 0)
        {
            _lines.Add(new CartLine(sku, quantity, unitPrice));
            return;
        }
        if (_lines[index].UnitPrice != unitPrice) throw new InvalidOperationException("Price mismatch");
        _lines[index] = _lines[index] with { Quantity = _lines[index].Quantity + quantity };
    }

    public bool Remove(string sku) => _lines.RemoveAll(l => l.Sku == sku) > 0;
}
