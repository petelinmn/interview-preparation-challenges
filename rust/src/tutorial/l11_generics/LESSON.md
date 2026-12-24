# Урок 11. Дженерики и ограничения (trait bounds)

Время: ~40 минут. Примеры: `cargo test l11_generics::demo -- --nocapture`, упражнения: [stub.rs](stub.rs), типы в [types.rs](types.rs).

## C# → Rust

| C# | Rust |
|---|---|
| `class Stack<T>` | `struct Stack<T>` |
| `T Max<T>(T a, T b) where T : IComparable<T>` | `fn max<T: PartialOrd>(a: T, b: T) -> T` или `where T: PartialOrd` |
| несколько ограничений `where T : A, B` | `T: A + B` |
| `where T : new()`, `class`, `struct` | нет, вместо них трейты (`Default`, `Copy`, `Clone`) |
| дженерики через **стирание/JIT-специализацию** в рантайме | **мономорфизация**: код генерируется под каждый тип при компиляции, как шаблоны C++ |
| `Func<T, bool>` | `F: Fn(&T) -> bool` (параметр-замыкание, подробно в уроке 13) |
| `default(T)` | `T::default()` при `T: Default` |
| ковариантность (`IEnumerable<out T>`) | нет; зато нет и проблем с массивами |
| `List<T>` создаёт `new List<int>()` | `Vec::<i32>::new()` или аннотация `let v: Vec<i32> = Vec::new();` |

## Главное

**Без ограничений с T ничего нельзя сделать.** Даже сравнить `a > b`: компилятор требует доказательство в виде ограничения `T: PartialOrd`. Это отличается от C# и шаблонов C++: проверка идёт один раз при определении функции, а не при каждом использовании.

**Три формы записи ограничений:**

```rust
fn f<T: Display + Clone>(x: T) { ... }
fn f<T>(x: T) where T: Display + Clone { ... }   // удобнее, когда ограничений много
fn f(x: impl Display + Clone) { ... }            // для аргументов, коротко
```

**Условные реализации.** `impl<T: Display + PartialOrd> Pair<T> { fn larger(&self) -> &T }` — метод есть только у тех `Pair<T>`, где выполнены ограничения. Так устроены, например, `Vec<T>: Clone` при `T: Clone`.

**Выбор между `Copy`, `Clone` и ссылками.** Чтобы вернуть элемент из `&[T]`, нужно либо `T: Copy` (скопировать дёшево), либо `T: Clone` (скопировать явно), либо вернуть `&T`.

**Вывод типов.** Часть аргументов часто можно опустить: `let v: Vec<_> = it.collect();`. Если вывести нельзя, пиши «турбофиш»: `"5".parse::<i32>()`, `iter.sum::<i32>()`, `Vec::<u8>::with_capacity(8)`.

**Константные дженерики.** `[T; N]` — `fn sum<const N: usize>(a: [i32; N]) -> i32`: размер массива как параметр типа.

## Упражнения

В [stub.rs](stub.rs): методы `Stack<T>`, `Pair<T>::larger` и свободные функции `largest`, `count_if`, `swap_pair`, `join_display`, `sum_all`. Эталон: `cargo test --features solution l11_generics`.
