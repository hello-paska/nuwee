namespace Shop.Core.Delivery;

/// <summary>Приклад з ЛР 5: перевірка терміну дії токена відстеження посилки.</summary>
public sealed class TokenService(IClock clock)
{
    public bool IsExpired(DateTimeOffset expiresAt) => expiresAt <= clock.UtcNow;
}
