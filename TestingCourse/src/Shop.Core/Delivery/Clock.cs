namespace Shop.Core.Delivery;

/// <summary>Абстракція часу: дозволяє тестам підставляти фіксований момент.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
