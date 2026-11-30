namespace Shop.Core.Concurrency;

/// <summary>
/// ЛР 12. НАВМИСНО некоректний лічильник: операція ++ не є атомарною,
/// тому при паралельних викликах частина інкрементів губиться (гонка).
/// </summary>
public sealed class UnsafeOrderNumberGenerator
{
    private int _last;

    public int Next()
    {
        var current = _last;
        Thread.SpinWait(1); // «вікно» гонки: між читанням і записом інший потік може встигнути змінити значення
        _last = current + 1;
        return _last;
    }
}

/// <summary>ЛР 12. Виправлена версія: атомарний інкремент.</summary>
public sealed class SafeOrderNumberGenerator
{
    private int _last;
    public int Next() => Interlocked.Increment(ref _last);
}

/// <summary>
/// ЛР 12. Фонова обробка звіту з непередбачуваною тривалістю (імітує чергу/зовнішній сервіс).
/// Тест, що чекає фіксований час, буде нестабільним; тест, що опитує стан з таймаутом, — стабільним.
/// </summary>
public sealed class ReportJob
{
    private readonly Random _random;
    private volatile bool _completed;

    public ReportJob(Random? random = null) => _random = random ?? Random.Shared;

    public bool IsCompleted => _completed;

    public void Start()
    {
        var durationMs = _random.Next(50, 400);
        _ = Task.Run(async () =>
        {
            await Task.Delay(durationMs).ConfigureAwait(false);
            _completed = true;
        });
    }
}
