namespace Shop.Core.Registration;

public sealed record RegistrationForm(string? Email, string? Password, string? PasswordConfirmation, bool AcceptTerms);

/// <summary>ЛР 2. Валідатор форми реєстрації, що повертає всі знайдені порушення.</summary>
public static class RegistrationValidator
{
    public static IReadOnlyList<string> Validate(RegistrationForm form)
    {
        ArgumentNullException.ThrowIfNull(form);
        var errors = new List<string>();

        if (EmailRules.Check(form.Email) is { } emailError) errors.Add(emailError);
        if (PasswordRules.Check(form.Password) is { } passwordError) errors.Add(passwordError);
        if (form.Password is not null && form.Password != form.PasswordConfirmation)
            errors.Add("password.mismatch");
        if (form.Password is not null && form.Email is not null &&
            form.Password.Contains(form.Email.Split('@')[0], StringComparison.OrdinalIgnoreCase) &&
            form.Email.Split('@')[0].Length >= 3)
            errors.Add("password.contains_email");
        if (!form.AcceptTerms) errors.Add("terms.not_accepted");

        return errors;
    }
}
