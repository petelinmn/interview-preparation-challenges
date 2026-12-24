use std::collections::HashMap;

// ============================================================================
// Задача 32: времена жизни — токенизатор без копирования
// ============================================================================
//
// Контекст. Разбор большого текста без аллокаций: токены — это срезы исходной
// строки. Нужно правильно расставить времена жизни, чтобы токены могли
// пережить сам токенизатор (но не исходный текст).
//
// Требования:
//   1. Tokenizer<'a>::new(src: &'a str) — итератор по Token<'a>.
//      Token<'a> { kind: Kind, text: &'a str, start: usize } (start — байтовое
//      смещение в src). Kind: Word, Number, Symbol.
//        - пробельные символы пропускаются;
//        - Word: [буква или '_'] за которой идут [буквы, цифры, '_']; буква —
//          char::is_alphabetic (кириллица считается);
//        - Number: цифры, опционально одна '.' между цифрами ("3.14"; в
//          "3." точка — отдельный Symbol; "1.2.3" — Number("1.2"), Symbol('.'),
//          Number("3"));
//        - Symbol: любой другой одиночный символ (char целиком, юникод).
//      text каждого токена — срез src (тот же буфер, без копий).
//   2. Токены можно собирать в Vec<Token<'a>> и использовать после того, как
//      сам Tokenizer уничтожен (но пока жив src).
//   3. longest_common_prefix<'a>(words: &[&'a str]) -> &'a str: самый длинный
//      общий префикс (по символам, не по байтам); для пустого списка — "".
//      Результат — срез ПЕРВОГО слова.
//   4. longest_line(text: &str) -> Option<&str>: самая длинная по числу СИМВОЛОВ
//      строка (при равенстве — первая); None для пустого текста.
//   5. split_pair<'a>(s: &'a str, sep: char) -> Option<(&'a str, &'a str)>:
//      делит по ПЕРВОМУ вхождению sep, обе части — trim; None, если sep нет.
//   6. WordStats<'a>: new(text: &'a str); most_common(&self) -> Option<(&'a str, usize)>
//      — самое частое слово (без учёта регистра НЕ нужно: слова как в тексте;
//      слово = последовательность char::is_alphanumeric), при равенстве — меньшее
//      лексикографически; counts(&self) -> HashMap<&'a str, usize>.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Юникод? Нужны ли позиции строка/столбец?
//     Потоковый ввод вместо &str?)
//   - Почему Token<'a> привязан к src, а не к &mut Tokenizer?
//   - Что произойдёт при `fn longest<'a>(a: &'a str, b: &str) -> &'a str`, если
//     вернуть b? Почему компилятор откажет?
//   - Чем 'static отличается от 'a и когда &'static str уместен?
//
// Проверка:  cargo test t32_lifetimes
//            cargo test --features solution t32_lifetimes   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Tokenizer хранит src: &'a str и pos: usize; next() возвращает
//      Option<Token<'a>> (именно 'a, не время жизни &mut self).
//   2. Для граней символов используй char_indices и len_utf8.
// ============================================================================

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Kind {
    Word,
    Number,
    Symbol,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Token<'a> {
    pub kind: Kind,
    pub text: &'a str,
    pub start: usize,
}

pub struct Tokenizer<'a> {
    // TODO: поля
    _src: &'a str,
}

impl<'a> Tokenizer<'a> {
    pub fn new(_src: &'a str) -> Self {
        todo!()
    }
}

impl<'a> Iterator for Tokenizer<'a> {
    type Item = Token<'a>;

    fn next(&mut self) -> Option<Token<'a>> {
        todo!()
    }
}

pub fn longest_common_prefix<'a>(_words: &[&'a str]) -> &'a str {
    todo!()
}

pub fn longest_line(_text: &str) -> Option<&str> {
    todo!()
}

pub fn split_pair<'a>(_s: &'a str, _sep: char) -> Option<(&'a str, &'a str)> {
    todo!()
}

pub struct WordStats<'a> {
    // TODO: поля
    _text: &'a str,
}

impl<'a> WordStats<'a> {
    pub fn new(_text: &'a str) -> Self {
        todo!()
    }

    pub fn most_common(&self) -> Option<(&'a str, usize)> {
        todo!()
    }

    pub fn counts(&self) -> HashMap<&'a str, usize> {
        todo!()
    }
}
