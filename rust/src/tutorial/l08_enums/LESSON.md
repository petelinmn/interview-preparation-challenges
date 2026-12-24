# Урок 8. Перечисления и `match`: `enum`, `Option`

Время: ~45 минут. Примеры: `cargo test l08_enums::demo -- --nocapture`, упражнения: [stub.rs](stub.rs), типы в [types.rs](types.rs).

## C# → Rust

| C# | Rust |
|---|---|
| `enum Day { Mon, Tue }` (число под капотом) | `enum Day { Mon, Tue }` — отдельный тип, не число; в число: `Day::Mon as i32` |
| иерархия классов + `switch` по типу (union) | `enum Shape { Circle { r: f64 }, Rect { w: f64, h: f64 } }` — **каждый вариант несёт свои данные** |
| `switch` expression, pattern matching | `match` — исчерпывающий, с деструктуризацией |
| `null`, `int?`, `T?` | `Option<T>`: `Some(x)` или `None` |
| `x?.Foo()`, `x ?? y` | `x.map(...)`, `x.unwrap_or(y)`, `x.and_then(...)` |
| `if (x is Foo f)` | `if let Some(f) = x { ... }`, `let Some(f) = x else { return ... };` |
| `Nullable<T>.Value` | `x.unwrap()` паникует на `None`; для разбора используй `match`/`?` |

## Главное

**Алгебраические типы.** Варианты `enum` могут быть пустыми, кортежными (`Triangle(f64, f64, f64)`) или с именованными полями (`Circle { r: f64 }`). Это замена наследованию для «закрытого» набора вариантов: компилятор следит, что `match` покрывает все.

```rust
match shape {
    Shape::Circle { r } => PI * r * r,
    Shape::Rect { w, h } => w * h,
    Shape::Triangle(a, b, c) => heron(*a, *b, *c),
}
```

**`Option<T>` вместо `null`.** Значение «возможно отсутствует» отражено в типе, компилятор не даст использовать его без проверки. Удобные методы: `map`, `and_then`, `unwrap_or`, `unwrap_or_default`, `ok_or(err)` (в `Result`), `filter`, `is_some_and(|x| ...)`, `take()`, `?` (в функциях, возвращающих `Option`).

**Краткие формы `match`.**
* `if let Some(x) = opt { ... } else { ... }` для одного варианта;
* `let Some(x) = opt else { return None; };` (let-else) — раннее завершение;
* `matches!(day, Day::Sat | Day::Sun)` — булево выражение по шаблону;
* `while let Some(top) = stack.pop() { ... }`.

**Методы у enum** пишутся в `impl Day { ... }`, как у структуры. Чаще всего это `match self { ... }`.

**Размер.** `Option<&T>` и `Option<Box<T>>` занимают столько же, сколько указатель: `None` — нулевой указатель (оптимизация niche). Паттерн «нет значения» ничего не стоит.

## Упражнения

В [stub.rs](stub.rs): методы `Shape::area`, `Weekday::{is_weekend, next, from_number}`, функции `parse_cmd`, `run`, `first_even_square`, `parse_or_default`. Эталон: `cargo test --features solution l08_enums`.
