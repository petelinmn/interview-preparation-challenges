use std::fmt;

// ============================================================================
// Задача 2: калькулятор в обратной польской записи и свои ошибки
// ============================================================================
//
// Контекст. Нужен небольшой вычислитель выражений вида "3 4 + 2 *"
// (обратная польская запись: сначала операнды, потом операция). Главное в
// задаче — оформить ошибки «по-ржавому»: enum, Display, std::error::Error.
//
// Требования (eval_rpn):
//   1. Токены разделены пробельными символами. Числа — f64 (по правилам
//      str::parse::<f64>), операции: + - * /.
//   2. Операция снимает два значения со стека (правое — верхнее) и кладёт
//      результат. Для «5 2 -» результат 3, для «8 2 /» — 4.
//   3. Ошибки (CalcError):
//        Empty               — нет ни одного токена;
//        UnknownToken(String) — токен не число и не операция (с самим токеном);
//        StackUnderflow       — операции не хватило операндов;
//        DivisionByZero       — деление на 0.0;
//        LeftoverOperands(n)  — в конце на стеке n != 1 значений (n >= 2).
//      Порядок проверки — слева направо: первая найденная ошибка возвращается.
//   4. CalcError реализует Display с сообщениями:
//        Empty -> "empty expression"
//        UnknownToken(t) -> "unknown token: {t}"
//        StackUnderflow -> "not enough operands"
//        DivisionByZero -> "division by zero"
//        LeftoverOperands(n) -> "{n} values left on the stack"
//      а также std::error::Error, чтобы ошибку можно было вернуть как
//      Box<dyn Error>. PartialEq и Debug выводятся (derive).
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Нужны ли скобки и приоритеты — тогда
//     это другая задача? Целые числа или дробные? Унарный минус?)
//   - Чем Result отличается от паники? Когда допустим unwrap?
//   - Что даёт реализация std::error::Error и зачем нужен Display?
//   - Как оператор ? использует From?
//
// Проверка:  cargo test t02_rpn
//            cargo test --features solution t02_rpn   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Vec<f64> как стек: push и pop (pop возвращает Option).
//   2. match по токену: "+" | "-" | "*" | "/" => ..., иначе пробуй parse.
//   3. ok_or(CalcError::StackUnderflow)? превращает Option в Result.
// ============================================================================

#[derive(Debug, PartialEq)]
pub enum CalcError {
    Empty,
    UnknownToken(String),
    StackUnderflow,
    DivisionByZero,
    LeftoverOperands(usize),
}

impl fmt::Display for CalcError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        todo!()
    }
}

impl std::error::Error for CalcError {}

/// Вычисляет выражение в обратной польской записи.
pub fn eval_rpn(expr: &str) -> Result<f64, CalcError> {
    todo!()
}
