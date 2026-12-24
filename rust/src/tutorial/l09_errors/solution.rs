// Решение урока 9.
//
// Разбор:
//  * Display через `write!`: тот же синтаксис форматирования, что у println!.
//  * From<ParseIntError> — «мост» для `?`: в parse_age достаточно `s.parse()?`.
//  * parse_age парсит в i64 и проверяет диапазон вручную: u8::from_str отдал бы
//    BadNumber для 300, а по условию это OutOfRange.
//  * sum_numbers: collect в Result<Vec<_>, _> прерывается на первой ошибке.
//  * parse_pair: строка превращается в Box<dyn Error> через `.into()`,
//    а ParseIntError — автоматически через `?`.
use super::types::*;
use std::error::Error;
use std::fmt;
use std::num::ParseIntError;

impl fmt::Display for ParseError {
    fn fmt(&self, f: &mut fmt::Formatter) -> fmt::Result {
        match self {
            ParseError::Empty => write!(f, "empty input"),
            ParseError::BadNumber(msg) => write!(f, "bad number: {msg}"),
            ParseError::OutOfRange { value, min, max } => {
                write!(f, "{value} is out of range {min}..={max}")
            }
        }
    }
}

impl From<ParseIntError> for ParseError {
    fn from(e: ParseIntError) -> Self {
        ParseError::BadNumber(e.to_string())
    }
}

pub fn parse_age(s: &str) -> Result<u8, ParseError> {
    let s = s.trim();
    if s.is_empty() {
        return Err(ParseError::Empty);
    }
    let value: i64 = s.parse()?;
    if !(0..=150).contains(&value) {
        return Err(ParseError::OutOfRange {
            value,
            min: 0,
            max: 150,
        });
    }
    Ok(value as u8)
}

pub fn sum_numbers(s: &str) -> Result<i64, ParseError> {
    if s.trim().is_empty() {
        return Err(ParseError::Empty);
    }
    let nums = s
        .split(',')
        .map(|p| p.trim().parse::<i64>())
        .collect::<Result<Vec<_>, _>>()?;
    Ok(nums.iter().sum())
}

pub fn parse_pair(s: &str) -> Result<(i32, i32), Box<dyn Error>> {
    let parts: Vec<&str> = s.split(',').collect();
    let [a, b] = parts.as_slice() else {
        return Err("expected two numbers".into());
    };
    Ok((a.trim().parse()?, b.trim().parse()?))
}

pub fn get_or_err(v: &[i32], i: usize) -> Result<i32, String> {
    v.get(i)
        .copied()
        .ok_or_else(|| format!("index {i} out of range"))
}
