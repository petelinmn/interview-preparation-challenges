// Решение урока 4.
//
// Разбор:
//  * reverse: разворачиваем итератор chars(), а не байты (иначе UTF-8 сломается).
//    Составные эмодзи/комбинируемые знаки разбиваются: для них нужны графемы
//    (внешний крейт unicode-segmentation), здесь принимаем «символ = char».
//  * initials: filter_map берёт первый char слова, flat_map разворачивает
//    итератор to_uppercase() (регистр может дать несколько символов).
//  * is_palindrome: собираем нормализованные символы в Vec<char> и сравниваем
//    итератор с обратным: `iter().eq(iter().rev())`.
//  * caesar: сдвиг приводим к 0..26 заранее, чтобы не переполнить u8.
//  * parse_kv: filter_map + split_once; пропускаем всё некорректное.

pub fn reverse(s: &str) -> String {
    s.chars().rev().collect()
}

pub fn initials(name: &str) -> String {
    name.split_whitespace()
        .filter_map(|w| w.chars().next())
        .flat_map(|c| c.to_uppercase())
        .collect()
}

pub fn is_palindrome(s: &str) -> bool {
    let cs: Vec<char> = s
        .chars()
        .filter(|c| c.is_alphanumeric())
        .flat_map(|c| c.to_lowercase())
        .collect();
    cs.iter().eq(cs.iter().rev())
}

pub fn caesar(s: &str, shift: u8) -> String {
    let shift = shift % 26;
    s.chars()
        .map(|c| match c {
            'a'..='z' => ((c as u8 - b'a' + shift) % 26 + b'a') as char,
            'A'..='Z' => ((c as u8 - b'A' + shift) % 26 + b'A') as char,
            _ => c,
        })
        .collect()
}

pub fn parse_kv(s: &str) -> Vec<(String, String)> {
    s.split(';')
        .filter_map(|part| {
            let (k, v) = part.split_once('=')?;
            Some((k.trim().to_string(), v.trim().to_string()))
        })
        .collect()
}

pub fn len_and_chars(s: &str) -> (usize, usize) {
    (s.len(), s.chars().count())
}
