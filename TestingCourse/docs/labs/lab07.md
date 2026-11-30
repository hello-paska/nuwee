# Лабораторна робота № 7. Перевірка репозиторію

**Мета:** підготувати незалежні інтеграційні тести операцій CRUD.

## 1. Постановка задачі

`SqliteCustomerRepository` (`src/Shop.Core/Customers/`) реалізує `ICustomerRepository` на чистому ADO.NET (Microsoft.Data.Sqlite) — SQL видно явно. Схема:

```sql
CREATE TABLE IF NOT EXISTS customers (
    id    INTEGER PRIMARY KEY AUTOINCREMENT,
    email TEXT NOT NULL UNIQUE COLLATE NOCASE,
    name  TEXT NOT NULL CHECK (length(name) BETWEEN 1 AND 100)
);
```

Інтеграційні тести мають перевіряти **справжню** взаємодію коду з СКБД: SQL-синтаксис, обмеження (`UNIQUE`, `CHECK`), колацію, маппінг типів — те, що неможливо перевірити fake-репозиторієм.

## 2. Середовище

* SQLite 3 (вбудований у пакет `SQLitePCLRaw.bundle_e_sqlite3`) — не потрібен окремий сервер, однаково працює локально і в CI.
* Кожен тест отримує **окремий файл БД** у `%TEMP%`: `shop-test-<guid>.db`.

## 3. Ізоляція та протокол очищення

Реалізовано дві стратегії:

**A. Окрема БД на тест** (`TestData/IsolatedDatabase.cs`) — максимальна ізоляція:

```csharp
await using var db = await CreateIsolatedDatabaseAsync();   // створити файл + схему
var id = await db.InsertAsync(new Customer("sample@example.test", "sample"));
var actual = await db.FindAsync(id);
Assert.NotNull(actual);
Assert.Equal("sample", actual.Name);
// DisposeAsync: закрити з'єднання → SqliteConnection.ClearAllPools() → видалити файл
```

Протокол очищення: (1) `Pooling=False` + `ClearAllPools()` — інакше пул тримає дескриптор і файл не видаляється (особливо на Windows); (2) видалення файлу в `DisposeAsync`, тобто навіть при падінні тесту; (3) окремий тест `Dispose_DeletesDatabaseFile` перевіряє, що очищення справді працює.

**B. Спільна БД на клас + відкат транзакції** (`TransactionRollbackTests`) — дешевше для великої схеми: `IClassFixture` створює БД один раз, кожен тест відкриває транзакцію в конструкторі і відкочує в `Dispose`. Тест `EachTestStartsWithEmptyTable` доводить, що дані попереднього тесту не видно.

## 4. Тест-дизайн (15 тестів)

| Операція | Тест | Ризик |
|---|---|---|
| Create + Read | `Insert_ThenRead_ReturnsRecord` (з методички) | маппінг колонок |
| Read | `Find_UnknownId_ReturnsNull` | null замість винятку |
| Read (list) | `List_ReturnsRecordsInInsertOrder` | сортування |
| Update | `Update_ChangesStoredValues`, `Update_UnknownId_ReturnsFalse` | неправильний `WHERE` |
| Delete | `Delete_RemovesRecord_AndIsIdempotent` | повторне видалення |
| Обмеження | `Insert_DuplicateEmail_CaseInsensitive_IsRejected` | дублікати `A@x` / `a@x` |
| | `Insert_NameLengthOutsideConstraint…` (0 і 101), `…OnConstraintBoundary_IsAccepted` (1 і 100) | `CHECK` у схемі |
| Колація | `FindByEmail_UsesCaseInsensitiveCollation` | пошук без урахування регістру |
| Очищення | `Dispose_DeletesDatabaseFile` | «сміття» на диску CI |
| Транзакції | 2 тести відкату | витік даних між тестами |

## 5. Результати

```
dotnet test tests/Shop.IntegrationTests --filter "FullyQualifiedName~Lab07"
Passed!  - Failed: 0, Passed: 15, Skipped: 0, Total: 15
```

Після прогону в `%TEMP%` не залишається файлів `shop-test-*.db`.

**Контрольні помилки:**

| Мутація | Результат |
|---|---|
| `UNIQUE COLLATE NOCASE` → `UNIQUE` | ✅ 2 тести |
| `DELETE … WHERE id = $id` → `id <> $id` | ✅ 1 тест |
| `ORDER BY id` → `ORDER BY name DESC` | ✅ 1 тест |

Перша мутація показує цінність інтеграційного рівня: unit-тест з in-memory списком не помітив би, що регістронезалежність забезпечується саме колацією в схемі.

## 6. Знайдені проблеми

* Порушення `UNIQUE` на рівні ADO.NET — це низькорівневий `SqliteException` з кодом 19, який «протікав» би у бізнес-логіку. Репозиторій перетворює його на доменний `DuplicateEmailException`, а тест фіксує саме доменний виняток (інші порушення, наприклад `CHECK`, свідомо залишаються `SqliteException`).
* `RETURNING id` підтримується SQLite ≥ 3.35 — тест `Insert_ThenRead` одразу виявив би стару версію рушія.

## 7. Контрольні експерименти

* **Граничний вхід:** ім'я довжиною 100 приймається, 0 і 101 — відхиляє СКБД.
* **Повторний запуск і зміна порядку:** кожен тест має власну БД, тому порядок і паралельність не впливають (xUnit запускає класи паралельно).
* **Відмова залежності:** порушення обмеження `CHECK` не перехоплюється репозиторієм і доходить до тесту як `SqliteException` із текстом СКБД (`CHECK constraint failed`) — збій не маскується.
* **Не виявляє:** поведінку під конкурентним навантаженням, міграції схеми, специфіку production-СКБД (якщо це не SQLite). Наступний рівень — тести на Testcontainers з тим самим рушієм, що й у production.

## 8. Висновки

15 незалежних інтеграційних тестів покривають усі CRUD-операції та обмеження схеми; реалізовано два способи ізоляції (окрема БД, відкат транзакції) з перевіреним протоколом очищення.

## 9. Відповіді на питання

1. **Рівень:** integration — ризик полягає саме у взаємодії коду з СКБД.
2. **Порядок:** незалежність гарантує окрема БД; для стратегії B — відкат транзакції.
3. **Дефект vs середовище:** помилки підключення/диска проявляються на `CreateAsync` (до Act) — це середовище; помилки в Assert — дефект.
4. **Артефакти:** SQL-текст у коді, шлях до файлу БД (`db.FilePath`) — для налагодження можна не видаляти файл.
5. **Вартість:** фабрика `CustomerFactory` і обгортка `IsolatedDatabase` прибирають шаблонний код із тестів.
