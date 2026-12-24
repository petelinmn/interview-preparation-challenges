# Урок 5. Векторы, массивы, срезы

Время: ~40 минут. Примеры: `cargo test l05_vectors::demo -- --nocapture`, упражнения: [stub.rs](stub.rs).

## C# → Rust

| C# | Rust |
|---|---|
| `int[]` (фиксированный размер) | `[i32; 3]` — массив, размер в типе, лежит на стеке |
| `List<T>` | `Vec<T>` — растущий массив в куче |
| `new List<int> { 1, 2, 3 }` | `vec![1, 2, 3]` |
| `Span<T>`, `ReadOnlySpan<T>` | `&mut [T]`, `&[T]` — срезы; принимай их в параметрах вместо `&Vec<T>` |
| `list.Add(x)`, `RemoveAt(i)`, `Insert(i, x)` | `push(x)`, `remove(i)` (сдвигает), `insert(i, x)`; `swap_remove(i)` быстрый, но нарушает порядок |
| `list[i]` | `v[i]` (паника при выходе за границы), `v.get(i)` → `Option<&T>` |
| `list.Count` | `v.len()`, `v.is_empty()` |
| `list.Sort()`, `OrderBy` | `v.sort()`, `sort_by(|a, b| ...)`, `sort_by_key(|x| ...)`, `sort_unstable()` |
| `list.Contains(x)`, `IndexOf` | `v.contains(&x)`, `v.iter().position(|y| *y == x)` |
| `Array.BinarySearch` | `v.binary_search(&x)` → `Ok(индекс)` или `Err(куда вставить)` |
| `list.GetRange(a, n)` | `&v[a..a + n]` или `v[a..a + n].to_vec()` |

## Главное

**Паника на индексе.** `v[10]` для короткого вектора завершает поток паникой (как `IndexOutOfRangeException`, только без перехвата в обычном коде). Для данных извне используй `get`, `first`, `last`.

**Заимствование и рост.** Пока есть ссылка на элемент, вектор нельзя расширять (`push` может перевыделить память). Компилятор это проверяет: ошибки «cannot borrow as mutable because it is also borrowed as immutable» именно об этом.

**Ёмкость.** `Vec::with_capacity(n)` резервирует память заранее, `len()` ≠ `capacity()`.

**Полезные методы срезов:** `chunks(n)`, `windows(n)`, `split_at(i)`, `first()`, `last()`, `iter().rev()`, `concat()`, `join(&sep)`, `swap(i, j)`, `reverse()`, `rotate_left(k)`, `fill(x)`, `to_vec()`, `contains`, `starts_with`.

**Вектор — это владелец:** `drain(range)` забирает диапазон, `retain(|x| ...)` удаляет по условию (аналог `RemoveAll`), `dedup()` убирает *подряд идущие* дубликаты (для всех дубликатов сначала `sort`), `extend(iter)` добавляет. `truncate(n)`, `clear()`.

**Двумерные данные:** `Vec<Vec<T>>` (рваный массив). Матрицу в одном буфере индексируют `v[row * cols + col]`.

## Упражнения

В [stub.rs](stub.rs): `remove_at`, `chunk`, `dedup_consecutive`, `rotate_by`, `filter_even`, `insert_sorted`, `window_sums`. Эталон: `cargo test --features solution l05_vectors`.
