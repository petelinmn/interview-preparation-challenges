# Учебник Rust для .NET-разработчика

20 коротких уроков: прочитал → запустил примеры → решил мини-задания. Цель: за 2–3 дня начать писать на Rust опытному программисту. Ты уже знаешь, что такое интерфейс, дженерик, поток и LINQ; здесь разбирается только то, **как это делается в Rust и что в нём иначе**. Главное отличие: нет сборщика мусора, а корректность работы с памятью и потоками проверяет компилятор (владение, заимствование, времена жизни).

Нужен Rust 1.85 или новее (edition 2024), только стандартная библиотека. Все команды выполняются из папки `rust/`.

## Установка

```bash
# Windows/Linux/macOS: https://rustup.rs
rustc --version
cargo --version
```

`cargo` — единый инструмент (аналог `dotnet` + NuGet): `cargo build`, `cargo run`, `cargo test`, `cargo fmt`, `cargo check`, `cargo add имя`. Для VS Code поставь расширение **rust-analyzer**: подсказки типов, ошибки на лету, переход к определению.

## Как проходить урок

Каждый урок — папка `src/tutorial/lNN_тема/`:

| Файл | Зачем |
|---|---|
| `LESSON.md` | теория: таблица «C# → Rust», главное, ловушки |
| `demo.rs` | примеры с `assert`: читай, меняй, запускай |
| `stub.rs` | **твои задания**: условие в комментариях, внутри `todo!()` |
| `solution.rs` | эталон с разбором (подглядывай после попытки) |
| `tests.rs` | тесты упражнений |
| `types.rs` | общие типы (бывает; их `impl`-блоки пишешь ты) |

1. Прочитай `LESSON.md`.
2. Запусти примеры: `cargo test l05_vectors::demo -- --nocapture`. Они всегда проходят; менять их и смотреть реакцию компилятора — лучший способ учиться.
3. Открой `stub.rs`, замени `todo!()` на код, запусти `cargo test l05_vectors`. Пока не решено, тесты падают с `not yet implemented`.
4. Застрял: подсказки в комментариях заготовки, затем `solution.rs`. Проверить эталон: `cargo test --features solution l05_vectors`.
5. Прочитай `tests.rs`: там показан типичный стиль тестов на Rust.

Правки делай только в `stub.rs`. Ошибки компилятора в Rust длинные, но подробные: читай их сверху вниз, обычно там уже написано решение (`help:`).

## План на три дня

| Блок | Уроки | Примерно |
|---|---|---|
| **День 1. Основа языка** | | |
| утро | [1 основы](l01_basics/LESSON.md), [2 владение](l02_ownership/LESSON.md), [3 заимствование](l03_borrowing/LESSON.md) | 3 ч |
| день | [4 строки](l04_strings/LESSON.md), [5 векторы](l05_vectors/LESSON.md), [6 словари](l06_maps/LESSON.md) | 2,5 ч |
| вечер | [7 структуры](l07_structs/LESSON.md), [8 перечисления](l08_enums/LESSON.md) | 2 ч |
| **День 2. Абстракции** | | |
| утро | [9 ошибки](l09_errors/LESSON.md), [10 трейты](l10_traits/LESSON.md), [11 дженерики](l11_generics/LESSON.md) | 3 ч |
| день | [12 времена жизни](l12_lifetimes/LESSON.md), [13 замыкания](l13_closures/LESSON.md), [14 итераторы](l14_iterators/LESSON.md) | 3 ч |
| вечер | [15 умные указатели](l15_smart_pointers/LESSON.md), [16 разбор и ввод-вывод](l16_parse_io/LESSON.md) | 2 ч |
| **День 3. Практика** | | |
| утро | [17 потоки](l17_threads/LESSON.md), [18 общее состояние](l18_shared_state/LESSON.md) | 2,5 ч |
| день | [19 тестирование и модули](l19_testing/LESSON.md), [20 мини-проект](l20_capstone/LESSON.md) | 2,5 ч |

Если времени мало, обязательный минимум: 1–11, 13, 14, 17. Остальное догонишь по ходу работы.

## Уроки

