using OpenQA.Selenium;
using Shop.UiTests.Infrastructure;
using Shop.UiTests.Lab10.Pages;
using Shop.Web;
using Xunit.Abstractions;

namespace Shop.UiTests.Lab10;

/// <summary>
/// ЛР 10. Логін і перевірка відмови через WebDriver з Page Object.
/// Якщо сумісний драйвер недоступний, тести пропускаються з поясненням,
/// крім середовищ з REQUIRE_SELENIUM=1 (CI), де це вважається помилкою.
/// </summary>
[Collection(UiCollection.Name)]
[Trait("Category", "UI")]
public sealed class SeleniumLoginTests : IDisposable
{
    private readonly LiveServerFixture _server;
    private readonly ITestOutputHelper _output;
    private readonly IWebDriver? _driver;
    private readonly string? _driverError;

    public SeleniumLoginTests(LiveServerFixture server, ITestOutputHelper output)
    {
        _server = server;
        _output = output;
        try
        {
            _driver = DriverFactory.CreateChrome();
        }
        catch (Exception ex) when (Environment.GetEnvironmentVariable("REQUIRE_SELENIUM") != "1")
        {
            _driverError = ex.GetType().Name + ": " + ex.Message.Split('\n')[0];
        }
    }

    private IWebDriver Driver
    {
        get
        {
            Skip.If(_driver is null, $"ChromeDriver недоступний: {_driverError}");
            return _driver!;
        }
    }

    private LoginPage LoginPage => new(Driver, _server.BaseUrl);

    [SkippableFact]
    public void ValidLogin_OpensDashboard_WithGreeting()
    {
        var dashboard = LoginPage.Open().LoginAs(ShopApp.DemoEmail, ShopApp.DemoPassword);

        Assert.Equal("Dashboard", dashboard.HeadingText);
        Assert.Equal($"Welcome, {ShopApp.DemoEmail}", dashboard.WaitForGreeting());
    }

    [SkippableTheory]
    [InlineData("student@example.test", "wrong-password", "Invalid email or password")]
    [InlineData("", "", "Email and password are required")]
    public void InvalidLogin_ShowsError_AndDoesNotLeakPassword(string email, string password, string expected)
    {
        var page = LoginPage.Open().LoginExpectingError(email, password);

        Assert.Equal(expected, page.ErrorMessage);
        Assert.Equal("/login", page.CurrentPath);
        Assert.Equal("", page.PasswordValue);
    }

    [SkippableFact]
    public void SignOut_ReturnsToLogin()
    {
        var login = LoginPage.Open().LoginAs(ShopApp.DemoEmail, ShopApp.DemoPassword).SignOut(_server.BaseUrl);
        Assert.Equal("/login", login.CurrentPath);
    }

    public void Dispose()
    {
        if (_driver is null) return;
        try
        {
            // Діагностика: скриншот і HTML останнього стану сторінки
            var png = Artifacts.PathFor("selenium", "png");
            ((ITakesScreenshot)_driver).GetScreenshot().SaveAsFile(png);
            File.WriteAllText(Path.ChangeExtension(png, ".html"), _driver.PageSource);
            _output.WriteLine($"Screenshot: {png}");
        }
        catch (WebDriverException) { /* браузер міг уже закритися */ }
        _driver.Quit();
    }
}
