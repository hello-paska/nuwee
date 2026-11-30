# Лабораторна робота № 6. Цикл TDD для кошика

**Мета:** створити розрахунок загальної ціни з тестами до реалізації.

## 1. Постановка задачі

Цикл 1 — `Cart.Total(quantity, unitPrice)`: добуток кількості і ціни; від'ємні значення — `ArgumentOutOfRangeException`; переповнення `int` — `OverflowException`.
Цикл 2 — `ShoppingCart` з позиціями: додавання (однаковий SKU зливається, інша ціна для того ж SKU — помилка), видалення, `Subtotal`, `Total` зі знижкою 5 % від 1000 грн (включно).

## 2. Історія Red–Green–Refactor

Кожен крок зафіксовано окремим комітом у Git і збереженим виводом `dotnet test` (`docs/evidence/lab06-*.txt`):

| № | Коміт | Фаза | Результат `dotnet test --filter Lab06` |
|---|---|---|---|
| 1 | `ЛР 6 (Red): тести для Cart.Total до реалізації` | 🔴 Red | Failed: 7, Passed: 0 — `NotImplementedException` |
| 2 | `ЛР 6 (Green): мінімальна реалізація Cart.Total` | 🟢 Green | Passed: 7 |
| 3 | `ЛР 6 (Red, цикл 2): тести кошика з позиціями та знижкою` | 🔴 Red | Failed: 10, Passed: 7 |
| 4 | `ЛР 6 (Green, цикл 2): реалізація ShoppingCart` | 🟢 Green | Passed: 17 |
| 5 | `ЛР 6 (Refactor): усунення дублювання, константи знижки, guard-методи` | 🔵 Refactor | Passed: 17 |

Переглянути: `git log --oneline -- TestingCourse/src/Shop.Core/Carts`.

### Red (фрагмент виводу)

```
Failed Shop.UnitTests.Lab06.CartTests.Total_RejectsNegativeInput(quantity: 1, unitPrice: -15)
  Assert.Throws() Failure: Exception type was not an exact match
  Expected: typeof(System.ArgumentOutOfRangeException)
  Actual:   typeof(System.NotImplementedException)
```

Тест падає з **правильної причини** — реалізації немає, а не через помилку компіляції чи в самому тесті.

### Green (мінімальне рішення циклу 1)

```csharp
if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity));
if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));
return checked(quantity * unitPrice);
```

### Refactor (цикл 2)

Що змінено при зелених тестах:
* дубльований цикл підсумовування у `Subtotal` і `Total` → `Total => ApplyVolumeDiscount(Subtotal)`;
* «магічні» `1000m`, `0.95m` → `DiscountThreshold`, `DiscountRate`;
* сума позиції винесена у `CartLine.Amount`;
* ручні перевірки → `ArgumentOutOfRangeException.ThrowIfNegative/ThrowIfNegativeOrZero`, `ArgumentException.ThrowIfNullOrWhiteSpace`;
* `Lines` повертає `AsReadOnly()` — зовнішній код не може змінити список в обхід `Add`.

## 3. Граничні випадки

| Випадок | Тест |
|---|---|
| кількість 0 / ціна 0 | `Total_UsesQuantity(0,15,0)`, `(3,0,0)` |
| від'ємні значення | `Total_RejectsNegativeInput` ×2 |
| переповнення `int.MaxValue × 2` | `Total_DetectsOverflow` |
| порожній кошик | `EmptyCart_TotalIsZero` |
| 999.99 / 1000 / 2000 | `Total_AppliesVolumeDiscountFromThreshold` |
| повторне додавання SKU | `Add_SameSku_MergesQuantity`, `…WithDifferentPrice_IsRejected` |
| кількість 0 і −1 в `Add` | `Add_NonPositiveQuantity_IsRejected` |

## 4. Результати

```
Passed!  - Failed: 0, Passed: 17, Skipped: 0, Total: 17
```

**Контрольні помилки:** `checked` → `unchecked` (✅ 1 тест), `>=` → `>` у порозі знижки (✅ 1), повторне додавання перезаписує кількість (✅ 1).

## 5. Контрольні експерименти

* **Граничний вхід:** 999.99 → без знижки, 1000 → 950. Без граничного тесту мутація `>` пройшла б непоміченою.
* **Повторний запуск:** стан кошика — лише в екземплярі; тести незалежні.
* **Некоректне значення:** повідомлення `Товар PEN-002 вже є в кошику за ціною 25.50.` пояснює причину.
* **Не виявляє:** узгодженість ціни з каталогом, конкурентне редагування кошика — рівень API/інтеграції.

## 6. Висновки

Функціональність отримано у 2 повних циклах TDD; кожен тест спершу падав з очікуваної причини. Рефакторинг виконано під захистом 17 тестів без зміни поведінки. TDD змусив заздалегідь визначити рішення щодо меж (включний поріг, переповнення), які інакше з'явилися б як дефекти.

## 7. Відповіді на питання

1. **Рівень:** unit — TDD ефективний для чистої логіки з коротким циклом зворотного зв'язку.
2. **Порядок:** кожен тест створює власний `ShoppingCart`.
3. **Дефект vs середовище:** немає зовнішніх залежностей.
4. **Артефакти:** історія комітів Red/Green/Refactor і збережений вивід тестів.
5. **Вартість:** тести перевіряють поведінку (`Total`, `Lines`), а не внутрішню структуру — тому рефакторинг не вимагав змін у тестах.
