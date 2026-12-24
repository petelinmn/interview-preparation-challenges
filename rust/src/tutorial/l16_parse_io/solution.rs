// Решение урока 16.
//
// Разбор:
//  * Rgb::from_str: `s.len() != 7` считает БАЙТЫ, а срезы по байтам на неASCII панически
//    падают, поэтому сначала `is_ascii`. Тогда `&s[1..3]` безопасен.
//    Ловушка: from_str_radix принимает знак ("+f"), поэтому все символы проверяем на hex-цифры заранее.
//  * Display: `{:02x}` — нули слева до двух цифр.
//  * parse_duration: проход по символам, накопление цифр в буфере и применение единицы.
//    Любая нецифра закрывает число; пустой буфер перед единицей — ошибка.
//  * count_lines_words: `lines()` уже отрезает '\n' и учитывает последнюю строку без него.
//  * write_table: writeln! возвращает io::Result, поэтому `?` внутри цикла.
//  * read_numbers: ошибку парсинга превращаем в io::Error, чтобы наружу ходил один тип.
use super::types::*;
use std::fmt;
use std::io::{self, BufRead, Write};
use std::str::FromStr;

impl FromStr for Rgb {
    type Err = String;

    fn from_str(s: &str) -> Result<Self, String> {
        if !s.is_ascii()
            || s.len() != 7
            || !s.starts_with('#')
            || !s[1..].chars().all(|c| c.is_ascii_hexdigit())
        {
            return Err(format!("ожидался формат #RRGGBB, получено {s:?}"));
        }
        let channel = |a: usize| u8::from_str_radix(&s[a..a + 2], 16).map_err(|e| format!("{e}"));
        Ok(Rgb {
            r: channel(1)?,
            g: channel(3)?,
            b: channel(5)?,
        })
    }
}

impl fmt::Display for Rgb {
    fn fmt(&self, f: &mut fmt::Formatter) -> fmt::Result {
        write!(f, "#{:02x}{:02x}{:02x}", self.r, self.g, self.b)
    }
}

pub fn parse_duration(s: &str) -> Result<u64, String> {
    if s.is_empty() {
        return Err("пустая строка".to_string());
    }
    let mut total = 0u64;
    let mut num = String::new();
    for c in s.chars() {
        if c.is_ascii_digit() {
            num.push(c);
            continue;
        }
        if num.is_empty() {
            return Err(format!("перед {c:?} нет числа"));
        }
        let n: u64 = num.parse().map_err(|e| format!("{e}"))?;
        let mult = match c {
            'h' => 3600,
            'm' => 60,
            's' => 1,
            other => return Err(format!("неизвестная единица {other:?}")),
        };
        total += n * mult;
        num.clear();
    }
    if !num.is_empty() {
        return Err("число без единицы".to_string());
    }
    Ok(total)
}

pub fn count_lines_words(reader: impl BufRead) -> io::Result<(usize, usize)> {
    let mut lines = 0;
    let mut words = 0;
    for line in reader.lines() {
        let line = line?;
        lines += 1;
        words += line.split_whitespace().count();
    }
    Ok((lines, words))
}

pub fn write_table(w: &mut impl Write, rows: &[(String, i32)]) -> io::Result<()> {
    for (name, value) in rows {
        writeln!(w, "{name}\t{value}")?;
    }
    Ok(())
}

pub fn read_numbers(reader: impl BufRead) -> io::Result<Vec<i64>> {
    let mut out = Vec::new();
    for line in reader.lines() {
        let line = line?;
        let t = line.trim();
        if t.is_empty() || t.starts_with('#') {
            continue;
        }
        let n = t
            .parse::<i64>()
            .map_err(|e| io::Error::new(io::ErrorKind::InvalidData, format!("{t:?}: {e}")))?;
        out.push(n);
    }
    Ok(out)
}
