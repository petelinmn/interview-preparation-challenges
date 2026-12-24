// ============================================================================
// Урок 17. Потоки и каналы
// ============================================================================
// Проверка:  cargo test l17_threads
//            cargo test --features solution l17_threads

/// Запустить `n` потоков; поток с номером `i` возвращает `i * i`.
/// Результаты в порядке номеров: `spawn_squares(4) == [0, 1, 4, 9]`.
/// Подсказка: `thread::spawn(move || ...)`, собрать `JoinHandle`ы, затем `join()`.
pub fn spawn_squares(n: usize) -> Vec<usize> {
    todo!()
}

/// Сумма среза в `parts` потоков (каждый берёт свой кусок через `chunks`).
/// `parts == 0` считать за 1; пустой срез → 0.
/// Подсказка: `thread::scope`, чтобы не копировать данные.
pub fn parallel_sum(v: &[i64], parts: usize) -> i64 {
    todo!()
}

/// Применить `f` к каждому элементу в `parts` потоков, порядок результата сохраняется.
/// `parts == 0` считать за 1. `f` разделяется потоками, поэтому `Sync`.
pub fn parallel_map(v: &[i32], parts: usize, f: impl Fn(i32) -> i32 + Sync) -> Vec<i32> {
    todo!()
}

/// `workers` потоков; поток `w` отправляет по каналу значения `w * 1000 + i` для i в 0..per_worker.
/// Вернуть ВСЕ значения, отсортированные. Не забудь `drop(tx)` в главном потоке.
pub fn fan_in(workers: usize, per_worker: usize) -> Vec<usize> {
    todo!()
}

/// Выполнить `f` в отдельном потоке. Паника внутри → `None`, иначе `Some(результат)`.
pub fn run_isolated<F: FnOnce() -> i32 + Send + 'static>(f: F) -> Option<i32> {
    todo!()
}
