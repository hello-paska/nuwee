namespace Shop.Core.Delivery;

/// <summary>Запит до перевізника (зовнішня мережева залежність).</summary>
public sealed record ShipmentRequest(string City, decimal WeightKg, decimal OrderSubtotal, bool Express);

/// <summary>Відповідь перевізника: базова ціна і кількість днів у дорозі.</summary>
public sealed record CarrierQuote(decimal Price, int TransitDays);

/// <summary>
/// Контракт залежності. Реалізація може кинути <see cref="CarrierUnavailableException"/>,
/// <see cref="TimeoutException"/> або <see cref="HttpRequestException"/> — це «очікувані» відмови мережі.
/// </summary>
public interface ICarrierClient
{
    Task<CarrierQuote> GetQuoteAsync(ShipmentRequest request, CancellationToken cancellationToken = default);
}

public sealed class CarrierUnavailableException(string message) : Exception(message);
