//! Типы урока 7 (общие для заготовки и решения).

#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Rect {
    pub w: f64,
    pub h: f64,
}

#[derive(Debug, Default, Clone, PartialEq)]
pub struct Counter {
    pub count: u32,
}

#[derive(Debug, Clone, PartialEq)]
pub struct Account {
    pub owner: String,
    pub balance: i64,
}

#[derive(Debug, Clone, PartialEq)]
pub enum TxError {
    /// Сумма должна быть строго положительной.
    NonPositive,
    /// Не хватает денег: нужно `needed`, доступно `available`.
    Insufficient { needed: i64, available: i64 },
}
