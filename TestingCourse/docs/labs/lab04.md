# Лабораторна робота № 4. Параметризовані сценарії

**Мета:** створити набір xUnit Theory для валідатора користувацького вводу.

## 1. Постановка задачі

Покрити валідатори `PasswordRules` і `EmailRules` (вимоги — у звіті ЛР 2) табличними тестами з точними очікуваними значеннями, використовуючи всі три джерела даних xUnit: `InlineData`, `MemberData`, `ClassData`.

## 2. Реалізація тестів

Файли: `tests/Shop.UnitTests/Lab04/PasswordTests.cs`, `Lab04/EmailTests.cs`.

```csharp
[Theory]
[InlineData("abcd", false)]          // з методички
[InlineData("correct-pass", true)]   // з методички
[InlineData("", false)]              // з методички
[InlineData(null, false)]
[InlineData("abcdefg", false)]       // 7 — межа MinLength-1
[InlineData("abcdefgh", true)]       // 8 — межа
[InlineData("12345678", false)]      // без літер
[InlineData("пароль-123", true)]     // кирилиця
[InlineData("pass word1", false)]    // пробіл
...
public void ValidatePassword_ReturnsExpected(string? input, bool expected)
    => Assert.Equal(expected, PasswordRules.IsValid(input));

public static TheoryData<int, bool> LengthBoundaries => new()
{ { 63, true }, { 64, true }, { 65, false } };       // MemberData: межі обчислюються з констант

private sealed class ValidEmails : TheoryData<string> { ... }  // ClassData: багаторазовий набір
```

Крім булевого результату перевіряється **точний код помилки** (`Check_ReturnsPreciseErrorCode`, `Check_RejectsMalformedAddresses`) — інакше тест «пароль 7 символів відхилено» пройшов би навіть тоді, коли пароль відхилено з іншої причини.

## 3. Таблиця даних

| Набір | Джерело | Кількість рядків |
|---|---|---|
| Пароль: класи і межі | InlineData | 12 |
| Пароль: верхня межа 63/64/65 | MemberData | 3 |
| Пароль: точні коди | InlineData | 4 |
| Email: допустимі | ClassData | 6 |
| Email: недопустимі з кодом | InlineData | 12 |
| Email: межі 64/65 і 254/255 | Fact (побудова рядка) | 2 |
| **Разом** | | **39** |

## 4. Результати запуску

```
dotnet test tests/Shop.UnitTests --filter "FullyQualifiedName~Lab04" --logger "console;verbosity=normal"
  Passed ...PasswordTests.ValidatePassword_ReturnsExpected(input: "abcd", expected: False)
  Passed ...PasswordTests.ValidatePassword_ReturnsExpected(input: "correct-pass", expected: True)
  Passed ...PasswordTests.ValidatePassword_UpperLengthBoundary(length: 65, expected: False)
  Passed ...EmailTests.Check_RejectsMalformedAddresses(email: "student@localhost", expectedCode: "email.domain")
  ...
Passed!  - Failed: 0, Passed: 39, Skipped: 0, Total: 39
```

Кожен рядок — окремий тест у звіті, тому при збої видно конкретний вхід.

**Контрольні помилки:**

| Мутація | Результат |
|---|---|
| `input.Length < MinLength` → `<=` (помилка межі) | ✅ впали 2 тести (рядки з довжиною 8) |
| дозволено порожню мітку домену | ✅ впав 1 тест (`student@example..test`) |

## 5. Знайдені проблеми

* Межа 254/255 для email вимагає побудови рядка з кількох міток домену (кожна ≤ 63 символи). При наївному розбитті легко отримати порожню мітку в кінці — тоді тест впаде з `email.domain`, а не `email.too_long`, тобто перевірятиме не ту межу. Тому генератор не допускає порожніх міток, а тест спершу перевіряє самі тестові дані (`Assert.Equal(254, ok.Length)`) — «тест для тестових даних».
* `InlineData` не приймає `decimal` і обчислювані значення — для меж, що залежать від констант (`MaxLength ± 1`), використано `MemberData`.

## 6. Контрольні експерименти

* **Граничний вхід:** зміна довжини з 8 на 7 перемикає оракул з `true` на `false` — саме тому межу перевірено з обох боків.
* **Повторний запуск:** дані статичні, результат відтворюваний.
* **Якість повідомлень:** для `ClassData` у повідомленні асерції передається сам email (`Assert.True(..., email)`).
* **Не виявляє:** чи існує домен/скринька — це потребує інтеграції з DNS/поштою (поза межами unit-рівня).

## 7. Висновки

39 параметризованих сценаріїв з точними очікуваними значеннями покривають усі класи еквівалентності та межі; додавання нового випадку — один рядок атрибута.

## 8. Відповіді на питання

1. **Рівень:** unit, бо логіка чиста; параметризація зменшує дублювання.
2. **Порядок:** рядки Theory незалежні.
3. **Дефект vs середовище:** залежностей немає. Виняток — культура ОС: `char.IsLetter` не залежить від культури, тому результат однаковий на Windows/Linux.
4. **Артефакти:** назва тесту з параметрами в TRX.
5. **Вартість:** таблиці даних легко розширювати; коди помилок як константи.
