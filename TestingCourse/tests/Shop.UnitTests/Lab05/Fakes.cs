using Shop.Core.Delivery;

namespace Shop.UnitTests.Lab05;

/// <summary>Fake-годинник: фіксований, але керований момент часу.</summary>
public sealed class FakeClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset UtcNow { get; private set; } = now;
    public void Advance(TimeSpan by) => UtcNow += by;
}

/// <summary>
/// Fake-перевізник без мережі: повертає налаштовану відповідь або кидає налаштовану відмову,
/// а також записує отримані запити (spy), щоб перевірити взаємодію.
/// </summary>
public sealed class FakeCarrierClient : ICarrierClient
{
    private Func<ShipmentRequest, CarrierQuote> _respond = _ => new CarrierQuote(80m, 2);
    public List<ShipmentRequest> Requests { get; } = [];

    public FakeCarrierClient Returns(decimal price, int transitDays)
    {
        _respond = _ => new CarrierQuote(price, transitDays);
        return this;
    }

    public FakeCarrierClient Fails(Exception exception)
    {
        _respond = _ => throw exception;
        return this;
    }

    public Task<CarrierQuote> GetQuoteAsync(ShipmentRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Requests.Add(request);
        return Task.FromResult(_respond(request));
    }
}
