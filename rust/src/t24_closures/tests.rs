use super::*;
use std::cell::Cell;
use std::rc::Rc;

#[test]
fn adder_and_compose() {
    let add5 = make_adder(5);
    assert_eq!(add5(1), 6);
    assert_eq!(add5(-5), 0);
    let f = compose(make_adder(1), |x| x * 10);
    assert_eq!(f(2), 30);
    let to_len = compose(|s: &str| s.trim().to_string(), |s: String| s.len());
    assert_eq!(to_len("  abc "), 3);
}

#[test]
fn adders_are_independent() {
    let a = make_adder(1);
    let b = make_adder(100);
    assert_eq!((a(1), b(1)), (2, 101));
}

#[test]
fn counters_have_independent_state() {
    let mut c1 = counter();
    let mut c2 = counter();
    assert_eq!((c1(), c1(), c1()), (1, 2, 3));
    assert_eq!(c2(), 1);
    assert_eq!(c1(), 4);
}

#[test]
fn memoize_calls_the_function_once_per_argument() {
    let calls = Rc::new(Cell::new(0));
    let counter = calls.clone();
    let mut square = memoize(move |x: u64| {
        counter.set(counter.get() + 1);
        x * x
    });
    assert_eq!(square(4), 16);
    assert_eq!(square(4), 16);
    assert_eq!(square(5), 25);
    assert_eq!(square(4), 16);
    assert_eq!(calls.get(), 2);
}

#[test]
fn memoize_with_owned_keys_and_values() {
    let mut upper = memoize(|s: String| s.to_uppercase());
    assert_eq!(upper("abc".to_string()), "ABC");
    assert_eq!(upper("abc".to_string()), "ABC");
}

#[test]
fn retry_stops_at_first_success() {
    let mut seen = Vec::new();
    let result: Result<&str, String> = retry(5, |n| {
        seen.push(n);
        if n < 3 {
            Err(format!("fail {n}"))
        } else {
            Ok("done")
        }
    });
    assert_eq!(result, Ok("done"));
    assert_eq!(seen, vec![1, 2, 3]);
}

#[test]
fn retry_returns_the_last_error() {
    let result: Result<(), String> = retry(3, |n| Err(format!("fail {n}")));
    assert_eq!(result, Err("fail 3".to_string()));
}

#[test]
fn retry_always_tries_at_least_once() {
    let mut calls = 0;
    let r: Result<(), ()> = retry(0, |_| {
        calls += 1;
        Err(())
    });
    assert!(r.is_err());
    assert_eq!(calls, 1);
}

#[test]
fn once_runs_the_closure_a_single_time() {
    let data = vec![1, 2, 3];
    let mut f = once(move || data.into_iter().sum::<i32>());
    assert_eq!(f(), Some(6));
    assert_eq!(f(), None);
    assert_eq!(f(), None);
}

#[test]
fn once_accepts_non_clone_captures() {
    struct Token(String);
    let t = Token("secret".into());
    let mut f = once(move || t.0);
    assert_eq!(f().as_deref(), Some("secret"));
}

#[test]
fn pipeline_applies_steps_in_order() {
    let p = Pipeline::new()
        .step(|x: i32| x + 1)
        .step(|x| x * 2)
        .step(|x| x - 3);
    assert_eq!(p.len(), 3);
    assert_eq!(p.run(5), 9);
    assert_eq!(p.run(0), -1);
}

#[test]
fn pipeline_can_hold_stateful_closures_and_strings() {
    let suffix = String::from("!");
    let p = Pipeline::new()
        .step(|s: String| s.trim().to_string())
        .step(move |s| format!("{s}{suffix}"));
    assert_eq!(p.run("  hi ".to_string()), "hi!");
    assert_eq!(Pipeline::<i32>::new().run(7), 7);
    assert_eq!(Pipeline::<i32>::new().len(), 0);
}
