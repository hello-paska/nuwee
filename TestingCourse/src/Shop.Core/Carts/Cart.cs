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
    public IReadOnlyList<CartLine> Lines => throw new NotImplementedException();
    public decimal Subtotal => throw new NotImplementedException();
    public decimal Total => throw new NotImplementedException();
    public void Add(string sku, int quantity, decimal unitPrice) => throw new NotImplementedException();
    public bool Remove(string sku) => throw new NotImplementedException();
}
