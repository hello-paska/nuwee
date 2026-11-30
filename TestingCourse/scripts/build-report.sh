#!/usr/bin/env bash
# Збирає звіти docs/labs/lab01..15.md в один файл docs/report-labs-1-15.docx (потрібні pandoc і python3 + python-docx).
set -euo pipefail
cd "$(dirname "$0")/../docs"
tmp=$(mktemp -d)
trap 'rm -rf -- "${tmp:?}"' EXIT
cat > "$tmp/title.md" <<'MD'
---
title: "Звіт з лабораторних робіт № 1–15"
subtitle: "Автоматизоване тестування програмного забезпечення: C#, .NET 8, xUnit, Playwright, Selenium, GitHub Actions"
author: "Виконав(ла): ПІБ студента, група ____"
date: "2026"
lang: uk-UA
toc-title: "Зміст"
---
MD
for f in labs/lab*.md; do
  # емодзі-позначки (✅ ❌ ⏸ ⚠️ 🔴 🟢 🔵) прибираємо: не всі шрифти Word/LibreOffice їх мають
  sed -E 's/(✅|❌|⏸|⚠️|🔴|🟢|🔵) ?//g' "$f"
  printf '\n\n```{=openxml}\n<w:p><w:r><w:br w:type="page"/></w:r></w:p>\n```\n\n'
done > "$tmp/all.md"
pandoc "$tmp/title.md" "$tmp/all.md" -f markdown+raw_attribute -t docx --toc --toc-depth=1 -o report-labs-1-15.docx
python3 ../scripts/format-docx.py report-labs-1-15.docx
echo "docs/report-labs-1-15.docx"
