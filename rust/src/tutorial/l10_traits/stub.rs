// ============================================================================
// Урок 10. Трейты (типы и трейт Animal лежат в types.rs)
// ============================================================================
// Проверка:  cargo test l10_traits
//            cargo test --features solution l10_traits
use super::types::*;
use std::fmt;
use std::ops::{Add, Mul};

/// Собака: имя из поля, звук "woof".
impl Animal for Dog {
    fn name(&self) -> String {
        todo!()
    }
    fn sound(&self) -> String {
        todo!()
    }
}

/// Кошка: имя из поля, звук "meow".
impl Animal for Cat {
    fn name(&self) -> String {
        todo!()
    }
    fn sound(&self) -> String {
        todo!()
    }
}

/// Корова: имя "Cow", звук "moo".
impl Animal for Cow {
    fn name(&self) -> String {
        todo!()
    }
    fn sound(&self) -> String {
        todo!()
    }
}

/// Хор: `speak()` каждого животного через "; ". Пустой список → "".
/// В срезе лежат РАЗНЫЕ типы, поэтому `Box<dyn Animal>`.
pub fn chorus(animals: &[Box<dyn Animal>]) -> String {
    todo!()
}

/// Представление животного ЗАГЛАВНЫМИ буквами: `speak().to_uppercase()`.
/// Статический полиморфизм: параметр `impl Animal`.
pub fn introduce(a: &impl Animal) -> String {
    todo!()
}

/// Сложение векторов покомпонентно.
impl Add for Vec2 {
    type Output = Vec2;
    fn add(self, rhs: Vec2) -> Vec2 {
        todo!()
    }
}

/// Умножение вектора на число.
impl Mul<f64> for Vec2 {
    type Output = Vec2;
    fn mul(self, k: f64) -> Vec2 {
        todo!()
    }
}

/// Печать вида "(1, 2)" и "(1.5, -2)": используй `write!(f, "({}, {})", ...)`.
impl fmt::Display for Vec2 {
    fn fmt(&self, f: &mut fmt::Formatter) -> fmt::Result {
        todo!()
    }
}

/// Преобразование из кортежа: `(1.0, 2.0).into()`.
impl From<(f64, f64)> for Vec2 {
    fn from(t: (f64, f64)) -> Vec2 {
        todo!()
    }
}

/// Сумма всех векторов (пустой срез → нулевой вектор). Подсказка: `fold` и `Vec2::default()`.
pub fn total(vs: &[Vec2]) -> Vec2 {
    todo!()
}
