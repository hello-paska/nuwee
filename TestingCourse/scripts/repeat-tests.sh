#!/usr/bin/env bash
# ЛР 12. Повторний запуск вибраних тестів N разів і підрахунок відмов кожного тесту.
# Використання: scripts/repeat-tests.sh 30 "Category=Lab12"
set -euo pipefail
runs="${1:-20}"
filter="${2:-Category=Lab12}"
project="${3:-tests/Shop.UnitTests}"
cd "$(dirname "$0")/.."

dotnet build "$project" -v quiet -nologo >/dev/null
declare -A fails=()
failed_runs=0
for i in $(seq 1 "$runs"); do
  out=$(RUN_FLAKY_DEMO=1 dotnet test "$project" --no-build --filter "$filter" 2>&1 || true)
  names=$(grep -oE '\] +[A-Za-z0-9_.]+ \[FAIL\]' <<<"$out" | awk '{print $2}' | awk -F. '{print $NF}' || true)
  [[ -n "$names" ]] && failed_runs=$((failed_runs + 1))
  for n in $names; do fails[$n]=$(( ${fails[$n]:-0} + 1 )); done
done

echo "Запусків: $runs; фільтр: $filter; запусків з хоча б однією відмовою: $failed_runs"
printf '%-55s %8s %8s\n' "Тест" "Відмов" "Частка"
for n in "${!fails[@]}"; do
  printf '%-55s %8d %7.0f%%\n' "$n" "${fails[$n]}" "$(echo "100*${fails[$n]}/$runs" | bc -l)"
done | sort
