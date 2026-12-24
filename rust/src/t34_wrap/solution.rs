// ============================================================================
// РЕШЕНИЕ задачи 34. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: что такое «ширина» (символы/графемы/колонки), нужны ли
// переносы по слогам, табуляции, сохранение абзацев.
//
// Разбор.
//   - Строки в Rust — UTF-8: длина в байтах не равна длине в символах. Срез
//     &s[..n] паникует, если n попадает внутрь символа. Поэтому разрезаем только
//     по char (collect в Vec<char> или char_indices).
//   - Алгоритм упаковки жадный: пока слово влезает (длина строки + 1 + длина
//     слова <= width) — добавляем. Это даёт минимальное число строк, но не
//     самый «ровный» вид (для него нужен алгоритм Кнута–Пласса).
//   - Слово длиннее width разрезаем на куски по width символов заранее, затем
//     пакуем как обычные слова — один код для двух случаев.
//   - justify: gaps = слов - 1; spaces = width - сумма длин; base = spaces / gaps;
//     extra = spaces % gaps — первые `extra` промежутков получают на один пробел
//     больше. Строка из одного слова не имеет промежутков (деление на ноль!) —
//     отдельная ветка с дополнением справа. Последняя строка — «левая».
//   - truncate_with_ellipsis: берём max-1 СИМВОЛОВ через take, а не срез по байтам;
//     '…' — один символ (3 байта в UTF-8, но 1 колонка).
//   - Ширина в «колонках» терминала — это крейт unicode-width (эмодзи и CJK =
//     2), здесь осознанно упрощение.
//
// Что обычно спрашивают дальше:
//   - Алгоритм Кнута–Пласса, графемные кластеры (unicode-segmentation),
//     двунаправленный текст.
// ============================================================================

fn chars_len(s: &str) -> usize {
    s.chars().count()
}

fn pack(text: &str, width: usize) -> Vec<Vec<String>> {
    if width == 0 {
        return Vec::new();
    }
    let mut words: Vec<String> = Vec::new();
    for w in text.split_whitespace() {
        let chars: Vec<char> = w.chars().collect();
        for chunk in chars.chunks(width) {
            words.push(chunk.iter().collect());
        }
    }
    let mut lines: Vec<Vec<String>> = Vec::new();
    let mut current: Vec<String> = Vec::new();
    let mut current_len = 0;
    for w in words {
        let len = chars_len(&w);
        if current.is_empty() {
            current_len = len;
            current.push(w);
        } else if current_len + 1 + len <= width {
            current_len += 1 + len;
            current.push(w);
        } else {
            lines.push(std::mem::take(&mut current));
            current_len = len;
            current.push(w);
        }
    }
    if !current.is_empty() {
        lines.push(current);
    }
    lines
}

pub fn wrap(text: &str, width: usize) -> Vec<String> {
    pack(text, width).into_iter().map(|l| l.join(" ")).collect()
}

pub fn justify(text: &str, width: usize) -> Vec<String> {
    let lines = pack(text, width);
    let last = lines.len().saturating_sub(1);
    lines
        .into_iter()
        .enumerate()
        .map(|(i, words)| {
            let letters: usize = words.iter().map(|w| chars_len(w)).sum();
            if i == last || words.len() == 1 {
                let joined = words.join(" ");
                let pad = width - chars_len(&joined);
                return format!("{joined}{}", " ".repeat(pad));
            }
            let gaps = words.len() - 1;
            let spaces = width - letters;
            let (base, extra) = (spaces / gaps, spaces % gaps);
            let mut out = String::new();
            for (j, w) in words.iter().enumerate() {
                out.push_str(w);
                if j < gaps {
                    out.push_str(&" ".repeat(base + usize::from(j < extra)));
                }
            }
            out
        })
        .collect()
}

pub fn truncate_with_ellipsis(s: &str, max: usize) -> String {
    if max == 0 {
        return String::new();
    }
    if chars_len(s) <= max {
        return s.to_string();
    }
    let mut out: String = s.chars().take(max - 1).collect();
    out.push('…');
    out
}

pub fn center(s: &str, width: usize) -> String {
    let len = chars_len(s);
    if len >= width {
        return s.to_string();
    }
    let total = width - len;
    let left = total / 2;
    format!("{}{s}{}", " ".repeat(left), " ".repeat(total - left))
}
