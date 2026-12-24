use std::cmp::Ordering;
use std::fmt;
use std::ops::{Add, Div, Mul, Neg, Sub};

// ============================================================================
// РЕШЕНИЕ задачи 7. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Переполнение i64 — паника в debug и заворот в release; для строгости
//     checked_* или i128/BigInt.
//
// Разбор.
//   - Оператор — это синтаксический сахар над трейтом: `a + b` == Add::add(a, b).
//     Output — ассоциированный тип, поэтому результат может быть другого типа.
//   - Инвариант «нормализована» поддерживается в ЕДИНСТВЕННОМ месте
//     (normalize). Поля приватные, поэтому ненормализованную дробь снаружи
//     создать нельзя, а derive(PartialEq) корректен: равные значения имеют
//     равное представление. Если бы дробь не нормализовалась, PartialEq пришлось
//     бы писать вручную.
//   - Eq можно, потому что отношение равенства рефлексивно (у f64 NaN != NaN).
//     Ord согласован с Eq: cmp == Equal тогда и только тогда, когда ==.
//   - Сравнение через i128 безопасно от переполнения произведения i64.
//   - НОД — алгоритм Евклида. i64::MIN даёт проблемы с abs; здесь не учитываем.
//   - FromStr даёт str::parse::<Fraction>(). Ошибка — отдельный тип, чтобы
//     реализовать std::error::Error при необходимости.
//
// Что обычно спрашивают дальше:
//   - Реализация для ссылок (&a + &b), AddAssign, Sum/Product для итераторов.
// ============================================================================

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Fraction {
    n: i64,
    d: i64,
}

#[derive(Debug, PartialEq, Eq)]
pub struct ParseFractionError;

fn gcd(a: i64, b: i64) -> i64 {
    let (mut a, mut b) = (a.abs(), b.abs());
    while b != 0 {
        (a, b) = (b, a % b);
    }
    a
}

fn normalize(n: i64, d: i64) -> Fraction {
    let g = gcd(n, d).max(1);
    let sign = if d < 0 { -1 } else { 1 };
    Fraction {
        n: sign * n / g,
        d: sign * d / g,
    }
}

impl Fraction {
    pub fn new(n: i64, d: i64) -> Option<Fraction> {
        if d == 0 { None } else { Some(normalize(n, d)) }
    }
    pub fn to_f64(&self) -> f64 {
        self.n as f64 / self.d as f64
    }
}

impl Add for Fraction {
    type Output = Fraction;
    fn add(self, rhs: Fraction) -> Fraction {
        normalize(self.n * rhs.d + rhs.n * self.d, self.d * rhs.d)
    }
}
impl Sub for Fraction {
    type Output = Fraction;
    fn sub(self, rhs: Fraction) -> Fraction {
        self + (-rhs)
    }
}
impl Mul for Fraction {
    type Output = Fraction;
    fn mul(self, rhs: Fraction) -> Fraction {
        normalize(self.n * rhs.n, self.d * rhs.d)
    }
}
impl Div for Fraction {
    type Output = Fraction;
    fn div(self, rhs: Fraction) -> Fraction {
        if rhs.n == 0 {
            panic!("division by zero");
        }
        normalize(self.n * rhs.d, self.d * rhs.n)
    }
}
impl Neg for Fraction {
    type Output = Fraction;
    fn neg(self) -> Fraction {
        Fraction {
            n: -self.n,
            d: self.d,
        }
    }
}
impl fmt::Display for Fraction {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        if self.d == 1 {
            write!(f, "{}", self.n)
        } else {
            write!(f, "{}/{}", self.n, self.d)
        }
    }
}
impl std::str::FromStr for Fraction {
    type Err = ParseFractionError;
    fn from_str(s: &str) -> Result<Fraction, ParseFractionError> {
        let s = s.trim();
        let (n, d) = match s.split_once('/') {
            Some((n, d)) => (n.trim(), d.trim()),
            None => (s, "1"),
        };
        let n: i64 = n.parse().map_err(|_| ParseFractionError)?;
        let d: i64 = d.parse().map_err(|_| ParseFractionError)?;
        Fraction::new(n, d).ok_or(ParseFractionError)
    }
}
impl From<i64> for Fraction {
    fn from(n: i64) -> Fraction {
        Fraction { n, d: 1 }
    }
}
impl PartialOrd for Fraction {
    fn partial_cmp(&self, other: &Fraction) -> Option<Ordering> {
        Some(self.cmp(other))
    }
}
impl Ord for Fraction {
    fn cmp(&self, other: &Fraction) -> Ordering {
        (self.n as i128 * other.d as i128).cmp(&(other.n as i128 * self.d as i128))
    }
}
