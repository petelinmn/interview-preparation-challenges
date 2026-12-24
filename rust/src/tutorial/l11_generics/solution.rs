// Решение урока 11.
//
// Разбор:
//  * Stack<T> — тонкая обёртка над Vec<T>; методы без ограничений на T.
//  * Pair::larger возвращает ссылку: не требует Copy/Clone. `>=`, а не `>`,
//    чтобы при равенстве вернуть `a`.
//  * largest: Copy нужен, чтобы вернуть значение, а не ссылку на него.
//  * count_if принимает любое замыкание `Fn(&T) -> bool` (по ссылке, поэтому
//    элементы не перемещаются).
//  * sum_all: числа не имеют общего «нуля»-трейта в std, но `Sum` его инкапсулирует.
use super::types::*;
use std::fmt::Display;

impl<T> Stack<T> {
    pub fn new() -> Self {
        Stack { items: Vec::new() }
    }

    pub fn push(&mut self, x: T) {
        self.items.push(x);
    }

    pub fn pop(&mut self) -> Option<T> {
        self.items.pop()
    }

    pub fn peek(&self) -> Option<&T> {
        self.items.last()
    }

    pub fn len(&self) -> usize {
        self.items.len()
    }

    pub fn is_empty(&self) -> bool {
        self.items.is_empty()
    }
}

impl<T: PartialOrd + Display> Pair<T> {
    pub fn larger(&self) -> &T {
        if self.a >= self.b { &self.a } else { &self.b }
    }

    pub fn show(&self) -> String {
        format!("a={}, b={}", self.a, self.b)
    }
}

pub fn largest<T: PartialOrd + Copy>(v: &[T]) -> Option<T> {
    let mut it = v.iter().copied();
    let first = it.next()?;
    Some(it.fold(first, |m, x| if x > m { x } else { m }))
}

pub fn count_if<T, F: Fn(&T) -> bool>(v: &[T], pred: F) -> usize {
    v.iter().filter(|x| pred(x)).count()
}

pub fn swap_pair<A, B>(p: (A, B)) -> (B, A) {
    (p.1, p.0)
}

pub fn join_display<T: Display>(v: &[T]) -> String {
    v.iter()
        .map(|x| x.to_string())
        .collect::<Vec<_>>()
        .join(", ")
}

pub fn sum_all<T: Copy + std::iter::Sum<T>>(v: &[T]) -> T {
    v.iter().copied().sum()
}
