//! Типы урока 8 (общие для заготовки и решения).

#[derive(Debug, Clone, PartialEq)]
pub enum Shape {
    Circle {
        r: f64,
    },
    Rect {
        w: f64,
        h: f64,
    },
    /// Три стороны.
    Triangle(f64, f64, f64),
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Weekday {
    Mon,
    Tue,
    Wed,
    Thu,
    Fri,
    Sat,
    Sun,
}

#[derive(Debug, Clone, PartialEq)]
pub enum Cmd {
    Push(i32),
    Pop,
    Add,
    Clear,
}
