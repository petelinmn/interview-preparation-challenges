//! Типы урока 9 (общие для заготовки и решения).
//! `Display` и `From<ParseIntError>` для `ParseError` пишет учащийся в stub.rs.

#[derive(Debug, PartialEq, Clone)]
pub enum ParseError {
    /// Пустая строка.
    Empty,
    /// Не число; внутри текст ошибки разбора.
    BadNumber(String),
    /// Число вне допустимого диапазона.
    OutOfRange { value: i64, min: i64, max: i64 },
}

impl std::error::Error for ParseError {}
