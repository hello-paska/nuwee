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
