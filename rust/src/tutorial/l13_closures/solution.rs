// Решение урока 13.
//
// Разбор:
//  * make_adder: `move` переносит n внутрь; без него замыкание ссылалось бы на
//    локальную переменную, которая умирает при выходе.
//  * make_counter: `let mut n` внутри + `move`: замыкание владеет состоянием
//    и поэтому FnMut.
//  * compose: оба параметра по значению (`impl Fn`), в замыкание они переезжают через move.
//  * calculator: у каждой ветки свой тип замыкания, поэтому Box<dyn Fn>.
//  * retry: цикл на attempts - 1 попыток с игнорированием ошибки и финальный вызов,
//    результат которого и возвращается (последняя ошибка либо успех).
//  * with_default: FnOnce, вызов единственный и только в ветке None (`unwrap_or_else`).
//  * sort_desc_by: Reverse переворачивает порядок Ord; sort_by_key стабилен.
//  * memoize: HashMap внутри замыкания; `entry().or_insert_with` вызывает f только на промах.
use std::cmp::Reverse;
use std::collections::HashMap;

pub fn make_adder(n: i32) -> impl Fn(i32) -> i32 {
    move |x| x + n
}

pub fn make_counter() -> impl FnMut() -> u32 {
    let mut n = 0;
    move || {
        n += 1;
        n
    }
}

pub fn compose<A, B, C>(f: impl Fn(A) -> B, g: impl Fn(B) -> C) -> impl Fn(A) -> C {
    move |a| g(f(a))
}

pub fn apply_n(f: impl Fn(i32) -> i32, n: usize, x: i32) -> i32 {
    (0..n).fold(x, |acc, _| f(acc))
}

pub fn calculator(op: &str) -> Option<Box<dyn Fn(i32, i32) -> i32>> {
    match op {
        "add" => Some(Box::new(|a, b| a + b)),
        "sub" => Some(Box::new(|a, b| a - b)),
        "mul" => Some(Box::new(|a, b| a * b)),
        _ => None,
    }
}

pub fn retry<T, E, F: FnMut() -> Result<T, E>>(attempts: usize, mut f: F) -> Result<T, E> {
    for _ in 1..attempts {
        if let Ok(v) = f() {
            return Ok(v);
        }
    }
    f()
}

pub fn with_default<T>(opt: Option<T>, make: impl FnOnce() -> T) -> T {
    opt.unwrap_or_else(make)
}

pub fn sort_desc_by<T, K: Ord>(v: &mut [T], key: impl Fn(&T) -> K) {
    v.sort_by_key(|x| Reverse(key(x)));
}

pub fn memoize(f: impl Fn(u64) -> u64) -> impl FnMut(u64) -> u64 {
    let mut cache: HashMap<u64, u64> = HashMap::new();
    move |x| *cache.entry(x).or_insert_with(|| f(x))
}
