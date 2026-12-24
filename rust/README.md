# Rust: задачи для live coding

Крейт `interview_rust` (edition 2024, только стандартная библиотека). Команды запускай из этой папки.

Нет опыта в Rust? Начни с [учебника для .NET-разработчика](src/tutorial/README.md): 20 коротких уроков с мини-упражнениями, рассчитанных на 2–3 дня.

## Как работать

1. Открой `src/tNN_name/stub.rs`: условие, вопросы интервьюеру и заготовка с `todo!()`.
2. Реши, запусти тесты заготовки: `cargo test tNN_name` (пока не решишь, тесты падают).
3. Сверься с `solution.rs` (разбор в комментарии). Прогнать тесты против эталона: `cargo test --features solution tNN_name`.

Заготовки лежат в `stub.rs`, но подключаются по умолчанию; фича `solution` подменяет их на `solution.rs`. Тесты (`tests.rs`) одни и те же.

## Задачи

| № | Задача | Сложность | Что тренирует |
|---|---|---|---|
| 1 | [Самые частые слова](src/t01_wordfreq/stub.rs) | лёгкая | строки и `char`, `HashMap`, сортировка |
| 2 | [RPN-калькулятор](src/t02_rpn/stub.rs) | лёгкая | `enum` ошибок, `Display`, `Error`, `?` |
| 3 | [Парсер настроек](src/t03_config/stub.rs) | лёгкая | `split_once`, `Result`, lifetime `'a` |
| 4 | [Фигуры](src/t04_shapes/stub.rs) | лёгкая | трейты, `dyn`/`impl`, `Option` |
| 7 | [Дробь](src/t07_fraction/stub.rs) | лёгкая | перегрузка операторов, `Ord`, `FromStr`, `Display` |
| 8 | [Парные скобки](src/t08_brackets/stub.rs) | лёгкая | стек, `enum` с данными, позиции в символах |
| 13 | [Конфигурация сервера](src/t13_conversions/stub.rs) | лёгкая | `From`, `TryFrom`, `FromStr`, `?`, `source()` |
| 15 | [Структуры на двух стеках](src/t15_two_stacks/stub.rs) | лёгкая | `MinStack`, очередь из двух стеков, амортизация, монотонная очередь |
| 17 | [Интервалы](src/t17_intervals/stub.rs) | лёгкая | полуинтервалы, слияние, вставка, sweep line, свободные слоты |
| 21 | [Builder для HTTP-запроса](src/t21_builder/stub.rs) | лёгкая | `self -> Self`, `impl Into<String>`, валидация в `build()`, порядок ошибок |
| 22 | [Автомат заказа](src/t22_state_machine/stub.rs) | лёгкая | `enum` с данными, исчерпывающий `match`, чистый `apply`, `mem::replace` |
| 23 | [`Cow<str>`](src/t23_cow/stub.rs) | лёгкая | `Cow::Borrowed` без копий, один проход, границы символов, `to_snake_case` |
| 24 | [Замыкания](src/t24_closures/stub.rs) | лёгкая | `Fn`/`FnMut`/`FnOnce`, `impl Fn`, `move`, `memoize`, `Box<dyn Fn>` |
| 27 | [Банк](src/t27_bank/stub.rs) | лёгкая | свои ошибки, `Display`/`Error`, `checked_*`, атомарный перевод |
| 28 | [Склад](src/t28_inventory/stub.rs) | лёгкая | `entry` API, `BTreeMap`, детерминизм, атомарный заказ без отката |
| 34 | [Перенос строк и выравнивание](src/t34_wrap/stub.rs) | лёгкая | символы против байтов, жадная упаковка, `justify`, `…` |
| 36 | [DSU и остовное дерево](src/t36_union_find/stub.rs) | лёгкая | сжатие путей без рекурсии, объединение по размеру, Краскал |
| 5 | [Параллельная обработка](src/t05_parallel/stub.rs) | средняя | `thread::scope`, `Arc<Mutex>`, `mpsc` |
| 6 | [LRU-кэш](src/t06_lru/stub.rs) | средняя | дженерики, `HashMap`, `VecDeque` |
| 9 | [Стек на связном списке](src/t09_stack_list/stub.rs) | средняя | `Box`, `Option::take`, итераторы с lifetime, `Drop` |
| 10 | [Двоичное дерево поиска](src/t10_bintree/stub.rs) | средняя | `Option<Box<Node>>`, итеративные обходы, удаление |
| 11 | [Калькулятор выражений](src/t11_expr/stub.rs) | средняя | токенизатор, рекурсивный спуск, ошибки с позициями |
| 12 | [Итераторы и адаптеры](src/t12_iterators/stub.rs) | средняя | `Iterator`, `impl Trait`, extension trait, `BinaryHeap` |
| 14 | [Дерево каталогов](src/t14_rc_tree/stub.rs) | средняя | `Rc`, `Weak`, `RefCell`, отсутствие циклов |
| 16 | [Кэш с TTL и внедряемыми часами](src/t16_ttl_clock/stub.rs) | средняя | трейт `Clock`, `impl Clock for Rc<T>`, борроу-чекер при удалении, вытеснение |
| 18 | [Топологическая сортировка](src/t18_toposort/stub.rs) | средняя | алгоритм Кана, `BinaryHeap<Reverse>`, детерминизм, ошибки, слои, без рекурсии |
| 19 | [Семантические версии](src/t19_semver/stub.rs) | средняя | `FromStr`, ручной `Ord`, пререлизы, `enum` с порядком вариантов, caret |
| 20 | [Матрица и операторы](src/t20_matrix/stub.rs) | средняя | `Add`/`Mul`/`Neg` для `&T`, `Index<(usize, usize)>`, `checked_*`, `Display`, возведение в степень |
| 25 | [Пул потоков](src/t25_threadpool/stub.rs) | средняя | `mpsc`, `Arc<Mutex<Receiver>>`, graceful `Drop`, `catch_unwind`, порядок результатов |
| 29 | [Сортировка и поиск](src/t29_sorting/stub.rs) | средняя | устойчивая сортировка слиянием, quickselect, `lower_bound`, инверсии |
| 30 | [Кратчайшие пути (Дейкстра)](src/t30_dijkstra/stub.rs) | средняя | `BinaryHeap<Reverse>`, устаревшие записи, восстановление пути, без рекурсии |
| 32 | [Времена жизни: токенизатор](src/t32_lifetimes/stub.rs) | средняя | `Token<'a>`, `Item = Token<'a>`, срезы без копий, границы символов |
| 33 | [Префиксное дерево](src/t33_trie/stub.rs) | средняя | `BTreeMap<char, Node>`, `&mut` курсор, удаление с очисткой веток, юникод |
| 35 | [Наблюдатель](src/t35_observer/stub.rs) | средняя | `Weak<dyn Trait>`, `ptr::addr_eq`, реентерабельность `RefCell`, снимок списка |
| 38 | [Кучи: медиана, топ-K](src/t38_heaps/stub.rs) | средняя | `BinaryHeap`, `Reverse`, `total_cmp`, `peek_mut`, слияние списков |
| 40 | [Ограничители частоты](src/t40_rate_limit/stub.rs) | средняя | token bucket на милли-токенах, скользящее окно, `Clock`, `time_until` |
| 26 | [Потокобезопасный кэш](src/t26_shared_cache/stub.rs) | сложная | `Arc<RwLock<HashMap>>`, `OnceLock` на ключ, init вне блокировки, паника в init |
| 31 | [Парсер и печать JSON](src/t31_json/stub.rs) | сложная | рекурсивный `enum`, курсор по `&str`, суррогатные пары, лимит глубины, round-trip |
| 37 | [Конвейер на потоках](src/t37_pipeline/stub.rs) | сложная | `sync_channel`, обратное давление, распространение остановки, паника стадии |
| 39 | [LRU за O(1) на арене](src/t39_lru_arena/stub.rs) | сложная | индексы вместо указателей, двусвязный список в `Vec`, список свободных слотов |

## Структура

```
src/tutorial/lNN_тема/   учебник: LESSON.md, demo.rs, stub.rs, solution.rs, tests.rs (+ types.rs)
src/tNN_name/
  mod.rs        выбирает stub или solution по фиче
  stub.rs       условие и заготовка
  solution.rs   решение с разбором
  tests.rs      тесты
```
