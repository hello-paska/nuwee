namespace Shop.Core.Registration;

/// <summary>
/// ЛР 2, 4. Спрощена структурна перевірка email:
/// рівно один '@', локальна частина 1–64 символи, домен з принаймні однією крапкою,
/// мітки домену 1–63 символи з латинських літер, цифр і дефіса (не на краях), загальна довжина ≤ 254.
/// </summary>
public static class EmailRules
{
    public const int MaxLength = 254;
    public const int MaxLocalLength = 64;

    public static bool IsValid(string? input) => Check(input) is null;

    public static string? Check(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "email.required";
        if (input.Length > MaxLength) return "email.too_long";
        if (input.Any(char.IsWhiteSpace)) return "email.whitespace";

        var parts = input.Split('@');
        if (parts.Length != 2) return "email.format";

        var (local, domain) = (parts[0], parts[1]);
        if (local.Length is 0 or > MaxLocalLength) return "email.local_part";
        if (local.StartsWith('.') || local.EndsWith('.') || local.Contains("..")) return "email.local_part";

        var labels = domain.Split('.');
        if (labels.Length < 2) return "email.domain";
        foreach (var label in labels)
        {
            if (label.Length is 0 or > 63) return "email.domain";
            if (label.StartsWith('-') || label.EndsWith('-')) return "email.domain";
            if (!label.All(c => c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '-'))
                return "email.domain";
        }
        return null;
    }
}
