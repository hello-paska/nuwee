using Shop.Core.Economics;

namespace Shop.UnitTests.Lab14;

/// <summary>ЛР 14. Перевірка моделі окупності на «ручному» прикладі.</summary>
public class RoiCalculatorTests
{
    private static RoiInput Simple => new()
    {
        HourlyRate = 100m,
        InitialDevelopmentHours = 10m,          // 1000 разово
        InitialInfrastructureCost = 0m,
        MonthlyInfrastructureCost = 50m,
        MonthlyMaintenanceHours = 1m,           // 100 / міс
        ManualRegressionHours = 10m,
        RegressionCyclesPerMonth = 2,
        AutomationCoverage = 0.5m,              // економія 10 год × 100 = 1000 / міс
        ReviewHoursPerCycle = 0.5m,             // 100 / міс
        DefectsCaughtEarlierPerMonth = 0m,
        SavingsPerEarlyDefect = 0m,
    };

    [Fact]
    public void FirstMonth_IncludesOneOffCosts()
    {
        var m1 = RoiCalculator.Calculate(Simple, 1).Months[0];
        Assert.Equal(1000m + 50m + 100m + 100m, m1.Cost);
        Assert.Equal(1000m, m1.Benefit);
    }

    [Fact]
    public void PaybackMonth_IsFirstMonthWithNonNegativeCumulativeNet()
    {
        // м1: −250; м2: −250 + 750 = 500 ≥ 0
        var result = RoiCalculator.Calculate(Simple, 3);
        Assert.Equal(2, result.PaybackMonth);
    }

    [Fact]
    public void Roi_IsNetBenefitDividedByCost()
    {
        var result = RoiCalculator.Calculate(Simple, 12);
        Assert.Equal(1000m + 12 * 250m, result.TotalCost);   // 4000
        Assert.Equal(12 * 1000m, result.TotalBenefit);       // 12000
        Assert.Equal(2m, result.Roi);
    }

    [Fact]
    public void NoCoverage_NeverPaysBack()
    {
        var result = RoiCalculator.Calculate(Simple with { AutomationCoverage = 0m }, 12);
        Assert.Null(result.PaybackMonth);
        Assert.True(result.Roi < 0);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(1.01)]
    public void InvalidCoverage_IsRejected(decimal coverage) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => RoiCalculator.Calculate(Simple with { AutomationCoverage = coverage }));
}
