# TestingCourse — лабораторні роботи з автоматизованого тестування (.NET 8 / C#)

Багаторівневий набір тестів для невеликого вебзастосунку **Shop** (ЛР 1–15). Звіти до кожної роботи — у [`docs/labs/`](docs/labs), збережені результати запусків — у [`docs/evidence/`](docs/evidence).

## Структура

```
TestingCourse/
├── src/
│   ├── Shop.Core/                 — доменна логіка (без ASP.NET)
│   │   ├── Pricing/               ЛР 3   знижка
│   │   ├── Registration/          ЛР 2,4 валідація email і пароля
│   │   ├── Delivery/              ЛР 5   доставка, IClock, ICarrierClient
│   │   ├── Carts/                 ЛР 6   кошик (TDD)
│   │   ├── Customers/             ЛР 7   репозиторій SQLite
│   │   ├── Orders/                ЛР 8   замовлення, валідація
│   │   ├── Concurrency/           ЛР 12  навмисно нестабільні приклади
│   │   └── Economics/             ЛР 14  модель ROI
│   └── Shop.Web/                  — Minimal API + сторінки входу/кабінету (ЛР 8–10)
├── tests/
│   ├── Shop.UnitTests/            ЛР 2–6, 12, 14 — 122 тести (4 — демонстраційні flaky, вимкнені за замовчуванням)
│   ├── Shop.IntegrationTests/     ЛР 7, 8, 11  — 42 тести (SQLite, WebApplicationFactory, тестові дані)
│   └── Shop.UiTests/              ЛР 9, 10     — 11 тестів (Playwright, Selenium + Page Object)
├── tools/RoiReport/               ЛР 14 — генератор таблиць окупності
├── scripts/
│   ├── repeat-tests.sh            ЛР 12 — статистика повторних запусків
│   └── mutation-check.sh          п. 7 кожної ЛР — штучні помилки і перевірка, що тести їх ловлять
└── docs/labs/lab01.md … lab15.md  звіти
```

CI: [`../.github/workflows/dotnet-tests.yml`](../.github/workflows/dotnet-tests.yml) (ЛР 13).

## Швидкий старт

Потрібен .NET SDK 8.

```bash
cd TestingCourse
dotnet restore
dotnet build
```

Unit та інтеграційні тести (не потребують браузера):

```bash
dotnet test tests/Shop.UnitTests
dotnet test tests/Shop.IntegrationTests
```

UI-тести — потрібен Chromium для Playwright (один раз після збірки; `pwsh` — PowerShell 7):

```bash
pwsh tests/Shop.UiTests/bin/Debug/net8.0/playwright.ps1 install chromium
dotnet test tests/Shop.UiTests
```

Без встановлення можна вказати наявний Chromium: `PLAYWRIGHT_CHROMIUM_EXECUTABLE=/шлях/до/chrome`. Selenium-тестам потрібен ChromeDriver тієї ж версії, що й Chrome (`CHROMEDRIVER_PATH=<каталог>`); якщо його немає, ці тести пропускаються з поясненням (у CI — падають).

Запуск застосунку вручну:

```bash
dotnet run --project src/Shop.Web       # http://localhost:5173/login, student@example.test / demo-password
```

Інше:

```bash
scripts/repeat-tests.sh 30 "Category=Lab12"      # ЛР 12: нестабільні тести, 30 повторів
scripts/mutation-check.sh                         # штучні помилки (для ЛР 9 потрібен браузер)
dotnet run --project tools/RoiReport              # ЛР 14: таблиці ROI
dotnet test -- xUnit.ParallelizeTestCollections=false   # без паралельності (діагностика)
```

## Звіти

| ЛР | Тема | Звіт |
|---|---|---|
| 1 | Аудит процесу тестування | [lab01.md](docs/labs/lab01.md) |
| 2 | Тест-дизайн форми реєстрації | [lab02.md](docs/labs/lab02.md) |
| 3 | Перший тестовий проєкт .NET | [lab03.md](docs/labs/lab03.md) |
| 4 | Параметризовані сценарії | [lab04.md](docs/labs/lab04.md) |
| 5 | Ізоляція сервісу доставки | [lab05.md](docs/labs/lab05.md) |
| 6 | Цикл TDD для кошика | [lab06.md](docs/labs/lab06.md) |
| 7 | Перевірка репозиторію | [lab07.md](docs/labs/lab07.md) |
| 8 | API-тестування замовлень | [lab08.md](docs/labs/lab08.md) |
| 9 | Браузерний сценарій входу | [lab09.md](docs/labs/lab09.md) |
| 10 | Page Object у Selenium | [lab10.md](docs/labs/lab10.md) |
| 11 | Генерація безпечних даних | [lab11.md](docs/labs/lab11.md) |
| 12 | Діагностика flaky-тестів | [lab12.md](docs/labs/lab12.md) |
| 13 | Конвеєр GitHub Actions | [lab13.md](docs/labs/lab13.md) |
| 14 | Оцінювання окупності | [lab14.md](docs/labs/lab14.md) |
| 15 | Підсумковий проєкт | [lab15.md](docs/labs/lab15.md) |
