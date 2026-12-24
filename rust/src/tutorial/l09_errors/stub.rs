// ============================================================================
// Урок 9. Ошибки (типы лежат в types.rs)
// ============================================================================
// Проверка:  cargo test l09_errors
//            cargo test --features solution l09_errors
use super::types::*;
use std::error::Error;
use std::fmt;
use std::num::ParseIntError;

/// Текст ошибки для людей:
///   Empty                         → "empty input"
///   BadNumber(msg)                → "bad number: {msg}"
///   OutOfRange { value, min, max } → "{value} is out of range {min}..={max}"
impl fmt::Display for ParseError {
    fn fmt(&self, f: &mut fmt::Formatter) -> fmt::Result {
        todo!()
    }
}

/// Позволяет оператору `?` превращать `ParseIntError` в `ParseError::BadNumber(текст ошибки)`.
impl From<ParseIntError> for ParseError {
    fn from(e: ParseIntError) -> Self {
        todo!()
    }
}

/// Возраст 0..=150. Пробелы по краям игнорируются.
/// "" (или одни пробелы) → Empty; не число → BadNumber (через `?` и From);
/// вне диапазона → OutOfRange { value, min: 0, max: 150 }.
/// Парси в i64, чтобы большие числа давали OutOfRange, а не BadNumber.
pub fn parse_age(s: &str) -> Result<u8, ParseError> {
    todo!()
}

/// Сумма чисел, записанных через запятую: "1, 2,3" → 6.
/// Пустая строка → Empty. Любой элемент не число → BadNumber (остановиться на первом).
/// Подсказка: `map(...)` + `collect::<Result<Vec<_>, _>>()?`.
pub fn sum_numbers(s: &str) -> Result<i64, ParseError> {
    todo!()
}

/// "3,4" → (3, 4). Ошибка — `Box<dyn Error>`:
///  * не ровно два числа через запятую → ошибка с текстом "expected two numbers";
///  * число не разобралось → ошибка парсинга (через `?`).
pub fn parse_pair(s: &str) -> Result<(i32, i32), Box<dyn Error>> {
    todo!()
}

/// Элемент по индексу или текст "index {i} out of range". Подсказка: `ok_or_else`.
pub fn get_or_err(v: &[i32], i: usize) -> Result<i32, String> {
    todo!()
}
