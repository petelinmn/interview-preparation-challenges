//! Типы урока 11 (общие для заготовки и решения).

#[derive(Debug, Default, Clone, PartialEq)]
pub struct Stack<T> {
    pub items: Vec<T>,
}

#[derive(Debug, Clone, PartialEq)]
pub struct Pair<T> {
    pub a: T,
    pub b: T,
}
