use std::borrow::Cow;

// ============================================================================
// РЕШЕНИЕ задачи 23. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: юникод или ASCII, что считать пробелом, нужна ли
// потоковая версия (io::Write), как мерить выигрыш.
//
// Разбор.
//   - Cow<'a, str> — «ссылка или владелец»: Borrowed(&'a str) без аллокации,
//     Owned(String). Выгоден, когда в большинстве случаев менять нечего.
//     Если почти всегда меняем — проще вернуть String.
//   - Шаблон реализации: сначала дешёвая проверка «нужно ли менять»; если нет —
//     Cow::Borrowed(s). Иначе строим String. Так горячий путь вообще не
//     аллоцирует.
//   - normalize_spaces: без изменения вход обязан быть уже trim и не иметь двух
//     пробельных символов подряд и пробельных символов, отличных от ' '. Проще
//     всего проверить это без сборки новой строки (как в escape_html): тогда на
//     «чистом» входе аллокации нет вообще.
//   - escape_html: ОДИН проход по символам со сменой по таблице — повторная
//     замена (&amp; -> &amp;amp;) невозможна. Аллокация откладывается до
//     первого спецсимвола (find): до него копируем префикс одним куском.
//   - to_snake_case: правило «граница слова» смотрит на соседей. Для
//     «HTTPServer»: перед 'S' предыдущая 'P' — заглавная, а следующая 'e' —
//     строчная, значит нужен '_' (http_server); а перед 'T','T','P' — нет.
//   - Тест `matches!(c, Cow::Borrowed(_))` — способ убедиться, что копии не
//     было. into_owned превращает в String (клонирует только Borrowed),
//     to_mut делает Cow владеющим «лениво» при первой записи.
//
// Что обычно спрашивают дальше:
//   - Cow<[T]>, Cow<Path>, крейт memchr, `impl Into<Cow<'a, str>>` в аргументах.
// ============================================================================

pub fn normalize_spaces(s: &str) -> Cow<'_, str> {
    let already = !s.starts_with(char::is_whitespace)
        && !s.ends_with(char::is_whitespace)
        && !s.contains(|c: char| c.is_whitespace() && c != ' ')
        && !s.contains("  ");
    if already {
        return Cow::Borrowed(s);
    }
    Cow::Owned(s.split_whitespace().collect::<Vec<_>>().join(" "))
}

pub fn escape_html(s: &str) -> Cow<'_, str> {
    let special = |c: char| matches!(c, '&' | '<' | '>' | '"' | '\'');
    let Some(first) = s.find(special) else {
        return Cow::Borrowed(s);
    };
    let mut out = String::with_capacity(s.len() + 16);
    out.push_str(&s[..first]);
    for c in s[first..].chars() {
        match c {
            '&' => out.push_str("&amp;"),
            '<' => out.push_str("&lt;"),
            '>' => out.push_str("&gt;"),
            '"' => out.push_str("&quot;"),
            '\'' => out.push_str("&#39;"),
            other => out.push(other),
        }
    }
    Cow::Owned(out)
}

pub fn ensure_prefix<'a>(s: &'a str, prefix: &str) -> Cow<'a, str> {
    if s.starts_with(prefix) {
        Cow::Borrowed(s)
    } else {
        Cow::Owned(format!("{prefix}{s}"))
    }
}

pub fn strip_comment_lines(s: &str) -> Cow<'_, str> {
    let is_comment = |line: &str| line.trim_start().starts_with('#');
    if !s.split('\n').any(is_comment) {
        return Cow::Borrowed(s);
    }
    let kept: Vec<&str> = s.split('\n').filter(|l| !is_comment(l)).collect();
    Cow::Owned(kept.join("\n"))
}

pub fn to_snake_case(s: &str) -> Cow<'_, str> {
    if !s.bytes().any(|b| b.is_ascii_uppercase()) {
        return Cow::Borrowed(s);
    }
    let chars: Vec<char> = s.chars().collect();
    let mut out = String::with_capacity(s.len() + 4);
    for (i, &c) in chars.iter().enumerate() {
        if c.is_ascii_uppercase() {
            if i > 0 {
                let prev = chars[i - 1];
                let next_lower = chars.get(i + 1).is_some_and(|n| n.is_ascii_lowercase());
                let boundary = prev.is_ascii_lowercase()
                    || prev.is_ascii_digit()
                    || (prev.is_ascii_uppercase() && next_lower);
                if boundary {
                    out.push('_');
                }
            }
            out.push(c.to_ascii_lowercase());
        } else {
            out.push(c);
        }
    }
    Cow::Owned(out)
}
