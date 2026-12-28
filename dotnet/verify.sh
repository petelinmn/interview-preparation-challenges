#!/usr/bin/env bash
# Проверка задач: эталон должен проходить все тесты, заготовка — все падать.
# Использование (из dotnet/):  ./verify.sh <проект тестов> <номер задачи>...
set -u
project=$1; shift
filter=$(printf 'FullyQualifiedName~Task%s_|' "$@"); filter=${filter%|}
files=()
for n in "$@"; do files+=("$project"/Task"$n"_*Tests.cs); done
backup=$(mktemp -d)
cp "${files[@]}" "$backup"/
trap 'cp "$backup"/*.cs "$project"/; rm -rf "$backup"' EXIT

echo "== заготовка (все должны упасть)"
dotnet test "$project" --filter "$filter" 2>&1 | grep -E 'error|Failed!|Passed!' | grep -vE '^\s+Failed ' | grep -E 'error [A-Z]+|Failed!|Passed!' | sort -u

sed -i -E 's/^(using (Tasks|WebTasks)\.[A-Za-z.]*Task[0-9]+[a-z]?_[A-Za-z]+);/\1.Solution;/' "${files[@]}"
echo "== эталон (все должны пройти)"
dotnet test "$project" --filter "$filter" 2>&1 | grep -E 'error [A-Z]+|Failed |Failed!|Passed!|Assert|Expected|Actual' | head -60
