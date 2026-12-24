// ============================================================================
// Урок 11. Дженерики (типы Stack<T> и Pair<T> лежат в types.rs)
// ============================================================================
// Проверка:  cargo test l11_generics
//            cargo test --features solution l11_generics
use super::types::*;
use std::fmt::Display;

impl<T> Stack<T> {
    pub fn new() -> Self {
        todo!()
    }

    pub fn push(&mut self, x: T) {
        todo!()
    }

    /// Снять верхний элемент (последний положенный).
    pub fn pop(&mut self) -> Option<T> {
        todo!()
    }

    /// Посмотреть верхний элемент, не снимая его.
    pub fn peek(&self) -> Option<&T> {
        todo!()
    }

    pub fn len(&self) -> usize {
        todo!()
    }

    pub fn is_empty(&self) -> bool {
        todo!()
    }
}

/// Метод доступен только если `T` можно сравнивать и печатать.
impl<T: PartialOrd + Display> Pair<T> {
    /// Ссылка на больший элемент пары (при равенстве — `a`).
    pub fn larger(&self) -> &T {
        todo!()
    }

    /// Строка "a=<a>, b=<b>".
    pub fn show(&self) -> String {
        todo!()
    }
}

/// Наибольший элемент среза. Пустой срез → `None`. Ограничения: `PartialOrd + Copy`.
pub fn largest<T: PartialOrd + Copy>(v: &[T]) -> Option<T> {
    todo!()
}

/// Сколько элементов удовлетворяют предикату.
pub fn count_if<T, F: Fn(&T) -> bool>(v: &[T], pred: F) -> usize {
    todo!()
}

/// Поменять местами элементы пары разных типов.
pub fn swap_pair<A, B>(p: (A, B)) -> (B, A) {
    todo!()
}

/// Склеить элементы через ", ": [1, 2, 3] → "1, 2, 3". Пустой срез → "".
pub fn join_display<T: Display>(v: &[T]) -> String {
    todo!()
}

/// Сумма элементов любого числового типа: i32, f64, u8...
/// Ограничения: `Copy + std::iter::Sum<T>`. Подсказка: `v.iter().copied().sum()`.
pub fn sum_all<T: Copy + std::iter::Sum<T>>(v: &[T]) -> T {
    todo!()
}
