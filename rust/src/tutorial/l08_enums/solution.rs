// Решение урока 8.
//
// Разбор:
//  * Shape::area: match по &self; поля связываются ссылками, поэтому в вариантах
//    с кортежем разыменовываем (`*a`) или копируем через `let (a, b, c) = (*a, *b, *c)`.
//  * Weekday: `matches!` для is_weekend; next и from_number — исчерпывающие match.
//  * parse_cmd: приводим к нижнему регистру, делим на слова и сопоставляем срез слов
//    шаблоном `["push", n]`, это идиоматичный способ разбора команд.
//  * run: Option::pop + match; `Add` проверяет длину ДО двух pop.
//  * first_even_square: find → map, `?` не нужен.
use super::types::*;

impl Shape {
    pub fn area(&self) -> f64 {
        match self {
            Shape::Circle { r } => std::f64::consts::PI * r * r,
            Shape::Rect { w, h } => w * h,
            Shape::Triangle(a, b, c) => {
                let s = (a + b + c) / 2.0;
                (s * (s - a) * (s - b) * (s - c)).sqrt()
            }
        }
    }
}

impl Weekday {
    pub fn is_weekend(&self) -> bool {
        matches!(self, Weekday::Sat | Weekday::Sun)
    }

    pub fn next(&self) -> Weekday {
        match self {
            Weekday::Mon => Weekday::Tue,
            Weekday::Tue => Weekday::Wed,
            Weekday::Wed => Weekday::Thu,
            Weekday::Thu => Weekday::Fri,
            Weekday::Fri => Weekday::Sat,
            Weekday::Sat => Weekday::Sun,
            Weekday::Sun => Weekday::Mon,
        }
    }

    pub fn from_number(n: u8) -> Option<Weekday> {
        Some(match n {
            1 => Weekday::Mon,
            2 => Weekday::Tue,
            3 => Weekday::Wed,
            4 => Weekday::Thu,
            5 => Weekday::Fri,
            6 => Weekday::Sat,
            7 => Weekday::Sun,
            _ => return None,
        })
    }
}

pub fn parse_cmd(s: &str) -> Option<Cmd> {
    let lower = s.to_lowercase();
    let words: Vec<&str> = lower.split_whitespace().collect();
    match words.as_slice() {
        ["push", n] => n.parse().ok().map(Cmd::Push),
        ["pop"] => Some(Cmd::Pop),
        ["add"] => Some(Cmd::Add),
        ["clear"] => Some(Cmd::Clear),
        _ => None,
    }
}

pub fn run(cmds: &[Cmd]) -> Vec<i32> {
    let mut stack = Vec::new();
    for cmd in cmds {
        match cmd {
            Cmd::Push(n) => stack.push(*n),
            Cmd::Pop => {
                stack.pop();
            }
            Cmd::Add => {
                if stack.len() >= 2 {
                    let b = stack.pop().unwrap();
                    let a = stack.pop().unwrap();
                    stack.push(a + b);
                }
            }
            Cmd::Clear => stack.clear(),
        }
    }
    stack
}

pub fn first_even_square(v: &[i32]) -> Option<i32> {
    v.iter().find(|x| *x % 2 == 0).map(|x| x * x)
}

pub fn parse_or_default(s: &str, default: i32) -> i32 {
    s.trim().parse().unwrap_or(default)
}