| # | Урок | Темы | Упражнения |
|---|---|---|---|
| 1 | [Основы](l01_basics/LESSON.md) | `let`/`mut`, типы, выражения, `match`, циклы | `min_max`, `fizzbuzz`, `div_mod`, `collatz_steps` |
| 2 | [Владение](l02_ownership/LESSON.md) | move, `Clone`/`Copy`, `mem::take` | `take_and_len`, `drain_all`, `replace_name` |
| 3 | [Заимствование](l03_borrowing/LESSON.md) | `&`/`&mut`, срезы, правила | `longest`, `first_word`, `swap_ends`, `largest` |
| 4 | [Строки](l04_strings/LESSON.md) | `String`/`&str`, UTF-8, `char` | `reverse`, `initials`, `caesar`, `parse_kv` |
| 5 | [Векторы](l05_vectors/LESSON.md) | `Vec`, срезы, `chunks`/`windows`, `retain`/`dedup` | `chunk`, `rotate_by`, `insert_sorted`, `window_sums` |
| 6 | [Словари](l06_maps/LESSON.md) | `HashMap`/`BTreeMap`/`HashSet`, `entry` | `word_count`, `group_by_len`, `merge_sum` |
| 7 | [Структуры](l07_structs/LESSON.md) | `impl`, `self`, `derive`, newtype | `Rect`, `Counter`, `Account` |
| 8 | [Перечисления](l08_enums/LESSON.md) | `enum` с данными, `Option`, `if let`, let-else | `Shape::area`, `Weekday`, `parse_cmd`, `run` |
| 9 | [Ошибки](l09_errors/LESSON.md) | `Result`, `?`, `From`, `Box<dyn Error>` | `parse_age`, `sum_numbers`, `parse_pair` |
| 10 | [Трейты](l10_traits/LESSON.md) | `trait`, `dyn`/`impl`, операторы, `Display` | `Animal`, `chorus`, `Vec2` |
| 11 | [Дженерики](l11_generics/LESSON.md) | `<T: Bound>`, `where`, `impl<T>` | `Stack<T>`, `largest`, `count_if`, `sum_all` |
| 12 | [Времена жизни](l12_lifetimes/LESSON.md) | `'a`, структуры со ссылками, `'static` | `Tokenizer<'a>`, `pick`, `words_containing` |
| 13 | [Замыкания](l13_closures/LESSON.md) | `Fn`/`FnMut`/`FnOnce`, `move`, `Box<dyn Fn>` | `make_counter`, `compose`, `retry`, `memoize` |
| 14 | [Итераторы](l14_iterators/LESSON.md) | цепочки (аналог LINQ), свой `Iterator` | `Fib`, `top_n`, `running_totals`, `run_length` |
| 15 | [Умные указатели](l15_smart_pointers/LESSON.md) | `Box`, `Rc`, `RefCell`, `Weak` | `Bst`, `shared_pair`, `tree_sum` |
| 16 | [Разбор и ввод-вывод](l16_parse_io/LESSON.md) | `FromStr`, форматирование, `Read`/`Write`, файлы | `Rgb`, `parse_duration`, `read_numbers` |
| 17 | [Потоки](l17_threads/LESSON.md) | `spawn`, `scope`, `mpsc`, `Send`/`Sync` | `parallel_sum`, `parallel_map`, `fan_in` |
| 18 | [Общее состояние](l18_shared_state/LESSON.md) | `Arc<Mutex>`, `RwLock`, атомики, deadlock | `Cache`, `worker_pool`, `transfer` |
| 19 | [Тестирование и модули](l19_testing/LESSON.md) | `#[test]`, `should_panic`, `mod`/`pub`, `cargo` | `slugify`, `parse_semver` |
| 20 | [Мини-проект: склад](l20_capstone/LESSON.md) | всё вместе: команды, ошибки, `BTreeMap` | `Inventory::exec`, `run_script` |

## Шпаргалка C# → Rust

| C# | Rust |
|---|---|
| `var x = 5;` / изменяемая по умолчанию | `let x = 5;` / `let mut x = 5;` |
| `List<T>`, `Dictionary<K,V>`, `HashSet<T>` | `Vec<T>`, `HashMap<K,V>`, `HashSet<T>` |
| `foreach (var x in xs)` | `for x in &xs` (заимствует), `for x in xs` (потребляет) |
| `null`, `T?` | `Option<T>`: `Some(x)` / `None` |
| `throw`, `try/catch` | `Result<T, E>`, `?`, `match` |
| `x is Foo f` | `if let Foo(f) = x` |
| `interface`, `class : IFoo` | `trait`, `impl Foo for Bar` |
| наследование реализации | композиция + трейты |
| `abstract class` + `switch` по типам | `enum` с данными + `match` |
| `string`, `StringBuilder` | `&str`, `String` |
| `Func<T, R>` | `impl Fn(T) -> R`, `Box<dyn Fn(T) -> R>` |
| LINQ | цепочки итераторов (`filter`/`map`/`collect`) |
| `IDisposable`, `using` | `Drop` (срабатывает автоматически в конце области) |
| `lock`, `Interlocked` | `Mutex<T>`, атомики; общие данные в `Arc` |
| `Task`, `async/await` | потоки (`std::thread`), `async` — через крейт `tokio` |
| `[Fact]` | `#[test]` |
| NuGet, `.csproj` | `crates.io`, `Cargo.toml` |
| `ToString()` | `impl Display` |
| `Equals`/`GetHashCode` | `#[derive(PartialEq, Eq, Hash)]` |

## Десять ловушек (каждая разобрана в уроках)

1. **Перемещение (move)**: `let b = a;` для `String`/`Vec` делает `a` недоступной (урок 2).
2. **Пока есть ссылка на элемент, вектор нельзя менять** (`push` может перевыделить память) (урок 3).
3. **`s.len()` — это байты**, а не символы; срез строки по середине символа паникует (урок 4).
4. **Индексация `v[i]` паникует**, для данных извне — `get(i)` (урок 5).
5. **Порядок обхода `HashMap` случайный**: сортируй ключи или бери `BTreeMap` (урок 6).
6. **Забытая `;` или лишняя `;`** в конце функции: значение блока теряется (урок 1).
7. **`max_by_key` возвращает последний из равных** (урок 14).
8. **`"+5".parse::<u32>()` успешен**: знак принимается (уроки 16, 19).
9. **`Rc`/`RefCell` не потокобезопасны**: для потоков `Arc`/`Mutex`; `RefCell` падает паникой в рантайме при двойном `borrow_mut` (уроки 15, 18).
10. **Забытый `drop(tx)`**: `for x in rx` ждёт вечно; встречные блокировки в разном порядке дают deadlock (уроки 17, 18).

## Что осталось за рамками

`async/await` и `tokio`, макросы (`macro_rules!`, процедурные), `unsafe`, FFI, `serde` (JSON), `clap` (CLI), `thiserror`/`anyhow`. Все они подключаются как крейты через `cargo add` и рассчитаны на тот фундамент, который даёт этот учебник.

## Что дальше

После учебника переходи к [задачам для live coding](../../README.md): 40 задач, отсортированных по сложности в таблице.
