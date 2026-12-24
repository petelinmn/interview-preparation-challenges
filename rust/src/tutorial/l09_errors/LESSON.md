# Урок 9. Обработка ошибок: `Result`, `?`, свои типы ошибок

Время: ~45 минут. Примеры: `cargo test l09_errors::demo -- --nocapture`, упражнения: [stub.rs](stub.rs), типы в [types.rs](types.rs).

## C# → Rust

| C# | Rust |
|---|---|
| `throw new Exception(...)` | `return Err(...)` — ошибка это обычное значение |
| `try { } catch (FooException e) { }` | `match r { Ok(v) => ..., Err(e) => ... }` |
| исключение «всплывает» само | `?` пробрасывает ошибку вверх **явно**: видно в каждой строке |
| `int.TryParse(s, out n)` | `s.parse::<i32>()` → `Result<i32, ParseIntError>` |
| иерархия `Exception` | `enum MyError { ... }` + `impl std::error::Error` |
| `ex.Message`, `ToString()` | `impl Display` → `e.to_string()` |
| `InnerException` | `source()` в `std::error::Error`, `From` для преобразований |
| `catch (Exception)` (любое) | `Box<dyn std::error::Error>` — «любая ошибка» |
| `throw` в неожиданных случаях (баг) | `panic!`, `unwrap()`, `expect("причина")` — только для невозможных ситуаций и тестов |

## Главное

**`Result<T, E>`** — перечисление `Ok(T)` или `Err(E)`. Компилятор требует обработать результат (атрибут `#[must_use]`): молча проигнорировать ошибку нельзя.

**Оператор `?`** в функции, возвращающей `Result`, делает: если `Ok(v)` — достать `v`, если `Err(e)` — выйти из функции с `Err(From::from(e))`. Именно через `From` ошибки разных типов автоматически преобразуются в тип ошибки функции:

```rust
fn parse_age(s: &str) -> Result<u8, ParseError> {
    let n: i64 = s.trim().parse()?;   // ParseIntError → ParseError через impl From
    ...
}
```

**Свой тип ошибки.** Обычно `enum` с вариантами по причинам. Нужны три вещи: `#[derive(Debug)]`, `impl Display` (человекочитаемый текст) и `impl std::error::Error for MyError {}`. Из внешних крейтов этим занимаются `thiserror` (для библиотек) и `anyhow` (для приложений), но здесь используется только стандартная библиотека и ты увидишь, что именно они генерируют.

**`Box<dyn Error>`** — тип ошибки «что угодно» для скриптов и `main`: строки и любые ошибки приводятся к нему через `?` и `.into()`. Минус: вызывающий не может сопоставить конкретные варианты.

**Комбинаторы:** `map_err(|e| ...)`, `ok_or(err)` (`Option` → `Result`), `ok()` (`Result` → `Option`), `unwrap_or(v)`, `unwrap_or_else(|e| ...)`, `and_then`. Сбор списка `Result` в `Result<Vec<_>, _>`: `iter.map(parse).collect::<Result<Vec<_>, _>>()` останавливается на первой ошибке.

**panic или Result?** `Result` — для ожидаемых сбоев (ввод, сеть, файлы). `panic!` — для нарушенных инвариантов (баг). `unwrap()` в рабочем коде — запах; допустим в тестах и там, где ошибка невозможна (`expect("уже проверено выше")`).

**`main` может возвращать `Result`:** `fn main() -> Result<(), Box<dyn Error>>`; ошибка печатается через `Debug`, код выхода 1.

## Упражнения

В [stub.rs](stub.rs): реализуй `Display` и `From<ParseIntError>` для `ParseError`, функции `parse_age`, `sum_numbers`, `parse_pair`, `get_or_err`. Эталон: `cargo test --features solution l09_errors`.
