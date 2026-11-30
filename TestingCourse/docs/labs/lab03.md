# Лабораторна робота № 3. Перший тестовий проєкт .NET

**Мета:** створити проєкт xUnit, реалізувати і протестувати функцію обчислення знижки.

## 1. Постановка задачі

Функція `Pricing.Final(price, discount)` повертає ціну після знижки:
* `price ≥ 0`, `discount ∈ [0; 1]` — інакше `ArgumentOutOfRangeException` з назвою параметра;
* результат округлюється до 2 знаків, середина (…5) — **від нуля** (звичайне шкільне округлення, а не банківське за замовчуванням у .NET).

## 2. Середовище та структура

```bash
dotnet new sln -n TestingCourse
dotnet new classlib -n Shop.Core -o src/Shop.Core
dotnet new xunit   -n Shop.UnitTests -o tests/Shop.UnitTests
dotnet sln add src/Shop.Core/Shop.Core.csproj tests/Shop.UnitTests/Shop.UnitTests.csproj
dotnet add tests/Shop.UnitTests reference src/Shop.Core
dotnet test --verbosity normal
```

Продукційний і тестовий код розділено на окремі проєкти; спільні налаштування (`Nullable`, `TreatWarningsAsErrors`, lock-файли NuGet) — у `Directory.Build.props`.

## 3. Реалізація

```csharp
public static decimal Final(decimal price, decimal discount)
{
    if (price < 0)
        throw new ArgumentOutOfRangeException(nameof(price), price, "Ціна не може бути від'ємною.");
    if (discount is < 0 or > 1)
        throw new ArgumentOutOfRangeException(nameof(discount), discount, "Знижка має бути в межах від 0 до 1.");
    return Math.Round(price * (1 - discount), 2, MidpointRounding.AwayFromZero);
}
```

Відмінність від прикладу в методичці: (1) окремі повідомлення і `ParamName` для кожного параметра — тест може перевірити, *який саме* аргумент некоректний; (2) явний режим округлення.

## 4. Тест-дизайн

| Тест | Тип | Вхід | Очікування |
|---|---|---|---|
| `Final_WhenDiscountIs20Percent_Returns80` | позитивний (з методички) | 100; 0.2 | 80 |
| `Final_WhenDiscountIsZero_ReturnsOriginalPrice` | межа знижки 0 | 149.99; 0 | 149.99 |
| `Final_WhenDiscountIsFull_ReturnsZero` | межа знижки 1 | 500; 1 | 0 |
| `Final_WhenPriceIsZero_ReturnsZero` | межа ціни 0 | 0; 0.5 | 0 |
| `Final_RoundsToTwoDecimalPlaces` | округлення | 19.99; 0.15 | 16.99 |
| `Final_MidpointIsRoundedAwayFromZero` | середина | 0.25; 0.5 | 0.13 (не 0.12) |
| `Final_WhenPriceIsNegative_Throws` | негативний, межа − ε | −0.01 | виняток, `price` |
| `Final_WhenDiscountIsNegative_Throws` | негативний | −0.01 | виняток, `discount` |
| `Final_WhenDiscountAboveOne_Throws` | негативний | 1.01 | виняток, `discount` |

Тести побудовані за схемою **Arrange–Act–Assert** (явно розмічено в першому тесті).

## 5. Результати

```
dotnet test tests/Shop.UnitTests --filter "FullyQualifiedName~Lab03"
Passed!  - Failed: 0, Passed: 9, Skipped: 0, Total: 9, Duration: 5 ms
```

**Контрольні помилки** (`scripts/mutation-check.sh`):

| Мутація | Результат |
|---|---|
| `1 - discount` → `1 + discount` | ✅ впали 4 тести |
| `AwayFromZero` → `ToEven` | ✅ впав 1 тест (`Final_MidpointIsRoundedAwayFromZero`) |

Без тесту на середину друга мутація залишилася б непоміченою — саме через це його додано.

## 6. Контрольні експерименти

* **Граничний вхід:** при `discount = 1` оракул — рівно 0; при `1.01` — виняток. Межа є включною.
* **Повторний запуск:** функція чиста, 10 послідовних запусків дали однаковий результат.
* **Некоректне значення:** повідомлення містить назву параметра і значення: `Знижка має бути в межах від 0 до 1. (Parameter 'discount') Actual value was 1.01.`
* **Не виявляє:** проблеми з валютою/курсами, кумулятивні знижки, від'ємні ціни після купонів — це наступний рівень (кошик, ЛР 6).

## 7. Висновки

Створено рішення .NET з розділеними продукційним і тестовим проєктами; функція знижки покрита 9 тестами (3 негативні, 4 граничні). Тести виявляють обидві штучні помилки.

## 8. Відповіді на питання

1. **Рівень:** unit — функція чиста, без залежностей.
2. **Порядок:** тести незалежні; xUnit створює новий екземпляр класу на кожен тест.
3. **Дефект vs середовище:** середовище тут не бере участі — лише CLR; збій = дефект.
4. **Артефакти:** `dotnet test --logger trx` дає TRX-звіт; повідомлення `Assert.Equal` показує очікуване і фактичне.
5. **Вартість:** `decimal` замість `double` уникає похибок представлення, тому не треба «допусків» у порівняннях.
