// Решение урока 10.
//
// Разбор:
//  * impl Animal for Type: достаточно двух обязательных методов, speak() берётся
//    из реализации по умолчанию в трейте.
//  * chorus: Box<dyn Animal> — вызов `speak()` идёт через таблицу виртуальных методов.
//    Результат собираем в Vec<String> и склеиваем `join`.
//  * introduce: `&impl Animal` — синтаксический сахар для `<T: Animal>(a: &T)`.
//  * Операторы: Vec2 — Copy, поэтому `self` и `rhs` по значению ничего не стоят.
//  * Display f64 не печатает ".0" у целых: `1.0` → "1".
use super::types::*;
use std::fmt;
use std::ops::{Add, Mul};

impl Animal for Dog {
    fn name(&self) -> String {
        self.name.clone()
    }
    fn sound(&self) -> String {
        "woof".to_string()
    }
}

impl Animal for Cat {
    fn name(&self) -> String {
        self.name.clone()
    }
    fn sound(&self) -> String {
        "meow".to_string()
    }
}

impl Animal for Cow {
    fn name(&self) -> String {
        "Cow".to_string()
    }
    fn sound(&self) -> String {
        "moo".to_string()
    }
}

pub fn chorus(animals: &[Box<dyn Animal>]) -> String {
    animals
        .iter()
        .map(|a| a.speak())
        .collect::<Vec<_>>()
        .join("; ")
}

pub fn introduce(a: &impl Animal) -> String {
    a.speak().to_uppercase()
}

impl Add for Vec2 {
    type Output = Vec2;
    fn add(self, rhs: Vec2) -> Vec2 {
        Vec2 {
            x: self.x + rhs.x,
            y: self.y + rhs.y,
        }
    }
}

impl Mul<f64> for Vec2 {
    type Output = Vec2;
    fn mul(self, k: f64) -> Vec2 {
        Vec2 {
            x: self.x * k,
            y: self.y * k,
        }
    }
}

impl fmt::Display for Vec2 {
    fn fmt(&self, f: &mut fmt::Formatter) -> fmt::Result {
        write!(f, "({}, {})", self.x, self.y)
    }
}

impl From<(f64, f64)> for Vec2 {
    fn from(t: (f64, f64)) -> Vec2 {
        Vec2 { x: t.0, y: t.1 }
    }
}

pub fn total(vs: &[Vec2]) -> Vec2 {
    vs.iter().fold(Vec2::default(), |acc, v| acc + *v)
}
