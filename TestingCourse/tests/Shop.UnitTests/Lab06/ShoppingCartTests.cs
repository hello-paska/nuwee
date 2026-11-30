using Shop.Core.Carts;

namespace Shop.UnitTests.Lab06;

/// <summary>ЛР 6, цикл 2. Кошик з позиціями: злиття однакових SKU, видалення, знижка від суми.</summary>
public class ShoppingCartTests
{
    [Fact]
    public void EmptyCart_TotalIsZero() => Assert.Equal(0m, new ShoppingCart().Total);

    [Fact]
    public void Total_SumsAllLines()
    {
        var cart = new ShoppingCart();
        cart.Add("BOOK-001", 2, 350m);
        cart.Add("PEN-002", 3, 25.50m);
        Assert.Equal(776.50m, cart.Total);
    }

    [Fact]
    public void Add_SameSku_MergesQuantity()
    {
        var cart = new ShoppingCart();
        cart.Add("PEN-002", 1, 25.50m);
        cart.Add("PEN-002", 2, 25.50m);
        var line = Assert.Single(cart.Lines);
        Assert.Equal(3, line.Quantity);
    }

    [Fact]
    public void Add_SameSkuWithDifferentPrice_IsRejected()
    {
        var cart = new ShoppingCart();
        cart.Add("PEN-002", 1, 25.50m);
        Assert.Throws<InvalidOperationException>(() => cart.Add("PEN-002", 1, 30m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Add_NonPositiveQuantity_IsRejected(int quantity) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ShoppingCart().Add("PEN-002", quantity, 1m));

    [Fact]
    public void Remove_DeletesLine()
    {
        var cart = new ShoppingCart();
        cart.Add("BOOK-001", 1, 350m);
        Assert.True(cart.Remove("BOOK-001"));
        Assert.Empty(cart.Lines);
        Assert.False(cart.Remove("BOOK-001"));
    }

    [Theory]
    [InlineData(999.99, 999.99)]   // нижче порогу — без знижки
    [InlineData(1000, 950)]        // від 1000 — знижка 5 %
    [InlineData(2000, 1900)]
    public void Total_AppliesVolumeDiscountFromThreshold(decimal subtotal, decimal expected)
    {
        var cart = new ShoppingCart();
        cart.Add("ANY", 1, subtotal);
        Assert.Equal(subtotal, cart.Subtotal);
        Assert.Equal(expected, cart.Total);
    }
}
