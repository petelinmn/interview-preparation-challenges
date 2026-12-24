# Урок 4. Строки: `String`, `&str`, `char`, UTF-8

Время: ~40 минут. Примеры: `cargo test l04_strings::demo -- --nocapture`, упражнения: [stub.rs](stub.rs).

## C# → Rust

| C# | Rust |
|---|---|
| `string` (UTF-16, неизменяемая) | `&str` — срез UTF-8, неизменяемый; `String` — владеющая, растущая (как `StringBuilder` + `string` вместе) |
| `s.Length` (кол-во UTF-16 единиц) | `s.len()` — **байты**; символы: `s.chars().count()` |
| `s[i]` | нельзя: строка — это байты UTF-8, индекс не равен символу. Берёшь `s.chars().nth(i)` или срез по байтовым границам |
| `char` (16 бит) | `char` — 32 бита, один Unicode scalar value |
| `$"{a} {b}"` | `format!("{a} {b}")`, печать `println!` |
| `s1 + s2` | `s1 + &s2` (забирает `s1`), чаще `format!("{s1}{s2}")` или `push_str` |
| `s.Split(',')`, `Trim()`, `Contains()` | `s.split(',')`, `trim()`, `contains()` — ленивые итераторы, без копирования |
| `StringBuilder` | сам `String` (`push`, `push_str`, `write!`) |
| `s.ToUpper()`, `char.IsLetter` | `to_uppercase()`, `c.is_alphabetic()` |

## Главное

**Две строки.** `&str` — «окно» в строку (литералы `"abc"` имеют тип `&'static str`). `String` — владелец данных в куче. Параметры принимай как `&str`, возвращай `String`, когда создаёшь новое. Преобразования: `"x".to_string()`, `String::from("x")`, `"x".to_owned()`, `&string` → `&str` автоматически.

**UTF-8 и индексация.** `"привет".len()` равно 12, а `.chars().count()` равно 6. Кириллица занимает 2 байта. Срез `&s[0..2]` корректен (один символ), `&s[0..1]` — паника на середине символа. Для безопасной работы по символам: `chars()`, `char_indices()`; по байтам: `bytes()`, `as_bytes()`.

**`char` — не байт.** `'я'` — это `char`, `b'a'` — это `u8`. ASCII-арифметика: `(c as u8 - b'a')`; обратно `x as char` работает для `u8`. Проверки: `is_alphabetic`, `is_alphanumeric`, `is_ascii_digit`, `to_digit(10)`. Регистр `char` возвращает **итератор** (`'ß'.to_uppercase()` даёт два символа), поэтому `c.to_uppercase().next()` или `flat_map`.

**Сборка строк:** `chars().rev().collect::<String>()`, `iter().collect::<Vec<_>>().join(",")`, `format!`. `collect()` выводит нужный тип из аннотации.

**Разбор:** `split(',')`, `split_whitespace()`, `split_once('=')`, `lines()`, `trim()`, `strip_prefix("x")`, `s.parse::<T>()`.

## Упражнения

В [stub.rs](stub.rs): `reverse`, `initials`, `is_palindrome`, `caesar`, `parse_kv`, `len_and_chars`. Эталон: `cargo test --features solution l04_strings`.
