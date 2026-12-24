// ============================================================================
// Задача 8: скобки, стек и enum
// ============================================================================
//
// Контекст. Редактор подсвечивает парные скобки и находит ошибки.
//
// Требования:
//   1. check_brackets(text: &str) -> Result<(), BracketError>. Скобки: () [] {}.
//      Остальные символы игнорируются. Строковые литералы в двойных кавычках
//      пропускаются целиком (скобки внутри не считаются); внутри литерала
//      экранирование \" не закрывает его. Незакрытая кавычка — ошибка
//      UnterminatedString { pos } (pos — индекс символа (char) открывающей
//      кавычки).
//   2. Ошибки (BracketError, derive Debug, PartialEq):
//        Unexpected { found: char, pos: usize } — закрывающая скобка без пары
//          или не того типа; pos — индекс символа (в символах, не байтах!);
//        Unclosed { open: char, pos: usize } — после конца текста остались
//          открытые скобки; сообщается САМАЯ ВНЕШНЯЯ (первая открытая);
//        UnterminatedString { pos: usize }.
//      Возвращается первая обнаруженная ошибка при чтении слева направо.
//   3. matching_pairs(text) -> Result<Vec<(usize, usize)>, BracketError> —
//      пары позиций (открывающая, закрывающая), упорядоченные по позиции
//      ЗАКРЫВАЮЩЕЙ скобки.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Комментарии? Несколько видов строк?
//      Позиции в символах, байтах или строка+колонка?)
//   - Почему char_indices() даёт байтовые смещения, а нужен enumerate() по chars?
//   - Почему стек, и как выбрать структуру: Vec<(char, usize)>?
//
// Проверка:  cargo test t08_brackets
//            cargo test --features solution t08_brackets   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. text.chars().enumerate() и while-цикл с peekable для строк.
//   2. fn closing(c: char) -> Option<char> и fn is_open(c) -> bool.
// ============================================================================

#[derive(Debug, PartialEq)]
pub enum BracketError {
    Unexpected { found: char, pos: usize },
    Unclosed { open: char, pos: usize },
    UnterminatedString { pos: usize },
}

pub fn check_brackets(text: &str) -> Result<(), BracketError> {
    todo!()
}

pub fn matching_pairs(text: &str) -> Result<Vec<(usize, usize)>, BracketError> {
    todo!()
}
