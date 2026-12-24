// ============================================================================
// Урок 18. Общее состояние (тип Cache лежит в types.rs)
// ============================================================================
// Проверка:  cargo test l18_shared_state
//            cargo test --features solution l18_shared_state
use super::types::*;
use std::sync::Mutex;

/// `threads` потоков, каждый прибавляет к общему счётчику `per_thread` раз по единице
/// (`Arc<Mutex<usize>>`). Вернуть итог.
pub fn count_with_mutex(threads: usize, per_thread: usize) -> usize {
    todo!()
}

/// То же, но на `AtomicUsize` (без мьютекса).
pub fn count_with_atomic(threads: usize, per_thread: usize) -> usize {
    todo!()
}

impl Cache {
    pub fn new() -> Self {
        todo!()
    }

    /// Значение по ключу (читающая блокировка).
    pub fn get(&self, key: &str) -> Option<i32> {
        todo!()
    }

    /// Положить значение (пишущая блокировка), вернуть прежнее.
    pub fn put(&self, key: &str, value: i32) -> Option<i32> {
        todo!()
    }

    pub fn len(&self) -> usize {
        todo!()
    }

    /// Вернуть значение; если ключа нет — вычислить `f()`, сохранить и вернуть.
    /// `f` вызывается не более одного раза на ключ даже при гонке потоков:
    /// сначала быстрый путь под `read`, потом `write` и `entry(...).or_insert_with(f)`.
    pub fn get_or_compute(&self, key: &str, f: impl FnOnce() -> i32) -> i32 {
        todo!()
    }
}

/// Пул из `workers` потоков (0 считать за 1). Задания (`jobs`) раздаются через канал,
/// получатель делится между потоками как `Arc<Mutex<Receiver<u32>>>`; каждый поток
/// считает квадрат задания и отправляет результат в другой канал.
/// Вернуть квадраты, отсортированные по возрастанию.
pub fn worker_pool(jobs: Vec<u32>, workers: usize) -> Vec<u64> {
    todo!()
}

/// Перевод между счетами `accounts[from]` → `accounts[to]`.
///  * `from == to` или индекс вне границ → `Err("bad index")`, без блокировок и паники;
///  * `amount > баланса` → `Err("insufficient funds")`, балансы не меняются;
///  * иначе балансы меняются, `Ok(())`.
/// Чтобы два встречных перевода не заблокировали друг друга, захватывай замки
/// ВСЕГДА в порядке возрастания индекса, независимо от направления.
pub fn transfer(
    accounts: &[Mutex<i64>],
    from: usize,
    to: usize,
    amount: i64,
) -> Result<(), String> {
    todo!()
}
