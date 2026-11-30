namespace Shop.Core.Registration;

/// <summary>
/// ЛР 2, 4. Правила пароля:
/// довжина 8–64 символи, без пробільних символів, хоча б одна літера.
/// </summary>
public static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxLength = 64;

    public static bool IsValid(string? input) => Check(input) is null;

    /// <summary>Повертає код порушення або null, якщо пароль допустимий.</summary>
    public static string? Check(string? input)
    {
        if (string.IsNullOrEmpty(input)) return "password.required";
        if (input.Length < MinLength) return "password.too_short";
        if (input.Length > MaxLength) return "password.too_long";
        if (input.Any(char.IsWhiteSpace)) return "password.whitespace";
        if (!input.Any(char.IsLetter)) return "password.no_letter";
        return null;
    }
}
