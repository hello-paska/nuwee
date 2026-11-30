using Shop.Core.Delivery;

namespace Shop.UnitTests.Lab05;

/// <summary>ЛР 5. Перевірка бізнес-правил доставки без реальних мережевих викликів.</summary>
public class DeliveryServiceTests
{
    // Понеділок, 05.10.2026, 09:00 UTC — до cut-off
    private static readonly DateTimeOffset MondayMorning = new(2026, 10, 5, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeCarrierClient _carrier = new();

    private DeliveryService Create(DateTimeOffset? now = null) => new(_carrier, new FakeClock(now ?? MondayMorning));

    private static ShipmentRequest Request(decimal subtotal = 500m, bool express = false, decimal weight = 2m) =>
        new("Рівне", weight, subtotal, express);

    [Fact]
    public async Task Standard_UsesCarrierPriceAndTransit()
    {
        _carrier.Returns(price: 80m, transitDays: 2);

        var result = await Create().EstimateAsync(Request());

        Assert.Equal(new DeliveryEstimate(80m, new DateOnly(2026, 10, 5), new DateOnly(2026, 10, 7), IsFallback: false), result);
        Assert.Single(_carrier.Requests);
    }

    [Theory]
    [InlineData(999.99, 80)]  // межа − 1 коп.
    [InlineData(1000, 0)]     // рівно межа
    [InlineData(1500, 0)]
    public async Task FreeShipping_FromThreshold(decimal subtotal, decimal expectedCost)
    {
        _carrier.Returns(80m, 2);
        var result = await Create().EstimateAsync(Request(subtotal));
        Assert.Equal(expectedCost, result.Cost);
    }

    [Fact]
    public async Task Express_CostsMoreAndIsOneDayFaster_EvenAboveThreshold()
    {
        _carrier.Returns(80m, 3);
        var result = await Create().EstimateAsync(Request(subtotal: 2000m, express: true));
        Assert.Equal(120m, result.Cost);
        Assert.Equal(new DateOnly(2026, 10, 7), result.ExpectedDate);
    }

    [Fact]
    public async Task Express_NeverFasterThanOneDay()
    {
        _carrier.Returns(80m, 1);
        var result = await Create().EstimateAsync(Request(express: true));
        Assert.Equal(new DateOnly(2026, 10, 6), result.ExpectedDate);
    }

    [Theory]
    [InlineData("2026-10-05T11:59:59Z", "2026-10-05")] // до cut-off — того ж дня
    [InlineData("2026-10-05T12:00:00Z", "2026-10-06")] // рівно cut-off — наступного дня
    [InlineData("2026-10-09T13:00:00Z", "2026-10-12")] // п'ятниця після cut-off → понеділок
    [InlineData("2026-10-10T08:00:00Z", "2026-10-12")] // субота → понеділок
    [InlineData("2026-10-11T08:00:00Z", "2026-10-12")] // неділя → понеділок
    public async Task DispatchDate_RespectsCutoffAndWeekends(string nowUtc, string expectedDispatch)
    {
        _carrier.Returns(80m, 2);
        var result = await Create(DateTimeOffset.Parse(nowUtc)).EstimateAsync(Request());
        Assert.Equal(DateOnly.Parse(expectedDispatch), result.DispatchDate);
    }

    public static TheoryData<Exception> NetworkFailures => new()
    {
        new CarrierUnavailableException("503 Service Unavailable"),
        new TimeoutException("carrier timeout"),
        new HttpRequestException("connection refused"),
    };

    [Theory]
    [MemberData(nameof(NetworkFailures))]
    public async Task CarrierFailure_FallsBackToFlatRate(Exception failure)
    {
        _carrier.Fails(failure);
        var result = await Create().EstimateAsync(Request());
        Assert.True(result.IsFallback);
        Assert.Equal(120m, result.Cost);
        Assert.Equal(new DateOnly(2026, 10, 8), result.ExpectedDate);
    }

    [Fact]
    public async Task CarrierFailure_KeepsFreeShippingPromise()
    {
        _carrier.Fails(new TimeoutException());
        var result = await Create().EstimateAsync(Request(subtotal: 1000m));
        Assert.True(result.IsFallback);
        Assert.Equal(0m, result.Cost);
    }

    [Fact]
    public async Task UnexpectedCarrierBug_IsNotHiddenByFallback()
    {
        _carrier.Fails(new NullReferenceException("bug in client"));
        await Assert.ThrowsAsync<NullReferenceException>(() => Create().EstimateAsync(Request()));
    }

    [Fact]
    public async Task InvalidCarrierResponse_IsRejected()
    {
        _carrier.Returns(-1m, 2);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().EstimateAsync(Request()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(30.01)]
    public async Task InvalidWeight_IsRejectedBeforeCallingCarrier(decimal weight)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Create().EstimateAsync(Request(weight: weight)));
        Assert.Empty(_carrier.Requests);
    }

    [Fact]
    public async Task MaxWeight_IsAccepted()
    {
        var result = await Create().EstimateAsync(Request(weight: 30m));
        Assert.False(result.IsFallback);
    }

    [Fact]
    public async Task EmptyCity_IsRejected()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Create().EstimateAsync(new ShipmentRequest(" ", 1m, 100m, false)));
        Assert.Empty(_carrier.Requests);
    }

    [Fact]
    public async Task Cancellation_IsPropagated()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => Create().EstimateAsync(Request(), cts.Token));
    }
}
