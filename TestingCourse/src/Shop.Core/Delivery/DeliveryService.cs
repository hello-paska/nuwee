namespace Shop.Core.Delivery;

public sealed record DeliveryEstimate(decimal Cost, DateOnly DispatchDate, DateOnly ExpectedDate, bool IsFallback);

public sealed class DeliveryOptions
{
    public decimal FreeShippingThreshold { get; init; } = 1000m;
    public decimal MaxWeightKg { get; init; } = 30m;
    public decimal ExpressMultiplier { get; init; } = 1.5m;
    public decimal FallbackPrice { get; init; } = 120m;
    public int FallbackTransitDays { get; init; } = 3;
    /// <summary>Замовлення, оформлені після цієї години (UTC), відправляються наступного робочого дня.</summary>
    public int CutoffHourUtc { get; init; } = 12;
}

/// <summary>
/// ЛР 5. Бізнес-правила доставки:
/// 1) вага в межах (0; MaxWeightKg];
/// 2) безкоштовна стандартна доставка від FreeShippingThreshold;
/// 3) експрес: ціна × ExpressMultiplier, на 1 день швидше (мінімум 1 день);
/// 4) відправлення — у день замовлення до CutoffHourUtc, інакше наступного дня; вихідні переносяться на понеділок;
/// 5) якщо перевізник недоступний — резервний тариф FallbackPrice і FallbackTransitDays.
/// </summary>
public sealed class DeliveryService(ICarrierClient carrier, IClock clock, DeliveryOptions? options = null)
{
    private readonly DeliveryOptions _options = options ?? new DeliveryOptions();

    public async Task<DeliveryEstimate> EstimateAsync(ShipmentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.City))
            throw new ArgumentException("Місто є обов'язковим.", nameof(request));
        if (request.WeightKg <= 0 || request.WeightKg > _options.MaxWeightKg)
            throw new ArgumentOutOfRangeException(nameof(request), request.WeightKg, "Недопустима вага посилки.");
        if (request.OrderSubtotal < 0)
            throw new ArgumentOutOfRangeException(nameof(request), request.OrderSubtotal, "Сума замовлення не може бути від'ємною.");

        var dispatch = DispatchDate(clock.UtcNow);
        var freeShipping = !request.Express && request.OrderSubtotal >= _options.FreeShippingThreshold;

        CarrierQuote quote;
        try
        {
            quote = await carrier.GetQuoteAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is CarrierUnavailableException or TimeoutException or HttpRequestException)
        {
            var fallbackCost = freeShipping ? 0m : _options.FallbackPrice;
            return new DeliveryEstimate(fallbackCost, dispatch, dispatch.AddDays(_options.FallbackTransitDays), IsFallback: true);
        }

        if (quote.Price < 0 || quote.TransitDays < 0)
            throw new InvalidOperationException($"Перевізник повернув некоректну відповідь: {quote}.");

        var cost = quote.Price;
        var transit = quote.TransitDays;
        if (request.Express)
        {
            cost = Math.Round(cost * _options.ExpressMultiplier, 2, MidpointRounding.AwayFromZero);
            transit = Math.Max(1, transit - 1);
        }
        if (freeShipping) cost = 0m;

        return new DeliveryEstimate(cost, dispatch, dispatch.AddDays(transit), IsFallback: false);
    }

    private DateOnly DispatchDate(DateTimeOffset nowUtc)
    {
        var utc = nowUtc.ToUniversalTime();
        var date = DateOnly.FromDateTime(utc.UtcDateTime);
        if (utc.Hour >= _options.CutoffHourUtc) date = date.AddDays(1);
        return date.DayOfWeek switch
        {
            DayOfWeek.Saturday => date.AddDays(2),
            DayOfWeek.Sunday => date.AddDays(1),
            _ => date,
        };
    }
}
