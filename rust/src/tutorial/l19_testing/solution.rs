// Решение урока 19.
//
// Разбор:
//  * slugify: идём по символам, буквенно-цифровые добавляем в нижнем регистре,
//    а любой разделитель превращаем в ожидание одного дефиса `pending`: дефис
//    ставится только перед следующей буквой и только если слаг уже непуст.
//    Так нет ни дефисов по краям, ни повторов.
//  * is_valid_identifier: `chars()` + `next()` для первого символа, затем `all`.
//  * parse_semver: split('.') должен дать ровно три части; каждая часть — только ASCII-цифры
//    (`parse::<u32>` принимает ведущий '+', поэтому проверяем символы вручную).

pub fn slugify(s: &str) -> String {
    let mut out = String::new();
    let mut pending = false;
    for c in s.chars() {
        if c.is_alphanumeric() {
            if pending && !out.is_empty() {
                out.push('-');
            }
            pending = false;
            out.extend(c.to_lowercase());
        } else {
            pending = true;
        }
    }
    out
}

pub fn is_valid_identifier(s: &str) -> bool {
    let mut chars = s.chars();
    match chars.next() {
        Some(c) if c.is_ascii_alphabetic() || c == '_' => {
            chars.all(|c| c.is_ascii_alphanumeric() || c == '_')
        }
        _ => false,
    }
}

pub fn parse_semver(s: &str) -> Option<(u32, u32, u32)> {
    let parts: Vec<&str> = s.split('.').collect();
    let [a, b, c] = parts.as_slice() else {
        return None;
    };
    let num = |p: &str| {
        if !p.is_empty() && p.chars().all(|c| c.is_ascii_digit()) {
            p.parse::<u32>().ok()
        } else {
            None
        }
    };
    Some((num(a)?, num(b)?, num(c)?))
}
