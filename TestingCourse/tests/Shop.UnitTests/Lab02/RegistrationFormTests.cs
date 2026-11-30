using Shop.Core.Registration;

namespace Shop.UnitTests.Lab02;

/// <summary>
/// ЛР 2. Автоматизовані тест-кейси форми реєстрації.
/// Ідентифікатори TC-xx відповідають матриці трасованості у docs/labs/lab02.md.
/// </summary>
public class RegistrationFormTests
{
    private const string Email = "student@example.test";
    private const string Password = "Secure-pass1";

    private static RegistrationForm Valid() => new(Email, Password, Password, AcceptTerms: true);

    [Fact(DisplayName = "TC-01 Валідна форма не має помилок")]
    public void TC01_ValidForm_NoErrors() => Assert.Empty(RegistrationValidator.Validate(Valid()));

    [Theory(DisplayName = "TC-02..TC-04 Email: обов'язкове поле і формат")]
    [InlineData("TC-02", "", "email.required")]
    [InlineData("TC-03", "student.example.test", "email.format")]
    [InlineData("TC-04", "student@localhost", "email.domain")]
    public void InvalidEmail_IsReported(string id, string email, string expected)
    {
        var errors = RegistrationValidator.Validate(Valid() with { Email = email });
        Assert.True(errors.SequenceEqual([expected]), $"{id}: {string.Join(",", errors)}");
    }

    [Theory(DisplayName = "TC-05..TC-09 Пароль: класи еквівалентності та межі")]
    [InlineData("TC-05", "Abcdef1", "password.too_short")]   // 7 — нижня межа − 1
    [InlineData("TC-06", "Abcdefg1", null)]                  // 8 — нижня межа
    [InlineData("TC-07", "12345678", "password.no_letter")]
    [InlineData("TC-08", "Secure pass1", "password.whitespace")]
    [InlineData("TC-09", "", "password.required")]
    public void Password_EquivalenceClasses(string id, string password, string? expected)
    {
        var errors = RegistrationValidator.Validate(Valid() with { Password = password, PasswordConfirmation = password });
        if (expected is null) Assert.Empty(errors);
        else Assert.True(errors.Contains(expected), $"{id}: {string.Join(",", errors)}");
    }

    [Fact(DisplayName = "TC-10 Пароль 64 символи приймається, 65 — ні")]
    public void TC10_PasswordUpperBoundary()
    {
        var p64 = "a" + new string('1', 63);
        var p65 = "a" + new string('1', 64);
        Assert.Empty(RegistrationValidator.Validate(Valid() with { Password = p64, PasswordConfirmation = p64 }));
        Assert.Contains("password.too_long", RegistrationValidator.Validate(Valid() with { Password = p65, PasswordConfirmation = p65 }));
    }

    [Fact(DisplayName = "TC-11 Підтвердження пароля не збігається")]
    public void TC11_ConfirmationMismatch() =>
        Assert.Equal(["password.mismatch"], RegistrationValidator.Validate(Valid() with { PasswordConfirmation = "Secure-pass2" }));

    [Fact(DisplayName = "TC-12 Підтвердження відрізняється лише регістром")]
    public void TC12_ConfirmationIsCaseSensitive() =>
        Assert.Contains("password.mismatch", RegistrationValidator.Validate(Valid() with { PasswordConfirmation = Password.ToUpperInvariant() }));

    [Fact(DisplayName = "TC-13 Пароль містить локальну частину email")]
    public void TC13_PasswordContainsEmailLocalPart()
    {
        const string p = "my-Student-2026";
        Assert.Equal(["password.contains_email"], RegistrationValidator.Validate(Valid() with { Password = p, PasswordConfirmation = p }));
    }

    [Fact(DisplayName = "TC-14 Умови використання не прийнято")]
    public void TC14_TermsNotAccepted() =>
        Assert.Equal(["terms.not_accepted"], RegistrationValidator.Validate(Valid() with { AcceptTerms = false }));

    [Fact(DisplayName = "TC-15 Порожня форма повертає всі помилки одразу")]
    public void TC15_EmptyForm_AllErrors()
    {
        var errors = RegistrationValidator.Validate(new RegistrationForm(null, null, null, false));
        Assert.Equal(["email.required", "password.required", "terms.not_accepted"], errors);
    }

    [Fact(DisplayName = "TC-16 Email у верхньому регістрі приймається")]
    public void TC16_UppercaseEmail() =>
        Assert.Empty(RegistrationValidator.Validate(Valid() with { Email = "STUDENT@EXAMPLE.TEST" }));

    [Fact(DisplayName = "TC-17 Email з пробілом на початку відхиляється")]
    public void TC17_LeadingSpaceInEmail() =>
        Assert.Contains("email.whitespace", RegistrationValidator.Validate(Valid() with { Email = " student@example.test" }));

    [Fact(DisplayName = "TC-18 Кілька незалежних помилок повідомляються разом")]
    public void TC18_MultipleErrors()
    {
        var errors = RegistrationValidator.Validate(new RegistrationForm("bad", "short", "other", false));
        Assert.Equal(["email.format", "password.too_short", "password.mismatch", "terms.not_accepted"], errors);
    }
}
