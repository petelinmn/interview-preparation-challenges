use std::fmt;

// ============================================================================
// РЕШЕНИЕ задачи 2. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Скобки и приоритеты («3 + 4 * 2») — отдельная задача (алгоритм
//     сортировочной станции); RPN их не требует.
//   - Целые числа или f64? Для денег f64 не годится.
//
// Разбор.
//   - Ошибка — enum с вариантами, а не строка: вызывающий делает match и
//     реагирует по виду ошибки. Display нужен для людей, Error — чтобы
//     ошибка складывалась в Box<dyn Error> и работала с ? в main.
//   - Option -> Result: pop().ok_or(CalcError::StackUnderflow)? — идиома, где
//     ? завершает функцию с ошибкой.
//   - Токен сначала сверяется с операциями, и только потом парсится как число:
//     так «+» никогда не попадёт в parse. Число парсим через str::parse, он
//     принимает и "1e3", и "-5", и "inf" — это стоит оговорить с
//     интервьюером.
//   - Деление на ноль для f64 не паникует (получится inf), поэтому проверка
//     делителя на 0.0 — явная и обязательная.
//   - После цикла на стеке должно остаться ровно одно значение; 0 значений
//     невозможны при непустом выражении (каждый токен что-то кладёт).
//
// Что обычно спрашивают дальше:
//   - Как добавить переменные и функции (sqrt, pow)?
//   - Как превратить обычную запись в RPN (shunting-yard)?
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
        match self {
            CalcError::Empty => write!(f, "empty expression"),
            CalcError::UnknownToken(t) => write!(f, "unknown token: {t}"),
            CalcError::StackUnderflow => write!(f, "not enough operands"),
            CalcError::DivisionByZero => write!(f, "division by zero"),
            CalcError::LeftoverOperands(n) => write!(f, "{n} values left on the stack"),
        }
    }
}

impl std::error::Error for CalcError {}

/// Вычисляет выражение в обратной польской записи.
pub fn eval_rpn(expr: &str) -> Result<f64, CalcError> {
    let mut tokens = expr.split_whitespace().peekable();
    if tokens.peek().is_none() {
        return Err(CalcError::Empty);
    }

    let mut stack: Vec<f64> = Vec::new();
    for token in tokens {
        match token {
            "+" | "-" | "*" | "/" => {
                let right = stack.pop().ok_or(CalcError::StackUnderflow)?;
                let left = stack.pop().ok_or(CalcError::StackUnderflow)?;
                stack.push(match token {
                    "+" => left + right,
                    "-" => left - right,
                    "*" => left * right,
                    _ => {
                        if right == 0.0 {
                            return Err(CalcError::DivisionByZero);
                        }
                        left / right
                    }
                });
            }
            number => {
                let value = number
                    .parse::<f64>()
                    .map_err(|_| CalcError::UnknownToken(number.to_string()))?;
                stack.push(value);
            }
        }
    }

    match stack.len() {
        1 => Ok(stack[0]),
        n => Err(CalcError::LeftoverOperands(n)),
    }
}
