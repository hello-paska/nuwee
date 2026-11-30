# Лабораторна робота № 9. Браузерний сценарій входу

**Мета:** створити Playwright-перевірку UI з рольовими локаторами.

## 1. Об'єкт тестування

Сторінки вебзастосунку `Shop.Web`:
* `/login` — форма з полями з підписами **Email**, **Password** і кнопкою **Sign in**; при помилці — блок `role="alert"`;
* `/dashboard` — заголовок **Dashboard**, привітання `Welcome, <email>`, яке підвантажується `fetch('/api/me')` з **випадковою затримкою 0–600 мс** (спеціально, щоб перевірити очікування), кнопка **Sign out**;
* `/dashboard` без cookie → редірект на `/login`.

Демо-обліковий запис: `student@example.test` / `demo-password`.

## 2. Середовище

* Microsoft.Playwright 1.49 (.NET), Chromium, headless.
* Браузер не може звернутися до in-memory TestServer, тому `LiveServerFixture` запускає **справжній Kestrel** на `http://127.0.0.1:0` (вільний порт) один раз на колекцію UI-тестів.
* Встановлення браузера: `pwsh tests/Shop.UiTests/bin/Debug/net8.0/playwright.ps1 install chromium` (у CI — з `--with-deps`). Локально можна вказати свій Chromium: `PLAYWRIGHT_CHROMIUM_EXECUTABLE=/шлях/до/chrome`.

## 3. Реалізація

```csharp
[Fact]
public async Task Login_ShowsDashboard()
{
    await _page.GotoAsync("/login");
    await _page.GetByLabel("Email").FillAsync(ShopApp.DemoEmail);
    await _page.GetByLabel("Password").FillAsync(ShopApp.DemoPassword);
    await _page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();

    await Assertions.Expect(_page.GetByRole(AriaRole.Heading, new() { Name = "Dashboard" })).ToBeVisibleAsync();
    await Assertions.Expect(_page).ToHaveURLAsync(new Regex("/dashboard$"));
}
```

Принципи:
* **Рольові локатори** (`GetByRole`, `GetByLabel`) — тест взаємодіє зі сторінкою так, як користувач і допоміжні технології; не залежить від CSS-класів і структури DOM. Побічний ефект — перевірка доступності: без `<label for>` локатор не знайде поле.
* **Auto-waiting і web-first assertions** — `Expect(...).ToHaveTextAsync()` повторює перевірку до таймауту (5 с). Жодного `Thread.Sleep`, хоча привітання з'являється із затримкою до 600 мс.
* **Ізоляція** — новий `BrowserContext` на кожен тест (окремі cookies).
* **Trace** — записується для кожного тесту (скриншоти + DOM-знімки), шлях виводиться в лог тесту; у CI зберігається як артефакт. Перегляд: `pwsh playwright.ps1 show-trace <файл>.trace.zip`.

## 4. Тест-дизайн (7 тестів)

| Тест | Перевірка |
|---|---|
| `Login_ShowsDashboard` | успішний вхід (з методички) + URL |
| `Dashboard_GreetingAppearsAfterAsyncLoad` | коректне очікування асинхронного вмісту |
| `Login_WithBadCredentials…` ×3 | неправильний пароль; невідомий email; порожні поля → `role=alert` з точним текстом, користувач на сторінці входу, поле пароля очищено |
| `Dashboard_WithoutLogin_RedirectsToLogin` | захищена сторінка |
| `SignOut_ReturnsToLogin_AndProtectsDashboard` | вихід і повторний доступ |

## 5. Результати

Локально (Chromium 158, `docs/evidence/ui-local-run.txt`):
```
Passed Shop.UiTests.Lab09.PlaywrightLoginTests.Login_ShowsDashboard [331 ms]
Passed Shop.UiTests.Lab09.PlaywrightLoginTests.Login_WithBadCredentials_ShowsAlertAndStaysOnLogin(email: "", password: "", message: "Email and password are required") [228 ms]
Passed Shop.UiTests.Lab09.PlaywrightLoginTests.Login_WithBadCredentials_ShowsAlertAndStaysOnLogin(email: "student@example.test", password: "wrong-password", message: "Invalid email or password") [206 ms]
Passed Shop.UiTests.Lab09.PlaywrightLoginTests.Login_WithBadCredentials_ShowsAlertAndStaysOnLogin(email: "nobody@example.test", password: "demo-password", message: "Invalid email or password") [202 ms]
Passed Shop.UiTests.Lab09.PlaywrightLoginTests.Dashboard_WithoutLogin_RedirectsToLogin [79 ms]
Passed Shop.UiTests.Lab09.PlaywrightLoginTests.Dashboard_GreetingAppearsAfterAsyncLoad [309 ms]
Passed Shop.UiTests.Lab09.PlaywrightLoginTests.SignOut_ReturnsToLogin_AndProtectsDashboard [330 ms]
```
У GitHub Actions — також 7/7 (`docs/evidence/ci-run2-success.txt`).

**Контрольні помилки:** зміна підпису кнопки `Sign in` → `Log in` — ✅ впали 6 тестів (чітке повідомлення про те, що локатор не знайдено, + trace); зміна тексту привітання — ✅ 1 тест.

## 6. Контрольні експерименти

* **Неправильне очікування:** якби замість `Expect(...).ToHaveTextAsync` стояло `await Task.Delay(300); Assert.Equal(..., await greeting.TextContentAsync())`, тест проходив би лише у частині запусків (затримка сервера 0–600 мс). Саме цей патерн досліджено статистично в ЛР 12.
* **Повторний запуск:** контекст браузера новий на кожен тест, сервер без стану сесії між тестами — результат відтворюваний.
* **Якість діагностики:** при збої Playwright повідомляє, який локатор не вдалося знайти або яке значення очікувалося і яке отримано, з логом дій до таймауту; trace-файл дає покадрову історію зі знімками DOM.
* **Не виявляє:** візуальні дефекти, роботу в Firefox/WebKit (можна додати параметризацію браузера), продуктивність фронтенду.

## 7. Висновки

7 браузерних тестів перевіряють критичний шлях входу з рольовими локаторами, автоматичним очікуванням і trace для діагностики; тести стабільні локально і в CI, попри навмисну випадкову затримку на сторінці.

## 8. Відповіді на питання

1. **Рівень:** UI — лише для критичного наскрізного сценарію (вхід), правила валідації перевірено нижче (ЛР 2, 8).
2. **Порядок:** новий BrowserContext на тест; спільний лише сервер без стану між сесіями.
3. **Дефект vs середовище:** trace показує, чи сторінка завантажилась (середовище) або завантажилась з неправильним вмістом (дефект).
4. **Артефакти:** trace.zip, лог тесту з шляхом, TRX.
5. **Вартість:** рольові локатори стійкі до змін верстки; спільний метод `LoginAsync()`.
