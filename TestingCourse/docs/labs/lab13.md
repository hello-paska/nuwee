# Лабораторна робота № 13. Конвеєр GitHub Actions

**Мета:** автоматизувати збірку та запуск unit й integration тестів.

## 1. Постановка задачі

На кожен `push` і `pull_request`, що змінює `TestingCourse/**`, конвеєр має: відновити залежності, зібрати рішення, запустити тести за рівнями, опублікувати результати (TRX, покриття, UI-артефакти) і зупинити конвеєр, якщо швидкі тести впали.

## 2. YAML workflow

Файл: `.github/workflows/dotnet-tests.yml` (у корені репозиторію — інакше GitHub його не побачить).

```
            ┌──────────────────────┐
 push / PR ─▶ unit: build + unit   │  ~25 c
            └──────────┬───────────┘
                needs  │
          ┌────────────┴────────────┐
          ▼                         ▼
 ┌──────────────────┐     ┌─────────────────────────┐
 │ integration      │     │ ui: Playwright+Selenium │   (паралельно)
 │ SQLite + API     │     │ playwright install      │
 └──────────────────┘     └─────────────────────────┘
```

Ключові рішення:

| Рішення | Навіщо |
|---|---|
| `needs: unit` | integration/UI не запускаються, якщо зламано збірку чи бізнес-логіку — швидкий і дешевий сигнал |
| integration і ui — паралельно | скорочення загального часу |
| `actions/setup-dotnet@v4` з `cache: true` + `packages.lock.json` | кеш NuGet, відтворювані версії залежностей |
| `-c Release`, `--no-restore`, `--no-build` | кожен крок робить одну річ; повторної збірки немає |
| `--logger trx` + `upload-artifact` з `if: always()` | результати доступні і для невдалого прогону |
| `--collect "XPlat Code Coverage"` | Cobertura-звіт покриття unit-тестів |
| `REQUIRE_SELENIUM=1` у UI-джобі | у CI пропуск Selenium-тестів через відсутній драйвер є помилкою, а не «зеленим» пропуском |
| `concurrency: cancel-in-progress` | новий push скасовує застарілий прогін тієї ж гілки |
| `timeout-minutes` | завислий браузер не блокує раннер на 6 годин |
| `paths:` | зміни в `NodePIB/` не запускають .NET-конвеєр |

## 3. Результати CI

| Прогін | Коміт | Unit | Integration | UI | Підсумок | Тривалість |
|---|---|---|---|---|---|---|
| [46519302356](https://github.com/hello-paska/nuwee/actions/runs/46519302356) | `cfd92fb` | ✅ 118 + 4 пропущено | ✅ 40 | ❌ 10/11 | **failure** | 2 хв 34 с |
| [46520450930](https://github.com/hello-paska/nuwee/actions/runs/46520450930) | `b20cf65` | ✅ 118 + 4 пропущено | ✅ 40 | ✅ 11/11 | **success** | 2 хв 3 с |
| [46522290109](https://github.com/hello-paska/nuwee/actions/runs/46522290109) | `e44d8b5` | ✅ 118 + 4 пропущено | ✅ 42 (+2 граничні тести ЛР 7) | ✅ 11/11 | **success** | 2 хв 2 с |

4 пропущені unit-тести — це демонстраційні flaky-тести ЛР 12, які вмикаються лише `RUN_FLAKY_DEMO=1`. Артефакти кожного прогону: `unit-test-results` (~37 КБ, TRX + coverage), `integration-test-results` (~8 КБ), `ui-test-results` (~220–235 КБ; за конфігурацією `UI_ARTIFACTS_DIR` — TRX, trace-файли Playwright і скриншоти/HTML Selenium; вміст архіву з цього середовища не завантажувався — мережева політика блокує сховище артефактів GitHub).

Повні витяги з логів: `docs/evidence/ci-run1-failure.txt`, `docs/evidence/ci-run2-success.txt`.

## 4. Діагностика невдалого запуску

**Симптом.** Прогін 46519302356: джоби `unit` і `integration` зелені, `ui` червоний, `Total tests: 11, Passed: 10`.

**Крок 1 — локалізація.** Через `gh api repos/{owner}/{repo}/actions/runs/{id}/jobs` визначено джобу і крок (`UI tests`), потім завантажено лог джоби:
```
Failed Shop.UiTests.Lab10.SeleniumLoginTests.ValidLogin_OpensDashboard_WithGreeting [714 ms]
  OpenQA.Selenium.StaleElementReferenceException : stale element reference: stale element not found
     at OpenQA.Selenium.WebElement.get_Text()
     at Shop.UiTests.Lab10.Pages.DashboardPage.<WaitUntilLoaded>b__6_0(IWebDriver d) in .../DashboardPage.cs:line 16
```

**Крок 2 — класифікація.** Інші 3 Selenium-тести і всі Playwright-тести пройшли, отже браузер, драйвер і сервер працюють (не середовище). Збій у коді очікування (`WaitUntilLoaded`), тобто дефект **тесту** — синхронізація з навігацією.

**Крок 3 — чому не відтворилось локально.** Локально Selenium-тести пропускаються (несумісний драйвер). Це показує ризик «зелених» пропусків: без `REQUIRE_SELENIUM=1` у CI цей збій взагалі не був би помічений.

**Крок 4 — супутня проблема.** У тому ж лозі: `fail: Microsoft.AspNetCore.Server.Kestrel[13] … ObjectDisposedException: Cannot access a disposed object. Object name: 'IServiceProvider'` — сервер звільнявся без зупинки, поки браузер ще надсилав запит. Не впливало на результат, але засмічувало лог.

**Виправлення** (коміт `b20cf65`): `WebDriverWait.IgnoreExceptionTypes(StaleElementReferenceException)` у `DriverFactory.CreateWait()`; `StopAsync()` перед `DisposeAsync()` у `LiveServerFixture`. Прогін 46520450930 — зелений, `ObjectDisposedException` у лозі відсутній.

## 5. Контрольні експерименти

* **Навмисна помилка:** перший прогін фактично став «контрольним» — CI заблокував зміну з дефектом тесту; після виправлення — зелений.
* **Повторюваність:** lock-файли NuGet і фіксована версія .NET (`8.0.x`) роблять збірку однаковою між прогонами.
* **Не виявляє:** проблеми розгортання (немає CD-етапу), продуктивність, безпеку залежностей. Наступні кроки: `dotnet list package --vulnerable`, CodeQL, деплой на staging із smoke-тестами.

## 6. Висновки

Конвеєр із трьох джоб (unit → integration ∥ UI) дає сигнал приблизно за 2 хвилини, зберігає TRX/coverage/trace навіть для невдалих прогонів і вже на першому запуску виявив реальну проблему синхронізації, яку локально не було видно.

## 7. Відповіді на питання

1. **Рівень:** CI — інфраструктура, що виконує всі рівні; порядок джоб відображає піраміду тестів.
2. **Порядок тестів:** кожна джоба — чиста віртуальна машина; тести не можуть залежати від попереднього прогону.
3. **Дефект vs середовище:** порівняти, які джоби/тести впали: якщо падають усі UI-тести — середовище (браузер, драйвер); якщо один — тест/застосунок.
4. **Артефакти:** TRX, coverage, trace Playwright, скриншоти/HTML Selenium, лог джоби.
5. **Вартість:** `needs` + кеш скорочують час і вартість хвилин CI; `paths` не запускає конвеєр без потреби.
