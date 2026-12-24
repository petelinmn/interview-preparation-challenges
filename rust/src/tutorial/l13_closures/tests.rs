use super::*;
use std::cell::Cell;

#[test]
fn adder_works_and_is_reusable() {
    let add3 = make_adder(3);
    assert_eq!(add3(4), 7);
    assert_eq!(add3(-3), 0);
    let add_neg = make_adder(-10);
    assert_eq!(add_neg(10), 0);
}

#[test]
fn counter_counts_per_instance() {
    let mut a = make_counter();
    assert_eq!((a(), a(), a()), (1, 2, 3));
    let mut b = make_counter();
    assert_eq!(b(), 1); // независимое состояние
    assert_eq!(a(), 4);
}

#[test]
fn compose_chains() {
    let f = compose(|x: i32| x + 1, |y: i32| y * 10);
    assert_eq!(f(4), 50);
    let to_len = compose(|s: &str| s.trim(), |s: &str| s.len());
    assert_eq!(to_len("  ab "), 2);
    let types = compose(|x: i32| x as f64, |y: f64| format!("{y:.1}"));
    assert_eq!(types(2), "2.0");
}

#[test]
fn apply_n_cases() {
    assert_eq!(apply_n(|x| x * 2, 3, 1), 8);
    assert_eq!(apply_n(|x| x + 1, 0, 5), 5);
    assert_eq!(apply_n(|x| x - 1, 4, 0), -4);
}

#[test]
fn calculator_cases() {
    assert_eq!(calculator("add").unwrap()(2, 3), 5);
    assert_eq!(calculator("sub").unwrap()(2, 3), -1);
    assert_eq!(calculator("mul").unwrap()(4, 3), 12);
    assert!(calculator("pow").is_none());
    assert!(calculator("").is_none());
}

#[test]
fn retry_returns_first_success() {
    let mut calls = 0;
    let r: Result<i32, String> = retry(5, || {
        calls += 1;
        if calls < 3 {
            Err(format!("fail {calls}"))
        } else {
            Ok(calls)
        }
    });
    assert_eq!(r, Ok(3));
    assert_eq!(calls, 3);
}

#[test]
fn retry_gives_last_error() {
    let mut calls = 0;
    let r: Result<(), String> = retry(3, || {
        calls += 1;
        Err(format!("fail {calls}"))
    });
    assert_eq!(r, Err("fail 3".to_string()));
    assert_eq!(calls, 3);
}

#[test]
fn retry_zero_attempts_calls_once() {
    let mut calls = 0;
    let r: Result<(), &str> = retry(0, || {
        calls += 1;
        Err("x")
    });
    assert!(r.is_err());
    assert_eq!(calls, 1);
}

#[test]
fn with_default_is_lazy() {
    let called = Cell::new(false);
    let v = with_default(Some(1), || {
        called.set(true);
        99
    });
    assert_eq!(v, 1);
    assert!(!called.get(), "make() не должен вызываться при Some");

    let w = with_default(None, || {
        called.set(true);
        99
    });
    assert_eq!(w, 99);
    assert!(called.get());
}

#[test]
fn sort_desc_by_is_stable() {
    let mut v = vec!["bb", "a", "cc", "ddd", "e"];
    sort_desc_by(&mut v, |s| s.len());
    assert_eq!(v, ["ddd", "bb", "cc", "a", "e"]);
    let mut n = vec![3, 1, 2];
    sort_desc_by(&mut n, |x| *x);
    assert_eq!(n, [3, 2, 1]);
    let mut e: Vec<i32> = vec![];
    sort_desc_by(&mut e, |x| *x);
}

#[test]
fn memoize_calls_f_once_per_argument() {
    let calls = Cell::new(0);
    let mut sq = memoize(|x| {
        calls.set(calls.get() + 1);
        x * x
    });
    assert_eq!(sq(4), 16);
    assert_eq!(sq(4), 16);
    assert_eq!(sq(5), 25);
    assert_eq!(sq(4), 16);
    assert_eq!(calls.get(), 2);
}
