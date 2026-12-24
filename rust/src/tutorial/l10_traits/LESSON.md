# Урок 10. Трейты: интерфейсы, полиморфизм, перегрузка операторов

Время: ~45 минут. Примеры: `cargo test l10_traits::demo -- --nocapture`, упражнения: [stub.rs](stub.rs), типы в [types.rs](types.rs).

## C# → Rust

| C# | Rust |
|---|---|
| `interface IAnimal { string Name(); }` | `trait Animal { fn name(&self) -> String; }` |
| `class Dog : IAnimal` (объявляется в классе) | `impl Animal for Dog { ... }` (отдельный блок, можно для **чужого** типа, если трейт или тип ваш) |
| default interface methods | методы с телом в трейте — реализация по умолчанию |
| `void F(IAnimal a)` (динамическая диспетчеризация) | `fn f(a: &dyn Animal)` — **трейт-объект**, вызов через таблицу виртуальных методов |
| generics с `where T : IAnimal` | `fn f<T: Animal>(a: &T)` или `fn f(a: &impl Animal)` — статическая диспетчеризация, мономорфизация |
| `List<IAnimal>` | `Vec<Box<dyn Animal>>` |
| `operator +` | `impl Add for Vec2 { type Output = Vec2; fn add(...) }` |
| `ToString()` | `impl Display` (+ автоматически `to_string()`) |
| `IEquatable<T>`, `IComparable<T>` | `PartialEq`, `PartialOrd` (обычно `derive`) |
| `implicit operator` | `impl From<A> for B` (и тогда доступен `a.into()`) |
| наследование реализации | **нет**: композиция + трейты + делегирование |

## Главное

**Два способа полиморфизма.**
* *Статический* (`<T: Trait>`, `impl Trait`): компилятор генерирует отдельный код под каждый тип. Быстро, ничего не боксируется, но тип известен на этапе компиляции.
* *Динамический* (`&dyn Trait`, `Box<dyn Trait>`): один код, вызов через указатель на таблицу методов. Нужен, когда в коллекции лежат разные типы. Не любой трейт «dyn-совместим»: нельзя методы с дженериками и возврат `Self`.

**Реализовать можно, если трейт или тип ваш** (правило сирот). Нельзя `impl Display for Vec<i32>`: оба чужие. Решение: обернуть в свой тип (`struct Wrapper(Vec<i32>)`, newtype).

**Операторы** — это трейты из `std::ops`: `Add`, `Sub`, `Mul`, `Neg`, `Index`, `AddAssign`... `a + b` — сахар для `Add::add(a, b)`, поэтому сложение забирает аргументы по значению; для `Copy`-типов это бесплатно.

**`From`/`Into`.** `impl From<(f64, f64)> for Vec2` автоматически даёт `(1.0, 2.0).into()`, а параметр `impl Into<String>` принимает и `&str`, и `String`.

**`derive` и стандартные трейты.** `Debug`, `Clone`, `Copy`, `PartialEq`, `Eq`, `Hash`, `PartialOrd`, `Ord`, `Default` выводятся автоматически. Остальные пишут руками: `Display`, `Iterator`, `Drop`, `Deref`, `FromStr`.

**Ассоциированные типы** (`type Output = ...;`) — «выходные» типы трейта, как у `Add` и `Iterator::Item`.

## Упражнения

В [stub.rs](stub.rs): реализуй трейт `Animal` для `Dog`, `Cat`, `Cow`; функции `chorus` (динамический полиморфизм) и `introduce` (статический); операторы и `Display`/`From` для `Vec2`. Эталон: `cargo test --features solution l10_traits`.
