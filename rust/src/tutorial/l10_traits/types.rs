//! Типы урока 10 (общие для заготовки и решения).

pub trait Animal {
    fn name(&self) -> String;
    fn sound(&self) -> String;

    /// Реализация по умолчанию, переопределять не нужно: "Rex says woof".
    fn speak(&self) -> String {
        format!("{} says {}", self.name(), self.sound())
    }
}

pub struct Dog {
    pub name: String,
}

pub struct Cat {
    pub name: String,
}

/// Корова безымянная: имя всегда "Cow".
pub struct Cow;

#[derive(Debug, Clone, Copy, PartialEq, Default)]
pub struct Vec2 {
    pub x: f64,
    pub y: f64,
}
