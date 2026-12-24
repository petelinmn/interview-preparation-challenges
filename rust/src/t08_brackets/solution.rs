// ============================================================================
// РЕШЕНИЕ задачи 8. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: комментарии, символьные литералы, позиции (символы или
// байты), нужно ли собирать все ошибки.
//
// Разбор.
//   - Классический стек: открывающую кладём (символ, позиция), закрывающую
//     сверяем с вершиной. Пустой стек или несовпадение — Unexpected.
//   - Позиции в символах: chars().enumerate(). char_indices() возвращает
//     БАЙТОВЫЕ смещения — для кириллицы они не совпадают с номером символа.
//   - Строки пропускаются отдельным режимом; backslash «съедает» следующий
//     символ, поэтому \" не закрывает литерал.
//   - После цикла непустой стек означает незакрытые скобки; самая внешняя —
//     НИЖНЯЯ в стеке (stack[0]).
//   - matching_pairs — тот же проход, но с накоплением пар; общую логику вынесли
//     в одну функцию, check_brackets — её обёртка.
//
// Что обычно спрашивают дальше:
//   - Как сделать за O(1) памяти для одного типа скобок (счётчик)?
//   - Как подсказать пользователю, где поставить недостающую скобку?
// ============================================================================

#[derive(Debug, PartialEq)]
pub enum BracketError {
    Unexpected { found: char, pos: usize },
    Unclosed { open: char, pos: usize },
    UnterminatedString { pos: usize },
}

fn closing(open: char) -> char {
    match open {
        '(' => ')',
        '[' => ']',
        _ => '}',
    }
}

pub fn matching_pairs(text: &str) -> Result<Vec<(usize, usize)>, BracketError> {
    let chars: Vec<char> = text.chars().collect();
    let mut stack: Vec<(char, usize)> = Vec::new();
    let mut pairs = Vec::new();
    let mut i = 0;
    while i < chars.len() {
        let c = chars[i];
        match c {
            '"' => {
                let start = i;
                i += 1;
                loop {
                    match chars.get(i) {
                        None => return Err(BracketError::UnterminatedString { pos: start }),
                        Some('\\') => i += 2,
                        Some('"') => break,
                        Some(_) => i += 1,
                    }
                }
            }
            '(' | '[' | '{' => stack.push((c, i)),
            ')' | ']' | '}' => match stack.pop() {
                Some((open, pos)) if closing(open) == c => pairs.push((pos, i)),
                _ => return Err(BracketError::Unexpected { found: c, pos: i }),
            },
            _ => {}
        }
        i += 1;
    }
    match stack.first() {
        Some(&(open, pos)) => Err(BracketError::Unclosed { open, pos }),
        None => Ok(pairs),
    }
}

pub fn check_brackets(text: &str) -> Result<(), BracketError> {
    matching_pairs(text).map(|_| ())
}
