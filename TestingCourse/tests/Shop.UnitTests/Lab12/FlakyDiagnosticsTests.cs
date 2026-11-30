using Shop.Core.Concurrency;

namespace Shop.UnitTests.Lab12;

/// <summary>
/// ЛР 12. Пари «нестабільний тест → стабільна реалізація».
/// Статистику повторів наведено в docs/labs/lab12.md.
/// </summary>
[Trait("Category", "Lab12")]
public class FlakyDiagnosticsTests
{
    // ---------- Причина 1: фіксована пауза замість очікування умови ----------

    [FlakyDemoFact]
    [Trait("Kind", "Flaky")]
    public void Flaky_FixedSleep_AssumesJobFinishesIn200ms()
    {
        var job = new ReportJob();
        job.Start();
        Thread.Sleep(200);                    // ❌ «магічне» число: робота триває 50–400 мс
        Assert.True(job.IsCompleted);
    }

    [Fact]
    [Trait("Kind", "Stable")]
    public async Task Stable_WaitUntil_PollsConditionWithTimeout()
    {
        var job = new ReportJob();
        job.Start();
        await WaitHelpers.WaitUntil(() => job.IsCompleted, TimeSpan.FromSeconds(5)); // ✅ чекаємо стану, а не часу
        Assert.True(job.IsCompleted);
    }

    // ---------- Причина 2: гонка даних у продуктовому коді ----------

    [FlakyDemoFact]
    [Trait("Kind", "Flaky")]
    public void Flaky_Race_UnsafeGeneratorProducesDuplicates()
    {
        var generator = new UnsafeOrderNumberGenerator();
        var numbers = new int[200];
        Parallel.For(0, numbers.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => numbers[i] = generator.Next());
        Assert.Equal(numbers.Length, numbers.Distinct().Count()); // ❌ іноді проходить, іноді — ні
    }

    [Fact]
    [Trait("Kind", "Stable")]
    public void Stable_Race_SafeGeneratorIsUnique()
    {
        var generator = new SafeOrderNumberGenerator();
        var numbers = new int[10_000];
        Parallel.For(0, numbers.Length, i => numbers[i] = generator.Next());
        Assert.Equal(numbers.Length, numbers.Distinct().Count());
        Assert.Equal(numbers.Length, numbers.Max());
    }

    // ---------- Причина 3: спільний статичний стан між тестами ----------

    internal static class SharedSettings
    {
        public static decimal DiscountRate; // ❌ глобальний змінюваний стан
    }

    [Fact]
    [Trait("Kind", "Stable")]
    public void Stable_SharedState_ValueIsPassedExplicitly()
    {
        const decimal rate = 0.10m;           // ✅ дані належать тесту
        Assert.Equal(90m, 100m * (1 - rate));
    }
}

/// <summary>
/// «Спільний стан»: два класи xUnit = дві тестові колекції, які за замовчуванням виконуються паралельно
/// і змінюють одне статичне поле.
/// </summary>
[Trait("Category", "Lab12")]
public class FlakySharedStateTests
{
    [FlakyDemoFact]
    [Trait("Kind", "Flaky")]
    public async Task Flaky_SharedState_A_Sets10Percent()
    {
        FlakyDiagnosticsTests.SharedSettings.DiscountRate = 0.10m;
        await Task.Delay(Random.Shared.Next(1, 30));
        Assert.Equal(90m, 100m * (1 - FlakyDiagnosticsTests.SharedSettings.DiscountRate));
    }
}

[Trait("Category", "Lab12")]
public class FlakySharedStateNeighbourTests
{
    [FlakyDemoFact]
    [Trait("Kind", "Flaky")]
    public async Task Flaky_SharedState_B_Sets20Percent()
    {
        FlakyDiagnosticsTests.SharedSettings.DiscountRate = 0.20m;
        await Task.Delay(Random.Shared.Next(1, 30));
        Assert.Equal(80m, 100m * (1 - FlakyDiagnosticsTests.SharedSettings.DiscountRate));
    }
}
