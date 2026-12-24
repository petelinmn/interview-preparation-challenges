// Решение урока 12.
//
// Разбор:
//  * Tokenizer::next_token возвращает &'a str (из поля `text: &'a str`), а не
//    привязанный к &mut self срез: поэтому токены можно накопить в Vec и при
//    этом продолжать вызывать next_token (иначе заимствование self было бы активно).
//  * Позиция pos хранится в БАЙТАХ; индексы после trim_start/find — границы символов.
//  * longest_line: elision даёт результату время жизни единственного параметра.
//    Первый максимум: заменяем только при строгом `>`.
//  * pick / words_containing: явные времена жизни, чтобы не связывать результат с лишним аргументом.
//  * split_first_word: оба куска — срезы одного входа; trim_start у остатка.
use super::types::*;

impl<'a> Tokenizer<'a> {
    pub fn new(text: &'a str) -> Self {
        Tokenizer { text, pos: 0 }
    }

    pub fn next_token(&mut self) -> Option<&'a str> {
        let rest = &self.text[self.pos..];
        let trimmed = rest.trim_start();
        if trimmed.is_empty() {
            self.pos = self.text.len();
            return None;
        }
        let start = self.pos + (rest.len() - trimmed.len());
        let len = trimmed.find(char::is_whitespace).unwrap_or(trimmed.len());
        self.pos = start + len;
        Some(&self.text[start..start + len])
    }
}

pub fn longest_line(text: &str) -> &str {
    text.lines()
        .fold("", |best, l| if l.len() > best.len() { l } else { best })
}

pub fn pick<'a, 'b>(a: &'a str, _b: &'b str) -> &'a str {
    a
}

pub fn split_first_word(s: &str) -> (&str, &str) {
    let s = s.trim_start();
    match s.find(char::is_whitespace) {
        Some(i) => (&s[..i], s[i..].trim_start()),
        None => (s, ""),
    }
}

pub fn words_containing<'a>(text: &'a str, needle: &str) -> Vec<&'a str> {
    text.split_whitespace()
        .filter(|w| w.contains(needle))
        .collect()
}

pub fn status_name(code: u16) -> &'static str {
    match code {
        200 => "OK",
        404 => "Not Found",
        500 => "Internal Server Error",
        _ => "Unknown",
    }
}
