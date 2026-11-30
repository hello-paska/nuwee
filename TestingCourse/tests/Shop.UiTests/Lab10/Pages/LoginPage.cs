using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace Shop.UiTests.Lab10.Pages;

/// <summary>
/// Page Object сторінки входу. Тест працює з наміром («увійти як…»), а не з локаторами.
/// Усі локатори — в одному місці; зміна розмітки виправляється тут, а не в кожному тесті.
/// </summary>
public sealed class LoginPage(IWebDriver driver, Uri baseUrl)
{
    private static readonly By EmailInput = By.Id("email");
    private static readonly By PasswordInput = By.Id("password");
    private static readonly By SubmitButton = By.CssSelector("button[type=submit]");
    private static readonly By ErrorAlert = By.CssSelector("[role=alert]");
    private static readonly By Heading = By.TagName("h1");

    private readonly WebDriverWait _wait = new(driver, TimeSpan.FromSeconds(10));

    public LoginPage Open()
    {
        driver.Navigate().GoToUrl(new Uri(baseUrl, "/login"));
        return WaitUntilLoaded();
    }

    public LoginPage WaitUntilLoaded()
    {
        _wait.Until(d => d.FindElement(Heading).Text == "Sign in");
        return this;
    }

    public LoginPage TypeEmail(string email) => Type(EmailInput, email);
    public LoginPage TypePassword(string password) => Type(PasswordInput, password);

    public DashboardPage LoginAs(string email, string password)
    {
        TypeEmail(email).TypePassword(password).Submit();
        return new DashboardPage(driver).WaitUntilLoaded();
    }

    public LoginPage LoginExpectingError(string email, string password)
    {
        TypeEmail(email).TypePassword(password).Submit();
        _wait.Until(d => d.FindElements(ErrorAlert).Count > 0);
        return this;
    }

    public string ErrorMessage => driver.FindElement(ErrorAlert).Text;
    public string PasswordValue => driver.FindElement(PasswordInput).GetDomProperty("value") ?? "";
    public string CurrentPath => new Uri(driver.Url).AbsolutePath;

    private void Submit()
    {
        var button = _wait.Until(d => d.FindElement(SubmitButton));
        button.Click();
    }

    private LoginPage Type(By locator, string text)
    {
        var input = _wait.Until(d => d.FindElement(locator));
        input.Clear();
        input.SendKeys(text);
        return this;
    }
}
