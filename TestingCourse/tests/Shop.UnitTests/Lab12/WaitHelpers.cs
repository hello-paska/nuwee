namespace Shop.UnitTests.Lab12;

/// <summary>Опитування умови з таймаутом замість фіксованої паузи (фрагмент з методички).</summary>
public static class WaitHelpers
{
    public static async Task WaitUntil(Func<Task<bool>> condition, TimeSpan timeout, TimeSpan? pollInterval = null)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (await condition()) return;
            await Task.Delay(pollInterval ?? TimeSpan.FromMilliseconds(100));
        }
        throw new TimeoutException($"Expected condition was not observed within {timeout.TotalMilliseconds} ms.");
    }

    public static Task WaitUntil(Func<bool> condition, TimeSpan timeout) =>
        WaitUntil(() => Task.FromResult(condition()), timeout, TimeSpan.FromMilliseconds(20));
}

/// <summary>
/// Нестабільні тести-«експонати» вмикаються лише змінною середовища RUN_FLAKY_DEMO=1,
/// щоб не ламати звичайний прогін і CI.
/// </summary>
public sealed class FlakyDemoFactAttribute : FactAttribute
{
    public FlakyDemoFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("RUN_FLAKY_DEMO") != "1")
            Skip = "Демонстрація flaky-тесту: запуск з RUN_FLAKY_DEMO=1 (див. scripts/repeat-tests.sh).";
    }
}
