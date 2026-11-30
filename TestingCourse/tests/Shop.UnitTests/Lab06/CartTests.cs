using Shop.Core.Carts;

namespace Shop.UnitTests.Lab06;

/// <summary>ЛР 6. Тести, написані ДО реалізації (Red).</summary>
public class CartTests
{
    [Theory]
    [InlineData(2, 15, 30)]
    [InlineData(0, 15, 0)]
    [InlineData(3, 0, 0)]
    [InlineData(1, 15, 15)]
    public void Total_UsesQuantity(int quantity, int unitPrice, int expected)
    {
        Assert.Equal(expected, Cart.Total(quantity, unitPrice));
    }

    [Theory]
    [InlineData(-1, 15)]
    [InlineData(1, -15)]
    public void Total_RejectsNegativeInput(int quantity, int unitPrice)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Cart.Total(quantity, unitPrice));
    }

    [Fact]
    public void Total_DetectsOverflow()
    {
        Assert.Throws<OverflowException>(() => Cart.Total(int.MaxValue, 2));
    }
}
