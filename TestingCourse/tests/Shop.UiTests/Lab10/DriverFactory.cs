using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace Shop.UiTests.Lab10;

/// <summary>
/// Створення ChromeDriver. Порядок пошуку драйвера:
/// 1) CHROMEDRIVER_PATH — шлях до каталогу з chromedriver;
/// 2) CHROMEWEBDRIVER — змінна, яку задають раннери GitHub Actions;
/// 3) Selenium Manager (автоматичне завантаження сумісного драйвера).
/// </summary>
public static class DriverFactory
{
    public static IWebDriver CreateChrome()
    {
        var options = new ChromeOptions();
        if (Environment.GetEnvironmentVariable("HEADED") != "1") options.AddArgument("--headless=new");
        options.AddArguments("--no-sandbox", "--disable-dev-shm-usage", "--window-size=1280,900");
        var binary = Environment.GetEnvironmentVariable("CHROME_BINARY");
        if (!string.IsNullOrEmpty(binary)) options.BinaryLocation = binary;

        var driverDir = Environment.GetEnvironmentVariable("CHROMEDRIVER_PATH")
                        ?? Environment.GetEnvironmentVariable("CHROMEWEBDRIVER");
        var service = string.IsNullOrEmpty(driverDir)
            ? ChromeDriverService.CreateDefaultService()
            : ChromeDriverService.CreateDefaultService(driverDir);
        service.SuppressInitialDiagnosticInformation = true;

        var driver = new ChromeDriver(service, options, TimeSpan.FromSeconds(60));
        driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero; // лише явні очікування, без змішування з неявними
        return driver;
    }
}
