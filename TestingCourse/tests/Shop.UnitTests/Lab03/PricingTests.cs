using Shop.Core.Pricing;

namespace Shop.UnitTests.Lab03;

/// <summary>ЛР 3. Перший тестовий проєкт: функція обчислення знижки.</summary>
public class PricingTests
{
    [Fact]
    public void Final_WhenDiscountIs20Percent_Returns80()
    {
        // Arrange
        const decimal price = 100m, discount = 0.2m;

        // Act
        var actual = Pricing.Final(price, discount);

        // Assert
        Assert.Equal(80m, actual);
    }

    [Fact]
    public void Final_WhenDiscountIsZero_ReturnsOriginalPrice() =>
        Assert.Equal(149.99m, Pricing.Final(149.99m, 0m));

    [Fact]
    public void Final_WhenDiscountIsFull_ReturnsZero() =>
        Assert.Equal(0m, Pricing.Final(500m, 1m));

    [Fact]
    public void Final_WhenPriceIsZero_ReturnsZero() =>
        Assert.Equal(0m, Pricing.Final(0m, 0.5m));

    [Fact]
    public void Final_RoundsToTwoDecimalPlaces()
    {
        // 19.99 * (1 - 0.15) = 16.9915 → 16.99
        Assert.Equal(16.99m, Pricing.Final(19.99m, 0.15m));
    }

    [Fact]
    public void Final_MidpointIsRoundedAwayFromZero()
    {
        // 0.25 * (1 - 0.5) = 0.125 → 0.13 (а не «банківське» 0.12)
        Assert.Equal(0.13m, Pricing.Final(0.25m, 0.5m));
    }

    [Fact]
    public void Final_WhenPriceIsNegative_Throws()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.Final(-0.01m, 0.1m));
        Assert.Equal("price", ex.ParamName);
    }

    [Fact]
    public void Final_WhenDiscountIsNegative_Throws()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.Final(100m, -0.01m));
        Assert.Equal("discount", ex.ParamName);
    }

    [Fact]
    public void Final_WhenDiscountAboveOne_Throws()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.Final(100m, 1.01m));
        Assert.Equal("discount", ex.ParamName);
    }
}
