# Урок 14. Итераторы (аналог LINQ)

Время: ~45 минут. Примеры: `cargo test l14_iterators::demo -- --nocapture`, упражнения: [stub.rs](stub.rs), тип `Fib` в [types.rs](types.rs).

## C# → Rust (LINQ)

| LINQ | Итераторы Rust |
|---|---|
| `Where` | `filter(\|x\| ...)` |
| `Select` | `map(\|x\| ...)` |
| `SelectMany` | `flat_map(\|x\| ...)`, `flatten()` |
| `Take(n)`, `Skip(n)` | `take(n)`, `skip(n)` |
| `TakeWhile`, `SkipWhile` | `take_while`, `skip_while` |
| `Zip` | `zip` |
| `Aggregate` | `fold(init, \|acc, x\| ...)`, `reduce` |
| `Sum`, `Min`, `Max`, `Count` | `sum()`, `min()`, `max()`, `count()` |
| `OrderBy` | **нет у итераторов**: сначала `collect::<Vec<_>>()`, потом `sort_by_key` |
| `First`, `FirstOrDefault` | `next()`, `find(\|x\| ...)` → `Option` |
| `Any`, `All` | `any(\|x\| ...)`, `all(\|x\| ...)` |
| `ToList()`, `ToDictionary` | `collect::<Vec<_>>()`, `collect::<HashMap<_, _>>()` |
| `Enumerable.Range(0, n)` | `0..n` |
| `Select((x, i) => ...)` | `enumerate()` |
| `GroupBy` | нет в std: через `HashMap`/`BTreeMap` и `entry` |
| `yield return` | свой `impl Iterator` (структура с состоянием; генераторов в стабильном Rust нет) |

## Главное

**Ленивость.** Цепочка `iter().filter(...).map(...)` ничего не делает, пока её не потребит «терминальная» операция: `collect`, `sum`, `count`, `for`, `last`. Как LINQ без `ToList()`. Всё компилируется в обычный цикл без аллокаций (абстракция с нулевой стоимостью).

**Три способа итерации по коллекции:**
* `v.iter()` даёт `&T` (читать);
* `v.iter_mut()` даёт `&mut T` (менять);
* `v.into_iter()` даёт `T` (потребляет вектор).
Отсюда частые вопросы: `filter` получает `&&i32` для `iter()` (ссылка на ссылку), отсюда `|&&x|` или `|x| **x > 0`; чтобы получить значения, добавляй `.copied()` или `.cloned()`.

**`collect` выводит тип из контекста:** `Vec<_>`, `String`, `HashMap<_, _>`, `HashSet<_>`, `Result<Vec<_>, E>`, `Option<Vec<_>>`. Если не удаётся, пиши `collect::<Vec<_>>()`.

**Свой итератор:** реализуй трейт `Iterator` с `type Item` и методом `next(&mut self) -> Option<Self::Item>`; все остальные методы (`map`, `filter`, `take`...) получаешь бесплатно. Для `for x in &my_collection` реализуй `IntoIterator`.

**Полезное:** `windows`, `chunks` (у срезов), `rev()`, `chain`, `cycle`, `step_by`, `peekable` (подглядывание вперёд, удобно для парсеров), `scan` (бегущее состояние), `partition`, `unzip`, `max_by_key`, `min_by(|a, b| a.partial_cmp(b).unwrap())` для `f64`.

**Подвох:** `max_by_key` при равных ключах возвращает **последний** элемент, `min_by_key` — первый.

## Упражнения

В [stub.rs](stub.rs): `sum_sq_even`, `word_lengths`, `top_n`, `running_totals`, `interleave`, `run_length`, `partition_even_odd` и реализация `Iterator` для `Fib` (числа Фибоначчи до переполнения `u64`). Эталон: `cargo test --features solution l14_iterators`.
