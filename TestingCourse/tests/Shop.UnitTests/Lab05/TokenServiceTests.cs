using Shop.Core.Delivery;

namespace Shop.UnitTests.Lab05;

/// <summary>Приклад з методички: термін дії токена з підставленим годинником.</summary>
public class TokenServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Expiration_UsesInjectedClock()
    {
        var clock = new FakeClock(Now);
        var service = new TokenService(clock);
        Assert.True(service.IsExpired(new DateTimeOffset(2026, 9, 30, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void Token_ExpiringExactlyNow_IsExpired() => Assert.True(new TokenService(new FakeClock(Now)).IsExpired(Now));

    [Fact]
    public void Token_BecomesExpired_WhenTimeAdvances()
    {
        var clock = new FakeClock(Now);
        var service = new TokenService(clock);
        var expiresAt = Now.AddMinutes(30);

        Assert.False(service.IsExpired(expiresAt));
        clock.Advance(TimeSpan.FromMinutes(31));
        Assert.True(service.IsExpired(expiresAt));
    }
}
