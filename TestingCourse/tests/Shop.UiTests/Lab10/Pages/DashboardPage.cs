using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace Shop.UiTests.Lab10.Pages;

public sealed class DashboardPage(IWebDriver driver)
{
    private static readonly By Heading = By.TagName("h1");
    private static readonly By Greeting = By.Id("greeting");
    private static readonly By SignOutButton = By.XPath("//button[normalize-space()='Sign out']");

    private readonly WebDriverWait _wait = new(driver, TimeSpan.FromSeconds(10));

    public DashboardPage WaitUntilLoaded()
    {
        _wait.Until(d => d.FindElement(Heading).Text == "Dashboard");
        return this;
    }

    public string HeadingText => driver.FindElement(Heading).Text;

    /// <summary>Явне очікування асинхронного вмісту: чекаємо конкретний стан, а не фіксований час.</summary>
    public string WaitForGreeting()
    {
        _wait.Until(d => d.FindElement(Greeting).Text.StartsWith("Welcome", StringComparison.Ordinal));
        return driver.FindElement(Greeting).Text;
    }

    public LoginPage SignOut(Uri baseUrl)
    {
        driver.FindElement(SignOutButton).Click();
        return new LoginPage(driver, baseUrl).WaitUntilLoaded();
    }
}
