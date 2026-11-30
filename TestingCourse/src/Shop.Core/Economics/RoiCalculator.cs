namespace Shop.Core.Economics;

/// <summary>Вхідні параметри моделі окупності автоматизації (ЛР 14). Грошові величини — у гривнях.</summary>
public sealed record RoiInput
{
    public required decimal HourlyRate { get; init; }
    /// <summary>Години на створення фреймворку та першого набору тестів (разово, місяць 1).</summary>
    public required decimal InitialDevelopmentHours { get; init; }
    /// <summary>Разові витрати на інфраструктуру/ліцензії (місяць 1).</summary>
    public required decimal InitialInfrastructureCost { get; init; }
    /// <summary>Щомісячні витрати на CI-раннери, браузерну ферму тощо.</summary>
    public required decimal MonthlyInfrastructureCost { get; init; }
    /// <summary>Години на підтримку тестів на місяць (оновлення локаторів, аналіз збоїв).</summary>
    public required decimal MonthlyMaintenanceHours { get; init; }
    /// <summary>Години ручного регресу за один цикл.</summary>
    public required decimal ManualRegressionHours { get; init; }
    /// <summary>Кількість регресійних циклів на місяць.</summary>
    public required int RegressionCyclesPerMonth { get; init; }
    /// <summary>Частка ручного регресу, яку замінює автоматизація (0..1).</summary>
    public required decimal AutomationCoverage { get; init; }
    /// <summary>Години на аналіз результатів автоматичного прогону за цикл.</summary>
    public required decimal ReviewHoursPerCycle { get; init; }
    /// <summary>Очікувана кількість дефектів на місяць, виявлених раніше завдяки автоматизації.</summary>
    public required decimal DefectsCaughtEarlierPerMonth { get; init; }
    /// <summary>Економія на одному дефекті, знайденому до релізу, а не після.</summary>
    public required decimal SavingsPerEarlyDefect { get; init; }
}

public sealed record RoiMonth(int Month, decimal Cost, decimal Benefit, decimal CumulativeCost, decimal CumulativeBenefit)
{
    public decimal CumulativeNet => CumulativeBenefit - CumulativeCost;
}

public sealed record RoiResult(IReadOnlyList<RoiMonth> Months)
{
    public decimal TotalCost => Months[^1].CumulativeCost;
    public decimal TotalBenefit => Months[^1].CumulativeBenefit;
    public decimal NetBenefit => TotalBenefit - TotalCost;
    /// <summary>ROI = (вигода − витрати) / витрати.</summary>
    public decimal Roi => TotalCost == 0 ? 0 : NetBenefit / TotalCost;
    /// <summary>Перший місяць, у якому накопичена вигода ≥ накопичених витрат; null, якщо не окупилось.</summary>
    public int? PaybackMonth => Months.FirstOrDefault(m => m.CumulativeNet >= 0)?.Month;
}

/// <summary>ЛР 14. Помісячна модель витрат і вигод автоматизації.</summary>
public static class RoiCalculator
{
    public static RoiResult Calculate(RoiInput input, int months = 12)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (months < 1) throw new ArgumentOutOfRangeException(nameof(months));
        if (input.AutomationCoverage is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(input), "AutomationCoverage ∈ [0;1].");

        var result = new List<RoiMonth>(months);
        decimal cumCost = 0, cumBenefit = 0;
        for (var m = 1; m <= months; m++)
        {
            var cost = input.MonthlyInfrastructureCost
                       + input.MonthlyMaintenanceHours * input.HourlyRate
                       + input.ReviewHoursPerCycle * input.RegressionCyclesPerMonth * input.HourlyRate;
            if (m == 1)
                cost += input.InitialDevelopmentHours * input.HourlyRate + input.InitialInfrastructureCost;

            var savedManual = input.ManualRegressionHours * input.AutomationCoverage
                              * input.RegressionCyclesPerMonth * input.HourlyRate;
            var defects = input.DefectsCaughtEarlierPerMonth * input.SavingsPerEarlyDefect;
            var benefit = savedManual + defects;

            cumCost += cost;
            cumBenefit += benefit;
            result.Add(new RoiMonth(m, Math.Round(cost, 2), Math.Round(benefit, 2), Math.Round(cumCost, 2), Math.Round(cumBenefit, 2)));
        }
        return new RoiResult(result);
    }
}
