# Rust: задачи для live coding

Крейт `interview_rust` (edition 2024, только стандартная библиотека). Команды запускай из этой папки.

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
| 5 | [Параллельная обработка](src/t05_parallel/stub.rs) | средняя | `thread::scope`, `Arc<Mutex>`, `mpsc` |
| 6 | [LRU-кэш](src/t06_lru/stub.rs) | средняя | дженерики, `HashMap`, `VecDeque` |

## Структура

```
src/tNN_name/
  mod.rs        выбирает stub или solution по фиче
  stub.rs       условие и заготовка
  solution.rs   решение с разбором
  tests.rs      тесты
```
