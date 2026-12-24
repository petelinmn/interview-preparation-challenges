// ============================================================================
// Урок 7. Структуры и методы (типы лежат в types.rs)
// ============================================================================
// Проверка:  cargo test l07_structs
//            cargo test --features solution l07_structs
use super::types::*;

impl Rect {
    /// Конструктор.
    pub fn new(w: f64, h: f64) -> Self {
        todo!()
    }

    /// Квадрат со стороной `side`.
    pub fn square(side: f64) -> Self {
        todo!()
    }

    pub fn area(&self) -> f64 {
        todo!()
    }

    pub fn perimeter(&self) -> f64 {
        todo!()
    }

    /// Это квадрат? (Равенство `w == h` для f64 допустимо: размеры задаются явно.)
    pub fn is_square(&self) -> bool {
        todo!()
    }

    /// Умножить обе стороны на `k` на месте.
    pub fn scale(&mut self, k: f64) {
        todo!()
    }

    /// Помещается ли `self` внутрь `other` без поворота (обе стороны не больше)?
    pub fn fits_into(&self, other: &Rect) -> bool {
        todo!()
    }
}

impl Counter {
    pub fn new() -> Self {
        todo!()
    }

    /// Увеличить на 1 и вернуть новое значение.
    pub fn incr(&mut self) -> u32 {
        todo!()
    }

    pub fn reset(&mut self) {
        todo!()
    }

    pub fn get(&self) -> u32 {
        todo!()
    }
}

impl Account {
    /// Новый счёт с нулевым балансом.
    pub fn new(owner: &str) -> Self {
        todo!()
    }

    /// Построитель: вернуть счёт с заданным начальным балансом (метод с `self`).
    pub fn with_balance(self, balance: i64) -> Self {
        todo!()
    }

    /// Пополнение. `amount <= 0` → `Err(TxError::NonPositive)`.
    pub fn deposit(&mut self, amount: i64) -> Result<(), TxError> {
        todo!()
    }

    /// Снятие. `amount <= 0` → `NonPositive`; не хватает денег →
    /// `Insufficient { needed: amount, available: баланс }`, баланс не меняется.
    pub fn withdraw(&mut self, amount: i64) -> Result<(), TxError> {
        todo!()
    }

    /// Закрыть счёт и отдать имя владельца (метод потребляет объект).
    pub fn into_owner(self) -> String {
        todo!()
    }
}
