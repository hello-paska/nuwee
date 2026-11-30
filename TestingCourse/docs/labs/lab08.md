# Лабораторна робота № 8. API-тестування замовлень

**Мета:** перевірити GET/POST та обробку невалідних даних для демонстраційного API.

## 1. Об'єкт тестування

ASP.NET Core Minimal API (`src/Shop.Web/ShopApp.cs`):

| Метод | Маршрут | Успіх | Помилки |
|---|---|---|---|
| GET | `/api/customers/{id}` | 200 `{id,name,email}` | 404 problem+json |
| GET | `/api/orders?customerId=` | 200 масив | — |
| GET | `/api/orders/{id}` | 200 замовлення | 404 |
| POST | `/api/orders` | **201** + `Location` + тіло | 400 (валідація, ValidationProblem), 400 (битий JSON), 415 (не JSON) |
| GET | `/api/me` | 200 | **401** (а не редірект на сторінку входу) |

Каталог: `BOOK-001` = 350, `PEN-002` = 25.50, `MUG-003` = 199.99. Обмеження: 1–20 позицій, кількість 1–100, клієнт має існувати.

## 2. Середовище і підхід

`WebApplicationFactory<Program>` піднімає застосунок у пам'яті (TestServer) — справжній конвеєр ASP.NET Core (маршрутизація, серіалізація, middleware), але без мережі й портів. Перевіряються **статус, заголовки і тіло** відповіді.

```csharp
[Fact]
public async Task GetCustomer_ReturnsExpectedContract()
{
    using var response = await _client.GetAsync("api/customers/42");
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    Assert.Equal(42, json.RootElement.GetProperty("id").GetInt32());
    ...
}
```

Тіло розбирається через `JsonDocument`, а не десеріалізується в той самий DTO, що й на сервері, — інакше перейменування властивості «зламало б» і сервер, і тест однаково, і контракт змінився б непомітно.

## 3. Тест-дизайн (20 тестів)

| Група | Тести |
|---|---|
| GET клієнта | контракт 200; 404 + `application/problem+json` + `status`; нечисловий id → 404 |
| POST валідний | 201, `Location` = `/api/orders/{id}`, `total` = 2×350 + 25.50 = 725.50, `status` = Created |
| POST → GET | тіло за `Location` ідентичне тілу відповіді на POST |
| Межа кількості | 100 — 201 |
| **Невалідні дані** (Theory, 9 рядків) | неіснуючий клієнт; `customerId=0`; порожні `lines`; немає `lines`; невідомий SKU; немає SKU; кількість 0; 101; помилка в 2-й позиції (`lines[1].quantity`) — для кожного перевіряється 400 і **ключ поля** в `errors` |
| Формат | битий JSON → 400; `text/plain` → 415 |
| Безпека | `/api/me` без cookie → 401 |
| Стан | `ListOrders_FiltersByCustomer` — окремий екземпляр застосунку, бо залежить від вмісту сховища |

## 4. Результати

```
dotnet test tests/Shop.IntegrationTests --filter "FullyQualifiedName~Lab08"
Passed!  - Failed: 0, Passed: 20, Skipped: 0, Total: 20, Duration: 90 ms
```

**Контрольні помилки:**

| Мутація | Результат |
|---|---|
| дозволено кількість ≤ 0 | ✅ 2 тести |
| `Results.Created(...)` → `Results.Ok(order)` (200 без Location) | ✅ 3 тести |
| сума без урахування кількості | ✅ 1 тест |

## 5. Знайдені проблеми

* Без `OnRedirectToLogin` API повертало б 302 на HTML-сторінку входу замість 401 — клієнт API отримав би HTML. Тест `GetMe_WithoutCookie_Returns401NotRedirect` фіксує правильну поведінку.
* Тести, що перевіряють кількість записів, не можна запускати на спільному екземплярі (`IClassFixture`): інші тести класу додають замовлення. Тому `OrdersListApiTests` створює власну фабрику. Решта тестів не робить припущень про абсолютні id.

## 6. Контрольні експерименти

* **Граничний вхід:** кількість 100 → 201, 101 → 400 з ключем `lines[0].quantity`.
* **Повторний запуск:** in-memory сховище створюється заново з кожною фабрикою; результат відтворюваний.
* **Якість повідомлень про помилки:** асерція виводить весь об'єкт `errors`, наприклад: `Очікували помилку для поля 'lines[0].sku', отримали: {...}`.
* **Не виявляє:** реальну мережу (TLS, проксі), продуктивність, роботу з persistent-сховищем. Наступний рівень — smoke-тести на розгорнутому стенді.

## 7. Висновки

20 API-тестів перевіряють статуси, заголовки (`Content-Type`, `Location`) і тіло відповіді для GET/POST, 9 класів невалідних даних і формат помилок RFC 7807.

## 8. Відповіді на питання

1. **Рівень:** API — HTTP-контракт перевіряється без витрат на браузер, у ~100 мс на весь набір.
2. **Порядок:** тести на спільній фабриці не залежать від абсолютних id і кількості записів.
3. **Дефект vs середовище:** TestServer не має мережевих збоїв; 5xx з трасою стека — дефект застосунку.
4. **Артефакти:** тіло відповіді (problem+json) у повідомленні асерції; `--logger trx`.
5. **Вартість:** перевірка лише важливих полів через `JsonDocument`, таблиця невалідних запитів у `MemberData`.
