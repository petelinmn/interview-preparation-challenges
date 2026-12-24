use super::*;
use std::collections::HashSet;
use std::sync::Mutex;
use std::thread;

#[test]
fn spawn_squares_cases() {
    assert_eq!(spawn_squares(4), [0, 1, 4, 9]);
    assert_eq!(spawn_squares(1), [0]);
    assert!(spawn_squares(0).is_empty());
}

#[test]
fn spawn_squares_larger() {
    let r = spawn_squares(50);
    assert_eq!(r.len(), 50);
    assert_eq!(r[49], 49 * 49);
}

#[test]
fn parallel_sum_cases() {
    let v: Vec<i64> = (1..=1000).collect();
    assert_eq!(parallel_sum(&v, 4), 500_500);
    assert_eq!(parallel_sum(&v, 1), 500_500);
    assert_eq!(parallel_sum(&v, 0), 500_500);
    assert_eq!(parallel_sum(&v, 5000), 500_500); // больше частей, чем элементов
    assert_eq!(parallel_sum(&[], 3), 0);
    assert_eq!(parallel_sum(&[-5], 2), -5);
}

#[test]
fn parallel_map_keeps_order() {
    let v: Vec<i32> = (0..100).collect();
    let r = parallel_map(&v, 7, |x| x * 2);
    let want: Vec<i32> = v.iter().map(|x| x * 2).collect();
    assert_eq!(r, want);
    assert!(parallel_map(&[], 3, |x| x).is_empty());
    assert_eq!(parallel_map(&[1, 2, 3], 0, |x| x + 1), [2, 3, 4]);
}

#[test]
fn parallel_map_really_uses_several_threads() {
    let ids = Mutex::new(HashSet::new());
    let v: Vec<i32> = (0..64).collect();
    parallel_map(&v, 4, |x| {
        ids.lock().unwrap().insert(thread::current().id());
        x
    });
    let n = ids.lock().unwrap().len();
    assert!(n >= 2, "ожидали работу в нескольких потоках, потоков: {n}");
    assert!(!ids.lock().unwrap().contains(&thread::current().id()));
}

#[test]
fn fan_in_collects_everything_sorted() {
    let r = fan_in(3, 2);
    assert_eq!(r, [0, 1, 1000, 1001, 2000, 2001]);
    assert!(fan_in(0, 5).is_empty());
    assert!(fan_in(3, 0).is_empty());
    assert_eq!(fan_in(10, 100).len(), 1000);
}

#[test]
fn run_isolated_cases() {
    assert_eq!(run_isolated(|| 42), Some(42));
    assert_eq!(run_isolated(|| -1), Some(-1));
}

#[test]
fn run_isolated_catches_panic() {
    let r = run_isolated(|| {
        if true {
            panic!("expected panic in test");
        }
        0
    });
    assert_eq!(r, None);
}
