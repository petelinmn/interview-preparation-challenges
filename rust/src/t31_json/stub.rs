use std::collections::BTreeMap;
use std::fmt;

// ============================================================================
// Задача 31: парсер и сериализатор JSON на рекурсивном enum
// ============================================================================
//
// Контекст. Написать с нуля маленький JSON: разбор строки в дерево значений и
// обратно. Упражнение на рекурсивные типы, &str-курсор и аккуратные ошибки.
//
// Json: Null, Bool(bool), Number(f64), String(String), Array(Vec<Json>),
// Object(BTreeMap<String, Json>).
//
// Требования:
//   1. parse(input: &str) -> Result<Json, ParseError>. ParseError { pos, msg }:
//      pos — смещение в БАЙТАХ входа, где обнаружена ошибка (msg — любой
//      осмысленный текст на английском).
//   2. Грамматика: пробелы между токенами (пробел, \t, \n, \r) игнорируются;
//      null / true / false; числа по JSON (-?int[.frac][e[+-]exp], БЕЗ
//      ведущих нулей: "01" — ошибка, "-" — ошибка, ".5" и "5." — ошибки);
//      строки с экранированием: \" \\ \/ \b \f \n \r \t и \uXXXX (в том числе
//      суррогатные пары \uD83D\uDE00; одиночный суррогат — ошибка);
//      управляющие символы (< 0x20) внутри строки — ошибка.
//      Массивы и объекты; дубликаты ключей — побеждает ПОСЛЕДНИЙ.
//      Запятая в конце ("[1,]") — ошибка. После значения — только пробелы.
//   3. Глубина вложенности > 128 -> ошибка (а не переполнение стека).
//   4. Display: компактная запись без пробелов; ключи объекта в порядке
//      BTreeMap; строки экранируются (" \ и управляющие как \n, \t, \r,
//      \b, \f или \u00XX); числа: целые без ".0" (3, -7, 1e21 допустимо
//      как 1e21), NaN/бесконечность записывать нельзя — выведи null.
//   5. Round-trip: parse(&v.to_string()) == Ok(v) для любых значений без
//      NaN/inf.
//   6. Помощники: Json::get(&self, key) -> Option<&Json> (для объектов) и
//      Json::at(&self, idx) -> Option<&Json> (для массивов).
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Точные большие числа — f64 теряет?
//     Сохранять порядок ключей? Потоковый разбор? Комментарии?)
//   - Как хранить позицию курсора: &str + usize или итератор по char_indices?
//   - Почему глубину надо ограничивать и где её считать?
//   - Почему ключи в BTreeMap, а не HashMap (детерминированный вывод)?
//
// Проверка:  cargo test t31_json
//            cargo test --features solution t31_json   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Парсер: struct P<'a> { s: &'a [u8], pos: usize, depth: usize }.
//   2. Числа: найди границы по грамматике, затем str::parse::<f64>().
//   3. Суррогаты: 0xD800..=0xDBFF + 0xDC00..=0xDFFF -> char::from_u32.
// ============================================================================

#[derive(Debug, Clone, PartialEq)]
pub enum Json {
    Null,
    Bool(bool),
    Number(f64),
    String(String),
    Array(Vec<Json>),
    Object(BTreeMap<String, Json>),
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ParseError {
    pub pos: usize,
    pub msg: String,
}

impl fmt::Display for ParseError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        write!(f, "{} at byte {}", self.msg, self.pos)
    }
}

impl std::error::Error for ParseError {}

pub fn parse(_input: &str) -> Result<Json, ParseError> {
    todo!()
}

impl Json {
    pub fn get(&self, _key: &str) -> Option<&Json> {
        todo!()
    }

    pub fn at(&self, _idx: usize) -> Option<&Json> {
        todo!()
    }
}

impl fmt::Display for Json {
    fn fmt(&self, _f: &mut fmt::Formatter<'_>) -> fmt::Result {
        todo!()
    }
}
