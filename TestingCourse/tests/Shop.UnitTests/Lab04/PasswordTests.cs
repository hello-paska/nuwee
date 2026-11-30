using Shop.Core.Registration;

namespace Shop.UnitTests.Lab04;

/// <summary>ЛР 4. Параметризовані сценарії для валідатора пароля.</summary>
public class PasswordTests
{
    [Theory]
    [InlineData("abcd", false)]          // з методички: занадто короткий
    [InlineData("correct-pass", true)]   // з методички: допустимий
    [InlineData("", false)]              // з методички: порожній
    [InlineData(null, false)]            // відсутнє значення
    [InlineData("abcdefg", false)]       // 7 символів — межа MinLength-1
    [InlineData("abcdefgh", true)]       // 8 символів — межа MinLength
    [InlineData("abcdefghi", true)]      // MinLength+1
    [InlineData("12345678", false)]      // без літер
    [InlineData("пароль-123", true)]     // кирилиця — це теж літери
    [InlineData("pass word1", false)]    // пробіл усередині
    [InlineData("password\t1", false)]   // табуляція
    [InlineData("        ", false)]      // лише пробіли
    public void ValidatePassword_ReturnsExpected(string? input, bool expected)
    {
        Assert.Equal(expected, PasswordRules.IsValid(input));
    }

    public static TheoryData<int, bool> LengthBoundaries => new()
    {
        { PasswordRules.MaxLength - 1, true },
        { PasswordRules.MaxLength, true },
        { PasswordRules.MaxLength + 1, false },
    };

    [Theory]
    [MemberData(nameof(LengthBoundaries))]
    public void ValidatePassword_UpperLengthBoundary(int length, bool expected)
    {
        var input = new string('a', length);
        Assert.Equal(expected, PasswordRules.IsValid(input));
    }

    [Theory]
    [InlineData("", "password.required")]
    [InlineData("short1", "password.too_short")]
    [InlineData("12345678", "password.no_letter")]
    [InlineData("with space", "password.whitespace")]
    public void Check_ReturnsPreciseErrorCode(string input, string expectedCode)
    {
        Assert.Equal(expectedCode, PasswordRules.Check(input));
    }
}
