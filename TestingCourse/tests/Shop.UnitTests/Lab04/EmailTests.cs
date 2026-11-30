using Shop.Core.Registration;

namespace Shop.UnitTests.Lab04;

/// <summary>ЛР 4. Табличні дані для валідатора email (ClassData + InlineData).</summary>
public class EmailTests
{
    [Theory]
    [ClassData(typeof(ValidEmails))]
    public void IsValid_AcceptsWellFormedAddresses(string email) => Assert.True(EmailRules.IsValid(email), email);

    [Theory]
    [InlineData("", "email.required")]
    [InlineData("   ", "email.required")]
    [InlineData("student.example.test", "email.format")]
    [InlineData("a@b@example.test", "email.format")]
    [InlineData("@example.test", "email.local_part")]
    [InlineData(".student@example.test", "email.local_part")]
    [InlineData("stu..dent@example.test", "email.local_part")]
    [InlineData("student@localhost", "email.domain")]
    [InlineData("student@-example.test", "email.domain")]
    [InlineData("student@example..test", "email.domain")]
    [InlineData("student@exam_ple.test", "email.domain")]
    [InlineData("stu dent@example.test", "email.whitespace")]
    public void Check_RejectsMalformedAddresses(string email, string expectedCode)
    {
        Assert.Equal(expectedCode, EmailRules.Check(email));
    }

    [Fact]
    public void Check_LocalPartBoundary64Accepted_65Rejected()
    {
        Assert.Null(EmailRules.Check(new string('a', 64) + "@example.test"));
        Assert.Equal("email.local_part", EmailRules.Check(new string('a', 65) + "@example.test"));
    }

    [Fact]
    public void Check_TotalLengthBoundary254Accepted_255Rejected()
    {
        // 64 + 1 + домен; домен складається з міток по ≤63 символи
        static string Build(int total)
        {
            var local = new string('a', 64);
            var domainLength = total - local.Length - 1;          // без '@'
            var last = "test";
            var rest = domainLength - last.Length - 1;          // без останньої крапки
            var labels = new List<string>();
            while (rest > 0)
            {
                var len = Math.Min(63, rest);
                if (rest - len == 1) len--;                      // не лишати мітку з 0 символів
                labels.Add(new string('b', len));
                rest -= len;
                if (rest > 0) rest--;                            // крапка між мітками
            }
            labels.Add(last);
            return $"{local}@{string.Join('.', labels)}";
        }

        var ok = Build(254);
        var tooLong = Build(255);
        Assert.Equal(254, ok.Length);
        Assert.Equal(255, tooLong.Length);
        Assert.Null(EmailRules.Check(ok));
        Assert.Equal("email.too_long", EmailRules.Check(tooLong));
    }

    private sealed class ValidEmails : TheoryData<string>
    {
        public ValidEmails()
        {
            Add("student@example.test");
            Add("first.last@example.test");
            Add("user+tag@sub.example.test");
            Add("UPPER@EXAMPLE.TEST");
            Add("a@b.co");
            Add("user@my-domain.test");
        }
    }
}
