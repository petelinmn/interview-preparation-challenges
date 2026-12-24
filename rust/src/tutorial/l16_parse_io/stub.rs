// ============================================================================
// Урок 16. Разбор и ввод-вывод (тип Rgb лежит в types.rs)
// ============================================================================
// Проверка:  cargo test l16_parse_io
//            cargo test --features solution l16_parse_io
use super::types::*;
use std::fmt;
use std::io::{self, BufRead, Write};
use std::str::FromStr;

/// Разбор "#RRGGBB" (шестнадцатеричные цифры любого регистра): "#ff8000" → Rgb { 255, 128, 0 }.
/// Ошибка (`String` с любым текстом): нет '#', не 7 символов, не hex.
/// Подсказка: `u8::from_str_radix(&s[1..3], 16)`; длину проверяй в БАЙТАХ и ASCII-ность тоже.
/// Ловушка: `from_str_radix` принимает знак ("+f" разбирается как 15), проверь hex-цифры сам.
impl FromStr for Rgb {
    type Err = String;

    fn from_str(s: &str) -> Result<Self, String> {
        todo!()
    }
}

/// Обратно: "#ff8000" (строчные hex-цифры, по две на канал). Подсказка: `{:02x}`.
impl fmt::Display for Rgb {
    fn fmt(&self, f: &mut fmt::Formatter) -> fmt::Result {
        todo!()
    }
}

/// "1h30m15s" → 5415 секунд. Единицы: h, m, s; порядок и повторение свободны ("90s", "2m1h").
/// Ошибка: пустая строка, число без единицы ("15"), единица без числа ("h"), неизвестная единица.
pub fn parse_duration(s: &str) -> Result<u64, String> {
    todo!()
}

/// Число строк и число слов (разделённых пробельными символами) во вводе.
/// Последняя строка без '\n' тоже считается. Принимает любой `BufRead` (файл, Cursor...).
pub fn count_lines_words(reader: impl BufRead) -> io::Result<(usize, usize)> {
    todo!()
}

/// Записать таблицу: на каждую пару строка "имя\tзначение\n".
pub fn write_table(w: &mut impl Write, rows: &[(String, i32)]) -> io::Result<()> {
    todo!()
}

/// Прочитать числа по одному на строке. Пустые строки и строки, начинающиеся с '#'
/// (после trim), пропускаются. Не число → `io::Error` вида `InvalidData`.
pub fn read_numbers(reader: impl BufRead) -> io::Result<Vec<i64>> {
    todo!()
}
