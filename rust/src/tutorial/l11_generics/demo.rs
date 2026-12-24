//! Примеры к уроку 11. Запуск: `cargo test l11_generics::demo -- --nocapture`
use std::collections::HashMap;
use std::fmt::{Debug, Display};
use std::hash::Hash;

fn max_of<T: PartialOrd>(a: T, b: T) -> T {
    if a > b { a } else { b }
}

fn show_all<T>(items: &[T]) -> String
where
    T: Display,
{
    items
        .iter()
        .map(|x| x.to_string())
        .collect::<Vec<_>>()
        .join("|")
}

fn count_by<T, K, F>(items: &[T], key: F) -> HashMap<K, usize>
where
    K: Eq + Hash,
    F: Fn(&T) -> K,
{
    let mut m = HashMap::new();
    for it in items {
        *m.entry(key(it)).or_insert(0) += 1;
    }
    m
}

#[test]
fn demo_generic_functions() {
    assert_eq!(max_of(3, 8), 8);
    assert_eq!(max_of(2.5, -1.0), 2.5);
    assert_eq!(max_of("a", "b"), "b");
    assert_eq!(show_all(&[1, 2, 3]), "1|2|3");
    assert_eq!(show_all(&["x", "y"]), "x|y");
}

#[test]
fn demo_key_function() {
    let words = ["apple", "avocado", "banana", "blueberry", "cherry"];
    let by_first = count_by(&words, |w| w.chars().next().unwrap());
    assert_eq!(by_first[&'a'], 2);
    assert_eq!(by_first[&'c'], 1);
    let by_len_parity = count_by(&words, |w| w.len() % 2 == 0);
    assert_eq!(by_len_parity[&true], 2);
}

struct Wrapper<T> {
    value: T,
}

impl<T> Wrapper<T> {
    fn new(value: T) -> Self {
        Self { value }
    }
    fn into_inner(self) -> T {
        self.value
    }
}

impl<T: Debug> Wrapper<T> {
    // метод есть только при T: Debug
    fn debug(&self) -> String {
        format!("{:?}", self.value)
    }
}

#[test]
fn demo_generic_struct_and_conditional_impl() {
    let w = Wrapper::new(vec![1, 2]);
    assert_eq!(w.debug(), "[1, 2]");
    assert_eq!(w.into_inner(), [1, 2]);
}

#[test]
fn demo_turbofish_and_default() {
    let n = "42".parse::<u8>().unwrap();
    let total = [1, 2, 3].iter().sum::<i32>();
    let v = Vec::<u8>::with_capacity(8);
    assert_eq!((n, total, v.len()), (42, 6, 0));

    fn make<T: Default>() -> T {
        T::default()
    }
    let s: String = make();
    let x: i64 = make();
    assert_eq!((s.as_str(), x), ("", 0));
}

#[test]
fn demo_const_generics() {
    fn sum<const N: usize>(a: [i32; N]) -> i32 {
        a.iter().sum()
    }
    assert_eq!(sum([1, 2, 3]), 6);
    assert_eq!(sum([5; 10]), 50);
}
