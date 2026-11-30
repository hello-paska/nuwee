namespace Shop.Core.Pricing;

/// <summary>ЛР 3. Розрахунок кінцевої ціни зі знижкою.</summary>
public static class Pricing
{
    /// <param name="price">Ціна до знижки, не від'ємна.</param>
    /// <param name="discount">Частка знижки в діапазоні [0; 1].</param>
    /// <returns>Ціна після знижки, округлена до копійок (банківське округлення .NET замінено на звичайне).</returns>
    public static decimal Final(decimal price, decimal discount)
    {
        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price), price, "Ціна не може бути від'ємною.");
        if (discount is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(discount), discount, "Знижка має бути в межах від 0 до 1.");

        return Math.Round(price * (1 - discount), 2, MidpointRounding.AwayFromZero);
    }
}
