use std::collections::HashMap;
use std::fmt;

// ============================================================================
// РЕШЕНИЕ задачи 11. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: функции, целочисленная арифметика, AST и повторные
// вычисления, сообщения об ошибках с позициями.
//
// Разбор.
//   - Два этапа: токенизатор превращает строку в токены с позициями, парсер
//     обходит токены. Разделение упрощает оба этапа и ошибки.
//   - Каждое правило грамматики — функция; приоритет получается вложенностью
//     вызовов: expr вызывает term, term вызывает unary и т. д.
//   - Левая ассоциативность (a - b - c) = цикл while по операторам того же
//     уровня; правая (^) = рекурсивный вызов справа (power -> unary).
//   - «-2^2 == -4»: унарный минус стоит выше по грамматике, чем ^, поэтому
//     применяется к результату 2^2. А «2^-1» разрешён, так как правая часть ^
//     — unary.
//   - Глубина рекурсии ограничена счётчиком: иначе «((((((...» вызовет
//     переполнение стека — настоящая паника процесса, а не ошибка.
//   - Деление на ноль проверяем явно: f64 вернул бы inf.
//   - Ошибки — enum с данными (позиция, имя), Display — для людей.
//
// Что обычно спрашивают дальше:
//   - Построение AST и отдельный вычислитель; упрощение выражений.
//   - Алгоритм сортировочной станции и вычисление в ОПЗ.
// ============================================================================

#[derive(Debug, PartialEq)]
pub enum EvalError {
    UnexpectedChar { ch: char, pos: usize },
    UnexpectedToken { pos: usize },
    UnexpectedEnd,
    UnknownVariable(String),
    DivisionByZero,
    TooDeep,
}

impl fmt::Display for EvalError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        match self {
            EvalError::UnexpectedChar { ch, pos } => {
                write!(f, "unexpected character '{ch}' at {pos}")
            }
            EvalError::UnexpectedToken { pos } => write!(f, "unexpected token at {pos}"),
            EvalError::UnexpectedEnd => write!(f, "unexpected end of input"),
            EvalError::UnknownVariable(name) => write!(f, "unknown variable: {name}"),
            EvalError::DivisionByZero => write!(f, "division by zero"),
            EvalError::TooDeep => write!(f, "expression is nested too deeply"),
        }
    }
}

#[derive(Debug, Clone, PartialEq)]
enum Token {
    Num(f64),
    Ident(String),
    Op(char),
    LParen,
    RParen,
}

const MAX_DEPTH: usize = 200;

fn tokenize(input: &str) -> Result<Vec<(Token, usize)>, EvalError> {
    let chars: Vec<char> = input.chars().collect();
    let mut tokens = Vec::new();
    let mut i = 0;
    while i < chars.len() {
        let c = chars[i];
        let start = i;
        if c.is_whitespace() {
            i += 1;
        } else if c.is_ascii_digit() || c == '.' {
            while i < chars.len() && (chars[i].is_ascii_digit() || chars[i] == '.') {
                i += 1;
            }
            let text: String = chars[start..i].iter().collect();
            let value = text
                .parse::<f64>()
                .map_err(|_| EvalError::UnexpectedToken { pos: start })?;
            tokens.push((Token::Num(value), start));
        } else if c.is_alphabetic() || c == '_' {
            while i < chars.len() && (chars[i].is_alphanumeric() || chars[i] == '_') {
                i += 1;
            }
            tokens.push((Token::Ident(chars[start..i].iter().collect()), start));
        } else {
            let token = match c {
                '+' | '-' | '*' | '/' | '^' => Token::Op(c),
                '(' => Token::LParen,
                ')' => Token::RParen,
                _ => return Err(EvalError::UnexpectedChar { ch: c, pos: i }),
            };
            tokens.push((token, start));
            i += 1;
        }
    }
    Ok(tokens)
}

struct Parser<'a> {
    tokens: Vec<(Token, usize)>,
    pos: usize,
    depth: usize,
    vars: &'a HashMap<String, f64>,
}

impl Parser<'_> {
    fn peek(&self) -> Option<&Token> {
        self.tokens.get(self.pos).map(|(t, _)| t)
    }

    fn peek_op(&self, ops: &[char]) -> Option<char> {
        match self.peek() {
            Some(Token::Op(c)) if ops.contains(c) => Some(*c),
            _ => None,
        }
    }

    fn expr(&mut self) -> Result<f64, EvalError> {
        let mut value = self.term()?;
        while let Some(op) = self.peek_op(&['+', '-']) {
            self.pos += 1;
            let rhs = self.term()?;
            value = if op == '+' { value + rhs } else { value - rhs };
        }
        Ok(value)
    }

    fn term(&mut self) -> Result<f64, EvalError> {
        let mut value = self.unary()?;
        while let Some(op) = self.peek_op(&['*', '/']) {
            self.pos += 1;
            let rhs = self.unary()?;
            if op == '*' {
                value *= rhs;
            } else if rhs == 0.0 {
                return Err(EvalError::DivisionByZero);
            } else {
                value /= rhs;
            }
        }
        Ok(value)
    }

    fn unary(&mut self) -> Result<f64, EvalError> {
        if self.peek_op(&['-']).is_some() {
            self.pos += 1;
            self.enter()?;
            let result = self.unary().map(|v| -v);
            self.depth -= 1;
            result
        } else {
            self.power()
        }
    }

    fn power(&mut self) -> Result<f64, EvalError> {
        let base = self.atom()?;
        if self.peek_op(&['^']).is_some() {
            self.pos += 1;
            let exponent = self.unary()?;
            return Ok(base.powf(exponent));
        }
        Ok(base)
    }

    fn atom(&mut self) -> Result<f64, EvalError> {
        let Some((token, pos)) = self.tokens.get(self.pos).cloned() else {
            return Err(EvalError::UnexpectedEnd);
        };
        self.pos += 1;
        match token {
            Token::Num(n) => Ok(n),
            Token::Ident(name) => self
                .vars
                .get(&name)
                .copied()
                .ok_or(EvalError::UnknownVariable(name)),
            Token::LParen => {
                self.enter()?;
                let value = self.expr();
                self.depth -= 1;
                let value = value?;
                match self.tokens.get(self.pos) {
                    Some((Token::RParen, _)) => {
                        self.pos += 1;
                        Ok(value)
                    }
                    Some((_, p)) => Err(EvalError::UnexpectedToken { pos: *p }),
                    None => Err(EvalError::UnexpectedEnd),
                }
            }
            _ => Err(EvalError::UnexpectedToken { pos }),
        }
    }

    fn enter(&mut self) -> Result<(), EvalError> {
        self.depth += 1;
        if self.depth > MAX_DEPTH {
            return Err(EvalError::TooDeep);
        }
        Ok(())
    }
}

pub fn eval(input: &str, vars: &HashMap<String, f64>) -> Result<f64, EvalError> {
    let tokens = tokenize(input)?;
    let mut parser = Parser {
        tokens,
        pos: 0,
        depth: 0,
        vars,
    };
    let value = parser.expr()?;
    match parser.tokens.get(parser.pos) {
        Some((_, pos)) => Err(EvalError::UnexpectedToken { pos: *pos }),
        None => Ok(value),
    }
}
