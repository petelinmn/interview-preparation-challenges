use std::cmp::Ordering;
use std::fmt;
use std::ops::{Add, Div, Mul, Neg, Sub};

// ============================================================================
// Задача 7: дробь — перегрузка операторов и трейты стандартной библиотеки
// ============================================================================
//
// Контекст. Для точных вычислений (без ошибок округления f64) нужна дробь.
//
// Требования (Fraction хранит i64 numerator и i64 denominator > 0):
//   1. Fraction::new(n, d) -> Option<Fraction>: None при d == 0. Дробь всегда
//      нормализована: сокращена по НОД, знак только в числителе (new(2, -4) ->
//      -1/2), ноль всегда 0/1.
//   2. Реализуй Add, Sub, Mul, Div, Neg для Fraction (по значению). Деление на
//      нулевую дробь — panic с сообщением "division by zero".
//   3. Display: "3/4", для целых — "3" (знаменатель 1), "-1/2".
//   4. FromStr: "3/4", "-1/2", "5" (целое); ошибка — ParseFractionError (любой
//      вид: пустая строка, нечисловые части, нулевой знаменатель).
//   5. PartialEq/Eq — по значению (1/2 == 2/4 — благодаря нормализации
//      хватит derive), Ord/PartialOrd — по значению ((a*d) сравнивай через
//      i128, чтобы не было переполнения).
//   6. From<i64> для Fraction. to_f64(&self).
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Переполнение: i64 или BigInt? Нужны
//      ли ссылки &a + &b?)
//   - Почему оператор — это трейт, и как работает `a + b` (вызов Add::add)?
//   - Почему Eq можно, а у f64 нельзя? Как согласовать Ord и Eq?
//   - Алгоритм Евклида для НОД.
//
// Проверка:  cargo test t07_fraction
//            cargo test --features solution t07_fraction   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Нормализацию вынеси в приватную функцию и вызывай из new и из операторов.
//   2. impl Ord: (self.n as i128 * other.d as i128).cmp(&(other.n as i128 * self.d as i128)).
// ============================================================================

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Fraction {
    n: i64,
    d: i64,
}

#[derive(Debug, PartialEq, Eq)]
pub struct ParseFractionError;

impl Fraction {
    pub fn new(n: i64, d: i64) -> Option<Fraction> {
        todo!()
    }
    pub fn to_f64(&self) -> f64 {
        todo!()
    }
}

impl Add for Fraction {
    type Output = Fraction;
    fn add(self, rhs: Fraction) -> Fraction {
        todo!()
    }
}
impl Sub for Fraction {
    type Output = Fraction;
    fn sub(self, rhs: Fraction) -> Fraction {
        todo!()
    }
}
impl Mul for Fraction {
    type Output = Fraction;
    fn mul(self, rhs: Fraction) -> Fraction {
        todo!()
    }
}
impl Div for Fraction {
    type Output = Fraction;
    fn div(self, rhs: Fraction) -> Fraction {
        todo!()
    }
}
impl Neg for Fraction {
    type Output = Fraction;
    fn neg(self) -> Fraction {
        todo!()
    }
}
impl fmt::Display for Fraction {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        todo!()
    }
}
impl std::str::FromStr for Fraction {
    type Err = ParseFractionError;
    fn from_str(s: &str) -> Result<Fraction, ParseFractionError> {
        todo!()
    }
}
impl From<i64> for Fraction {
    fn from(n: i64) -> Fraction {
        todo!()
    }
}
impl PartialOrd for Fraction {
    fn partial_cmp(&self, other: &Fraction) -> Option<Ordering> {
        todo!()
    }
}
impl Ord for Fraction {
    fn cmp(&self, other: &Fraction) -> Ordering {
        todo!()
    }
}
