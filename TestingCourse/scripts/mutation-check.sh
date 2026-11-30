#!/usr/bin/env bash
# Пункт 7 порядку виконання: штучно вносимо контрольовану помилку і перевіряємо, що тести її виявляють.
# Кожна мутація застосовується окремо і відкочується через git checkout.
set -uo pipefail
cd "$(dirname "$0")/.."

# ЛР ^ файл ^ було ^ стало ^ фільтр тестів ^ опис   (заміна буквальна, не regex)
mutations=(
"3^src/Shop.Core/Pricing/Pricing.cs^price * (1 - discount)^price * (1 + discount)^FullyQualifiedName~Lab03^знак знижки «+» замість «−»"
"3^src/Shop.Core/Pricing/Pricing.cs^MidpointRounding.AwayFromZero^MidpointRounding.ToEven^FullyQualifiedName~Lab03^банківське округлення"
"2^src/Shop.Core/Registration/RegistrationValidator.cs^if (!form.AcceptTerms) errors.Add(\"terms.not_accepted\");^^FullyQualifiedName~Lab02^прибрано перевірку згоди з умовами"
"4^src/Shop.Core/Registration/PasswordRules.cs^input.Length < MinLength^input.Length <= MinLength^FullyQualifiedName~Lab04^помилка межі: <= замість <"
"4^src/Shop.Core/Registration/EmailRules.cs^label.Length is 0 or > 63^label.Length > 63^FullyQualifiedName~Lab04^дозволено порожню мітку домену"
"5^src/Shop.Core/Delivery/DeliveryService.cs^request.OrderSubtotal >= _options.FreeShippingThreshold^request.OrderSubtotal > _options.FreeShippingThreshold^FullyQualifiedName~Lab05^безкоштовна доставка лише «понад» поріг"
"5^src/Shop.Core/Delivery/DeliveryService.cs^DayOfWeek.Sunday => date.AddDays(1)^DayOfWeek.Sunday => date^FullyQualifiedName~Lab05^відправлення в неділю"
"5^src/Shop.Core/Delivery/DeliveryService.cs^ex is CarrierUnavailableException or TimeoutException or HttpRequestException^ex is not null^FullyQualifiedName~Lab05^fallback «ковтає» будь-які винятки"
"6^src/Shop.Core/Carts/Cart.cs^return checked(quantity * unitPrice);^return unchecked(quantity * unitPrice);^FullyQualifiedName~Lab06^переповнення не виявляється"
"6^src/Shop.Core/Carts/Cart.cs^subtotal >= DiscountThreshold^subtotal > DiscountThreshold^FullyQualifiedName~Lab06^знижка лише понад поріг"
"6^src/Shop.Core/Carts/Cart.cs^existing with { Quantity = existing.Quantity + quantity }^existing with { Quantity = quantity }^FullyQualifiedName~Lab06^повторне додавання перезаписує кількість"
"7^src/Shop.Core/Customers/SqliteCustomerRepository.cs^UNIQUE COLLATE NOCASE^UNIQUE^FullyQualifiedName~Lab07^email став чутливим до регістру"
"7^src/Shop.Core/Customers/SqliteCustomerRepository.cs^DELETE FROM customers WHERE id = \$id;^DELETE FROM customers WHERE id <> \$id;^FullyQualifiedName~Lab07^DELETE з неправильною умовою"
"7^src/Shop.Core/Customers/SqliteCustomerRepository.cs^ORDER BY id;^ORDER BY name DESC;^FullyQualifiedName~Lab07^змінено порядок вибірки"
"8^src/Shop.Core/Orders/Orders.cs^line.Quantity is < 1 or > MaxQuantity^line.Quantity > MaxQuantity^FullyQualifiedName~Lab08^дозволено нульову/від'ємну кількість"
"8^src/Shop.Web/ShopApp.cs^return Results.Created($\"/api/orders/{order.Id}\", order);^return Results.Ok(order);^FullyQualifiedName~Lab08^200 замість 201 + Location"
"8^src/Shop.Core/Orders/Orders.cs^var total = lines.Sum(l => l.Quantity * l.UnitPrice);^var total = lines.Sum(l => l.UnitPrice);^FullyQualifiedName~Lab08^сума замовлення без урахування кількості"
"11^tests/Shop.IntegrationTests/TestData/CustomerFactory.cs^foreach (var id in Enumerable.Reverse(_created)) await repository.DeleteAsync(id);^foreach (var id in Enumerable.Reverse(_created)) await Task.FromResult(id);^FullyQualifiedName~Lab11^cleanup нічого не видаляє"
"11^tests/Shop.IntegrationTests/TestData/CustomerFactory.cs^$\"test-{Guid.NewGuid():N}@example.test\", _name^$\"test-{_gen.Quantity()}@example.test\", _name^FullyQualifiedName~Lab11^email у builder залежить від Random"
"12^src/Shop.Core/Concurrency/FlakySamples.cs^public int Next() => Interlocked.Increment(ref _last);^public int Next() { var c = _last; Thread.SpinWait(1); _last = c + 1; return _last; }^FullyQualifiedName~Lab12&Kind=Stable^гонка у «безпечному» генераторі"
"9^src/Shop.Web/Pages.cs^<button type=\"submit\">Sign in</button>^<button type=\"submit\">Log in</button>^FullyQualifiedName~Lab09^змінено підпис кнопки входу (Playwright)"
"9^src/Shop.Web/Pages.cs^'Welcome, ' + me.email^'Welcome ' + me.email^FullyQualifiedName~Lab09^змінено текст асинхронного привітання (Playwright)"
"14^src/Shop.Core/Economics/RoiCalculator.cs^if (m == 1)^if (m >= 1)^FullyQualifiedName~Lab14^разові витрати щомісяця"
)

printf '| ЛР | Мутація | Результат | Тестів упало |\n|---|---|---|---:|\n'
for m in "${mutations[@]}"; do
  IFS='^' read -r lab file old new filter desc <<<"$m"
  project=tests/Shop.UnitTests
  [[ "$filter" =~ Lab0?(7|8|11)$ ]] && project=tests/Shop.IntegrationTests
  [[ "$filter" =~ Lab(09|10)$ ]] && project=tests/Shop.UiTests
  before=$(md5sum "$file")
  OLD="$old" NEW="$new" python3 -c 'import os,sys; p=sys.argv[1]; s=open(p,encoding="utf-8").read(); open(p,"w",encoding="utf-8").write(s.replace(os.environ["OLD"], os.environ["NEW"], 1))' "$file"
  if [[ "$(md5sum "$file")" == "$before" ]]; then
    printf '| %s | %s | ⚠️ мутацію не застосовано | — |\n' "$lab" "$desc"; continue
  fi
  out=$(dotnet test "$project" --filter "$filter" 2>&1)
  git checkout -q -- "$file"
  if grep -q "error CS" <<<"$out"; then
    printf '| %s | %s | ✅ виявлено (помилка компіляції) | — |\n' "$lab" "$desc"
  elif failed=$(grep -oE 'Failed: +[0-9]+' <<<"$out" | head -1 | grep -oE '[0-9]+') && [[ "${failed:-0}" -gt 0 ]]; then
    printf '| %s | %s | ✅ виявлено | %s |\n' "$lab" "$desc" "$failed"
  else
    printf '| %s | %s | ❌ НЕ виявлено | 0 |\n' "$lab" "$desc"
  fi
done

# Відновлюємо збірку з немутованого коду, щоб наступні запуски з --no-build не використовували мутовані бінарники.
dotnet build -v quiet -nologo >/dev/null
