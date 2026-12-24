// ============================================================================
// Урок 12. Времена жизни (тип Tokenizer<'a> лежит в types.rs)
// ============================================================================
// Проверка:  cargo test l12_lifetimes
//            cargo test --features solution l12_lifetimes
use super::types::*;

impl<'a> Tokenizer<'a> {
    pub fn new(text: &'a str) -> Self {
        todo!()
    }

    /// Следующее слово (последовательность не пробельных символов) или `None`,
    /// когда слова закончились. Возвращает срез ИСХОДНОГО текста с временем жизни `'a`:
    /// слова остаются валидными, даже если токенизатор уже уничтожен.
    /// Подсказка: `trim_start`, `find(char::is_whitespace)`, обновить `self.pos`.
    pub fn next_token(&mut self) -> Option<&'a str> {
        todo!()
    }
}

/// Самая длинная строка текста (по числу байт; при равенстве — первая).
/// Пустой текст → "". Подсказка: `lines()`, `max_by_key` вернёт ПОСЛЕДНИЙ максимум,
/// поэтому используй `fold` или `rev`.
pub fn longest_line(text: &str) -> &str {
    todo!()
}

/// Вернуть `a`. Результат привязан ТОЛЬКО к `a`: `b` может быть уничтожена раньше.
pub fn pick<'a, 'b>(a: &'a str, b: &'b str) -> &'a str {
    todo!()
}

/// Разделить на первое слово и остаток без ведущих пробелов:
/// "  hello   big world" → ("hello", "big world"); "one" → ("one", ""); "" → ("", "").
pub fn split_first_word(s: &str) -> (&str, &str) {
    todo!()
}

/// Слова текста, содержащие `needle`. Результат живёт столько же, сколько `text`,
/// а `needle` может быть уничтожен сразу после вызова.
pub fn words_containing<'a>(text: &'a str, needle: &str) -> Vec<&'a str> {
    todo!()
}

/// Имя статус-кода: 200 → "OK", 404 → "Not Found", 500 → "Internal Server Error",
/// иначе "Unknown". Возвращаемое время жизни `'static`: все варианты — литералы.
pub fn status_name(code: u16) -> &'static str {
    todo!()
}
