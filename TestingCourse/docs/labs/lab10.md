# Лабораторна робота № 10. Page Object у Selenium

**Мета:** реалізувати логін і перевірку відмови за допомогою WebDriver.

## 1. Постановка задачі

Той самий сценарій входу, що в ЛР 9, але на Selenium WebDriver (Selenium.WebDriver 4.27 + Selenium.Support) з шаблоном **Page Object** і **явними очікуваннями**.

## 2. Архітектура

```
tests/Shop.UiTests/Lab10/
├── DriverFactory.cs        — створення ChromeDriver, CreateWait()
├── Pages/LoginPage.cs      — локатори і дії сторінки входу
├── Pages/DashboardPage.cs  — локатори і дії кабінету
└── SeleniumLoginTests.cs   — тести (без жодного локатора)
```

```csharp
[SkippableFact]
public void ValidLogin_OpensDashboard_WithGreeting()
{
    var dashboard = LoginPage.Open().LoginAs(ShopApp.DemoEmail, ShopApp.DemoPassword);
    Assert.Equal("Dashboard", dashboard.HeadingText);
    Assert.Equal($"Welcome, {ShopApp.DemoEmail}", dashboard.WaitForGreeting());
}
```

Page Object повертає наступну сторінку (`LoginAs` → `DashboardPage`, `LoginExpectingError` → `LoginPage`), тому тест читається як сценарій користувача.

**Очікування:** `ImplicitWait = 0` (не змішуємо неявні та явні очікування — це дає непередбачувані сумарні таймаути); усі очікування — `WebDriverWait` на конкретну умову (`h1 == "Dashboard"`, поява `role=alert`, текст привітання).

**Драйвер:** `CHROMEDRIVER_PATH` → `CHROMEWEBDRIVER` (задано на раннерах GitHub) → Selenium Manager. Якщо сумісного драйвера немає, тести пропускаються з поясненням; у CI (`REQUIRE_SELENIUM=1`) це помилка, а не пропуск.

**Діагностика:** після кожного тесту зберігаються скриншот і HTML сторінки (`ui-artifacts/`).

## 3. Тести (4)

| Тест | Перевірка |
|---|---|
| `ValidLogin_OpensDashboard_WithGreeting` | вхід + асинхронне привітання |
| `InvalidLogin_ShowsError_AndDoesNotLeakPassword` ×2 | неправильний пароль; порожні поля — текст помилки, URL `/login`, поле пароля порожнє |
| `SignOut_ReturnsToLogin` | вихід |

## 4. Результати та аналіз збою

**Локально** сумісного драйвера не було (ChromeDriver 147 при Chrome 158) — тести коректно пропущено з причиною:
```
[SKIP] ChromeDriver недоступний: InvalidOperationException: session not created:
       This version of ChromeDriver only supports Chrome version 147
```

**CI, прогін 1** (run 46519302356) — 1 з 4 тестів упав:
```
Failed Shop.UiTests.Lab10.SeleniumLoginTests.ValidLogin_OpensDashboard_WithGreeting
  OpenQA.Selenium.StaleElementReferenceException : stale element reference: stale element not found
    at OpenQA.Selenium.WebElement.get_Text()
    at Shop.UiTests.Lab10.Pages.DashboardPage.<WaitUntilLoaded>b__6_0(IWebDriver d) in DashboardPage.cs:line 16
```

**Першопричина:** після `Click()` браузер ще показує сторінку входу. Умова `d.FindElement(By.TagName("h1")).Text` знаходить `<h1>Sign in</h1>` **старої** сторінки, і в момент читання `.Text` відбувається навігація — елемент «застаріває». `WebDriverWait` за замовчуванням ігнорує лише `NoSuchElementException`, тому виняток перериває очікування. Це класична гонка WebDriver; локально вона не проявлялась.

**Виправлення:** `DriverFactory.CreateWait()` налаштовує `wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException))` — умова просто перевіряється повторно на новій сторінці. Тест не змінювався.

**CI, прогін 2** (run 46520450930) — 4/4 пройшли.

Також у логах прогону 1 виявлено `ObjectDisposedException` у Kestrel — сервер звільнявся, поки браузер ще надсилав запит. Виправлено коректною зупинкою (`StopAsync()` перед `DisposeAsync()`).

## 5. Аналіз недоліків реалізації

Фрагмент із методички і порівняння з Playwright (ЛР 9):

| Недолік | У фрагменті методички | У нашій реалізації |
|---|---|---|
| Локатори в тесті | `By.CssSelector(...)` прямо в тесті | лише в Page Object |
| Залежність від верстки | CSS/тег-селектори ламаються при зміні DOM | залишилась частково (`By.Id`, `By.TagName`): Selenium не має рольових локаторів, як `GetByRole` у Playwright |
| Очікування | `wait.Until(d => d.FindElement(...))` чекає лише появи елемента, не його готовності | чекаємо конкретного стану сторінки; ігнорується `StaleElementReference` |
| Гонки навігації | не враховано | виявлено в CI і виправлено (див. вище) |
| Управління драйвером | `new ChromeDriver()` без `Quit` при винятку до `using` | `Quit()` у `Dispose`, скриншот і HTML для діагностики |
| Версійна сумісність | неявна | явна: driver/Chrome мають збігатися (локальний пропуск з причиною) |
| Швидкість | — | у CI ≈ 1 с на тест (перший — 9 с через старт драйвера і браузера) проти 0,08–0,3 с у Playwright; Selenium потребує окремого процесу драйвера |

## 6. Висновки

Реалізовано Page Object для двох сторінок з явними очікуваннями; тести проходять у CI. Перший прогін CI виявив реальну проблему синхронізації (stale element), яку локалізовано за стеком і виправлено в одному місці — у фабриці очікувань, — що демонструє перевагу Page Object.

## 7. Відповіді на питання

1. **Рівень:** UI, наскрізний; Selenium — для сумісності з наявними корпоративними наборами і Selenium Grid.
2. **Порядок:** новий драйвер (і сесія браузера) на кожен тест.
3. **Дефект vs середовище:** несумісний драйвер — середовище (пропуск із причиною); stale element — дефект **тесту** (синхронізація), а не застосунку.
4. **Артефакти:** скриншот, HTML сторінки, стек виклику з номером рядка в Page Object.
5. **Вартість:** зміна розмітки виправляється в одному класі сторінки; спільна політика очікувань у `DriverFactory`.
