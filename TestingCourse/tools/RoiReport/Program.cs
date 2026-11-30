// ЛР 14. Генерує таблиці моделі окупності у форматі Markdown:
//   dotnet run --project tools/RoiReport > docs/evidence/lab14-roi.md
using System.Globalization;
using Shop.Core.Economics;

var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
culture.NumberFormat.NumberGroupSeparator = "\u00A0";   // 165 700 — як прийнято в українських документах
culture.NumberFormat.PercentGroupSeparator = "\u00A0";
CultureInfo.CurrentCulture = culture;

// Базовий сценарій: інтернет-магазин, команда 4 розробники + 1 QA, реліз щотижня.
var baseline = new RoiInput
{
    HourlyRate = 600m,                     // грн/год, повна вартість години інженера
    InitialDevelopmentHours = 240m,        // каркас, перші ~150 тестів, CI (≈ 1,5 місяця одного інженера)
    InitialInfrastructureCost = 6_000m,    // налаштування раннерів, тестової БД
    MonthlyInfrastructureCost = 2_500m,    // CI-хвилини, сховище артефактів
    MonthlyMaintenanceHours = 16m,         // ремонт тестів, оновлення локаторів, аналіз flaky
    ManualRegressionHours = 24m,           // ручний регрес за цикл
    RegressionCyclesPerMonth = 4,          // щотижневі релізи
    AutomationCoverage = 0.6m,             // 60 % регресу автоматизовано
    ReviewHoursPerCycle = 1.5m,            // розбір результатів прогону
    DefectsCaughtEarlierPerMonth = 2m,     // дефекти, знайдені до релізу завдяки CI
    SavingsPerEarlyDefect = 3_000m,        // різниця вартості виправлення до/після релізу
};

Print("Базовий сценарій", baseline);

Console.WriteLine("## Аналіз чутливості (12 місяців)\n");
Console.WriteLine("| Параметр | Значення | Витрати, грн | Вигода, грн | Чиста вигода, грн | ROI | Окупність, міс |");
Console.WriteLine("|---|---|---:|---:|---:|---:|---:|");
Row("Базовий сценарій", "—", baseline);
Row("Покриття регресу", "30 %", baseline with { AutomationCoverage = 0.3m });
Row("Покриття регресу", "80 %", baseline with { AutomationCoverage = 0.8m });
Row("Циклів регресу/міс", "1 (щомісячні релізи)", baseline with { RegressionCyclesPerMonth = 1 });
Row("Циклів регресу/міс", "8 (2 релізи/тиждень)", baseline with { RegressionCyclesPerMonth = 8 });
Row("Підтримка, год/міс", "40 (нестабільний UI)", baseline with { MonthlyMaintenanceHours = 40m });
Row("Початкова розробка, год", "400", baseline with { InitialDevelopmentHours = 400m });
Row("Дефекти, знайдені раніше", "0 (не враховувати)", baseline with { DefectsCaughtEarlierPerMonth = 0m });
Row("Песимістичний", "30 %, 1 цикл, 40 год підтримки, 0 дефектів",
    baseline with { AutomationCoverage = 0.3m, RegressionCyclesPerMonth = 1, MonthlyMaintenanceHours = 40m, DefectsCaughtEarlierPerMonth = 0m });

// Точка беззбитковості за покриттям: мінімальне покриття, за якого ROI ≥ 0 за 12 міс.
var breakEven = Enumerable.Range(0, 101).Select(p => p / 100m)
    .FirstOrDefault(c => RoiCalculator.Calculate(baseline with { AutomationCoverage = c }).Roi >= 0, -1m);
Console.WriteLine($"\nМінімальне покриття регресу, за якого автоматизація окупається за 12 місяців (решта параметрів базові): **{breakEven:P0}**.");

static void Print(string title, RoiInput input)
{
    var r = RoiCalculator.Calculate(input);
    Console.WriteLine($"## {title}\n");
    Console.WriteLine("| Місяць | Витрати | Вигода | Накопичені витрати | Накопичена вигода | Накопичений результат |");
    Console.WriteLine("|---:|---:|---:|---:|---:|---:|");
    foreach (var m in r.Months)
        Console.WriteLine($"| {m.Month} | {m.Cost:N0} | {m.Benefit:N0} | {m.CumulativeCost:N0} | {m.CumulativeBenefit:N0} | {m.CumulativeNet:N0} |");
    Console.WriteLine($"\n**Разом за 12 міс.:** витрати {r.TotalCost:N0} грн, вигода {r.TotalBenefit:N0} грн, " +
                      $"чиста вигода {r.NetBenefit:N0} грн, ROI = {r.Roi:P0}, окупність — {(r.PaybackMonth is { } p ? $"{p}-й місяць" : "не досягнута")}.\n");
}

static void Row(string name, string value, RoiInput input)
{
    var r = RoiCalculator.Calculate(input);
    Console.WriteLine($"| {name} | {value} | {r.TotalCost:N0} | {r.TotalBenefit:N0} | {r.NetBenefit:N0} | {r.Roi:P0} | {(r.PaybackMonth?.ToString() ?? "—")} |");
}
