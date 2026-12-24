# Урок 6. Словари и множества: `HashMap`, `BTreeMap`, `HashSet`

Время: ~40 минут. Примеры: `cargo test l06_maps::demo -- --nocapture`, упражнения: [stub.rs](stub.rs).

## C# → Rust

| C# | Rust |
|---|---|
| `Dictionary<K, V>` | `HashMap<K, V>` (порядок обхода **случайный**) |
| `SortedDictionary<K, V>` | `BTreeMap<K, V>` (по порядку ключей) |
| `HashSet<T>`, `SortedSet<T>` | `HashSet<T>`, `BTreeSet<T>` |
| `d[k] = v;` | `m.insert(k, v);` (возвращает прежнее значение как `Option`) |
| `d.TryGetValue(k, out v)` | `m.get(&k)` → `Option<&V>` |
| `d[k]` (исключение, если нет) | `m[&k]` (паника, если нет) — для данных извне используй `get` |
| `d.ContainsKey(k)` | `m.contains_key(&k)` |
| `d.Remove(k)` | `m.remove(&k)` → `Option<V>` |
| `GetOrAdd`, `TryAdd` | `m.entry(k).or_insert(v)`, `or_insert_with`, `or_default()` |
| `foreach (var kv in d)` | `for (k, v) in &m` |
| `set.Add(x)` (bool) | `set.insert(x)` → `bool` (true, если элемента не было) |
| `a.Intersect(b)`, `Union`, `Except` | `a.intersection(&b)`, `union`, `difference` |

## Главное

**API Entry** — главный инструмент. Подсчёт и группировка пишутся без двойного поиска:

```rust
*counts.entry(word).or_insert(0) += 1;
groups.entry(key).or_default().push(item);
```

**Порядок.** `HashMap` и `HashSet` перемешивают порядок (защита от атак на хеш, порядок меняется от запуска к запуску). Нужен детерминированный вывод — собери ключи в `Vec` и отсортируй либо возьми `BTreeMap`/`BTreeSet`. Тесты, которые зависят от порядка `HashMap`, нестабильны.

**Ключи** должны реализовывать `Eq + Hash` (для `BTreeMap` — `Ord`). Подходят строки, числа, кортежи, `char`; `f64` нельзя (нет `Eq`). Свой тип: `#[derive(PartialEq, Eq, Hash)]`.

**Владение.** `insert` забирает ключ и значение. `get` принимает `&Q`, где `K: Borrow<Q>`: в `HashMap<String, _>` можно искать по `&str`: `m.get("key")`.

**Изменение при обходе.** `for v in m.values_mut() { *v += 1 }`; `m.retain(|k, v| ...)`. Добавлять/удалять элементы во время итерации по тому же словарю нельзя (заимствование), в отличие от C#, где это ломается только в рантайме.

**Сбор в словарь:** `iter.collect::<HashMap<_, _>>()` из пар `(k, v)`; `HashMap::from([(1, "a"), (2, "b")])` для литерала.

## Упражнения

В [stub.rs](stub.rs): `word_count`, `group_by_len`, `unique_in_order`, `sorted_keys`, `merge_sum`, `intersect`, `first_repeated`. Эталон: `cargo test --features solution l06_maps`.
