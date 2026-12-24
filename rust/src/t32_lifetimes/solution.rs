use std::collections::HashMap;

// ============================================================================
// РЕШЕНИЕ задачи 32. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: юникод и графемы, нужны ли строка/столбец, потоковый
// вход (BufRead) вместо &str, нужна ли поддержка комментариев и строк.
//
// Разбор.
//   - Токен хранит &'a str — срез ИСХОДНОГО текста. Главное: в
//     `impl<'a> Iterator for Tokenizer<'a> { type Item = Token<'a>; ... }`
//     время жизни Item — 'a, а не время заимствования &mut self. Поэтому токены
//     не держат токенизатор: его можно уничтожить, а токены останутся жить
//     пока жив src. Это отличает итератор «по заимствованию» от «по
//     владению» (lending iterator, невозможный в Iterator).
//   - Границы символов: pos — байтовое смещение; перебор через
//     char_indices/chars и сдвиг на len_utf8. Срез по середине символа
//     паникует, поэтому границы берём только из итератора символов.
//   - longest_common_prefix: результат — срез первого слова, поэтому время
//     жизни 'a общее с элементами слайса (а не с самим слайсом &[&'a str]).
//     Сравнение по символам, а не по байтам: общий байтовый префикс мог бы
//     разрезать символ.
//   - longest_line принимает &str и возвращает &str с тем же (элидированным)
//     временем жизни — правило элизии: один входной lifetime.
//   - Если параметров-ссылок несколько, компилятор не знает, откуда результат:
//     `fn pick(a: &str, b: &str) -> &str` не скомпилируется — нужно явное 'a.
//   - WordStats<'a> хранит &'a str, а most_common возвращает &'a str — из
//     данных, а не из &self: результат переживёт саму статистику.
//   - 'static — «живёт всю программу» (строковые литералы), а 'a — любое, что
//     даёт вызывающий.
//
// Что обычно спрашивают дальше:
//   - Структуры со ссылками и самоссылающиеся типы (почему нельзя), Pin,
//     variance (ковариантность 'a), higher-ranked lifetimes (for<'a>).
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
    src: &'a str,
    pos: usize,
}

impl<'a> Tokenizer<'a> {
    pub fn new(src: &'a str) -> Self {
        Tokenizer { src, pos: 0 }
    }
}

impl<'a> Iterator for Tokenizer<'a> {
    type Item = Token<'a>;

    fn next(&mut self) -> Option<Token<'a>> {
        let rest = &self.src[self.pos..];
        let trimmed = rest.trim_start();
        self.pos += rest.len() - trimmed.len();
        let start = self.pos;
        let first = trimmed.chars().next()?;

        let (kind, len) = if first.is_alphabetic() || first == '_' {
            let len = trimmed
                .char_indices()
                .find(|&(_, c)| !(c.is_alphanumeric() || c == '_'))
                .map_or(trimmed.len(), |(i, _)| i);
            (Kind::Word, len)
        } else if first.is_ascii_digit() {
            let bytes = trimmed.as_bytes();
            let mut i = 0;
            while i < bytes.len() && bytes[i].is_ascii_digit() {
                i += 1;
            }
            if i + 1 < bytes.len() && bytes[i] == b'.' && bytes[i + 1].is_ascii_digit() {
                i += 1;
                while i < bytes.len() && bytes[i].is_ascii_digit() {
                    i += 1;
                }
            }
            (Kind::Number, i)
        } else {
            (Kind::Symbol, first.len_utf8())
        };
        let text: &'a str = &self.src[start..start + len];
        self.pos = start + len;
        Some(Token { kind, text, start })
    }
}

pub fn longest_common_prefix<'a>(words: &[&'a str]) -> &'a str {
    let Some(&first) = words.first() else {
        return "";
    };
    let mut end = first.len();
    for w in &words[1..] {
        let common: usize = first
            .char_indices()
            .zip(w.chars())
            .take_while(|&((_, a), b)| a == b)
            .map(|((i, a), _)| i + a.len_utf8())
            .last()
            .unwrap_or(0);
        end = end.min(common);
    }
    &first[..end]
}

pub fn longest_line(text: &str) -> Option<&str> {
    let mut best: Option<&str> = None;
    for line in text.lines() {
        if best.is_none_or(|b| line.chars().count() > b.chars().count()) {
            best = Some(line);
        }
    }
    best
}

pub fn split_pair<'a>(s: &'a str, sep: char) -> Option<(&'a str, &'a str)> {
    let (left, right) = s.split_once(sep)?;
    Some((left.trim(), right.trim()))
}

pub struct WordStats<'a> {
    text: &'a str,
}

impl<'a> WordStats<'a> {
    pub fn new(text: &'a str) -> Self {
        WordStats { text }
    }

    pub fn counts(&self) -> HashMap<&'a str, usize> {
        let mut counts = HashMap::new();
        for w in self
            .text
            .split(|c: char| !c.is_alphanumeric())
            .filter(|w| !w.is_empty())
        {
            *counts.entry(w).or_insert(0) += 1;
        }
        counts
    }

    pub fn most_common(&self) -> Option<(&'a str, usize)> {
        self.counts()
            .into_iter()
            .max_by(|a, b| a.1.cmp(&b.1).then_with(|| b.0.cmp(a.0)))
    }
}
