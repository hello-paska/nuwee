using Microsoft.Playwright;
using Shop.UiTests.Infrastructure;
using Shop.Web;
using Xunit.Abstractions;

namespace Shop.UiTests.Lab09;

/// <summary>
/// ЛР 9. Браузерний сценарій входу на Playwright з рольовими локаторами, auto-waiting і trace.
/// Кожен тест отримує новий BrowserContext (ізольовані cookies/сховище); trace зберігається завжди,
/// а у звіт додається шлях до нього (відкрити: pwsh playwright.ps1 show-trace &lt;файл&gt;).
/// </summary>
[Collection(UiCollection.Name)]
[Trait("Category", "UI")]
public sealed class PlaywrightLoginTests(LiveServerFixture server, ITestOutputHelper output) : IAsyncLifetime
{
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private IBrowserContext _context = null!;
    private IPage _page = null!;
    private string _testName = "test";

    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        // Локально можна вказати власний Chromium: PLAYWRIGHT_CHROMIUM_EXECUTABLE=/path/to/chrome
        var executable = Environment.GetEnvironmentVariable("PLAYWRIGHT_CHROMIUM_EXECUTABLE");
        _browser = await _playwright.Chromium.LaunchAsync(new()
        {
            Headless = Environment.GetEnvironmentVariable("HEADED") != "1",
            ExecutablePath = string.IsNullOrEmpty(executable) ? null : executable,
        });
        _context = await _browser.NewContextAsync(new() { BaseURL = server.BaseUrl.ToString() });
        _context.SetDefaultTimeout(5_000);
        await _context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true, Sources = false });
        _page = await _context.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        var trace = Artifacts.PathFor(_testName, "trace.zip");
        await _context.Tracing.StopAsync(new() { Path = trace });
        output.WriteLine($"Playwright trace: {trace}");
        await _context.DisposeAsync();
        await _browser.DisposeAsync();
        _playwright.Dispose();
    }

    [Fact]
    public async Task Login_ShowsDashboard()
    {
        _testName = nameof(Login_ShowsDashboard);
        await _page.GotoAsync("/login");
        await _page.GetByLabel("Email").FillAsync(ShopApp.DemoEmail);
        await _page.GetByLabel("Password").FillAsync(ShopApp.DemoPassword);
        await _page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();

        await Assertions.Expect(_page.GetByRole(AriaRole.Heading, new() { Name = "Dashboard" })).ToBeVisibleAsync();
        await Assertions.Expect(_page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/dashboard$"));
    }

    [Fact]
    public async Task Dashboard_GreetingAppearsAfterAsyncLoad()
    {
        _testName = nameof(Dashboard_GreetingAppearsAfterAsyncLoad);
        await LoginAsync();
        // Привітання підвантажується fetch-запитом із випадковою затримкою 0–600 мс.
        // Web-first assertion сам повторює перевірку до таймауту — без Thread.Sleep.
        await Assertions.Expect(_page.Locator("#greeting")).ToHaveTextAsync($"Welcome, {ShopApp.DemoEmail}");
    }

    [Theory]
    [InlineData("student@example.test", "wrong-password", "Invalid email or password")]
    [InlineData("nobody@example.test", "demo-password", "Invalid email or password")]
    [InlineData("", "", "Email and password are required")]
    public async Task Login_WithBadCredentials_ShowsAlertAndStaysOnLogin(string email, string password, string message)
    {
        _testName = $"{nameof(Login_WithBadCredentials_ShowsAlertAndStaysOnLogin)}-{message.Length}-{email.Length}";
        await _page.GotoAsync("/login");
        await _page.GetByLabel("Email").FillAsync(email);
        await _page.GetByLabel("Password").FillAsync(password);
        await _page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();

        await Assertions.Expect(_page.GetByRole(AriaRole.Alert)).ToHaveTextAsync(message);
        await Assertions.Expect(_page.GetByRole(AriaRole.Heading, new() { Name = "Sign in" })).ToBeVisibleAsync();
        await Assertions.Expect(_page.GetByLabel("Password")).ToBeEmptyAsync(); // пароль не повертається у форму
    }

    [Fact]
    public async Task Dashboard_WithoutLogin_RedirectsToLogin()
    {
        _testName = nameof(Dashboard_WithoutLogin_RedirectsToLogin);
        await _page.GotoAsync("/dashboard");
        await Assertions.Expect(_page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/login"));
    }

    [Fact]
    public async Task SignOut_ReturnsToLogin_AndProtectsDashboard()
    {
        _testName = nameof(SignOut_ReturnsToLogin_AndProtectsDashboard);
        await LoginAsync();
        await _page.GetByRole(AriaRole.Button, new() { Name = "Sign out" }).ClickAsync();
        await Assertions.Expect(_page.GetByRole(AriaRole.Heading, new() { Name = "Sign in" })).ToBeVisibleAsync();

        await _page.GotoAsync("/dashboard");
        await Assertions.Expect(_page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/login"));
    }

    private async Task LoginAsync()
    {
        await _page.GotoAsync("/login");
        await _page.GetByLabel("Email").FillAsync(ShopApp.DemoEmail);
        await _page.GetByLabel("Password").FillAsync(ShopApp.DemoPassword);
        await _page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();
        await Assertions.Expect(_page.GetByRole(AriaRole.Heading, new() { Name = "Dashboard" })).ToBeVisibleAsync();
    }
}
