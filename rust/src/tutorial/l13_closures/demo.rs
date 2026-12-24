//! Примеры к уроку 13. Запуск: `cargo test l13_closures::demo -- --nocapture`
use std::collections::HashMap;

#[test]
fn demo_capture_by_ref_and_move() {
    let base = 10;
    let add = |x| x + base; // заимствует base
    assert_eq!(add(5), 15);

    let name = String::from("ann");
    let owns = move || name.len(); // забрало name
    assert_eq!(owns(), 3);
    // println!("{name}"); // ошибка: name перемещена в замыкание
}

#[test]
fn demo_fn_fnmut_fnonce() {
    fn call_twice(f: impl Fn() -> i32) -> i32 {
        f() + f()
    }
    fn call_n_times(mut f: impl FnMut(), n: usize) {
        for _ in 0..n {
            f();
        }
    }
    fn call_once(f: impl FnOnce() -> String) -> String {
        f()
    }

    assert_eq!(call_twice(|| 21), 42);

    let mut hits = 0;
    call_n_times(|| hits += 1, 3); // FnMut меняет захваченное
    assert_eq!(hits, 3);

    let s = String::from("moved");
    assert_eq!(call_once(move || s), "moved"); // FnOnce отдаёт владение
}

#[test]
fn demo_return_closures() {
    fn multiplier(k: i32) -> impl Fn(i32) -> i32 {
        move |x| x * k
    }
    fn pick(neg: bool) -> Box<dyn Fn(i32) -> i32> {
        if neg {
            Box::new(|x| -x)
        } else {
            Box::new(|x| x)
        }
    }
    assert_eq!(multiplier(3)(7), 21);
    assert_eq!(pick(true)(5), -5);
    assert_eq!(pick(false)(5), 5);
}

#[test]
fn demo_function_pointers_and_paths() {
    fn double(x: i32) -> i32 {
        x * 2
    }
    let f: fn(i32) -> i32 = double; // указатель на функцию
    assert_eq!(f(4), 8);
    assert_eq!([1, 2, 3].map(double), [2, 4, 6]);
    let lens: Vec<usize> = ["a", "bcd"].iter().map(|s| s.len()).collect();
    assert_eq!(lens, [1, 3]);
    let abs: Vec<i32> = [-1, 2, -3].into_iter().map(i32::abs).collect(); // путь к методу
    assert_eq!(abs, [1, 2, 3]);
}

#[test]
fn demo_callbacks_in_a_struct() {
    struct Bus {
        handlers: Vec<Box<dyn Fn(&str) -> String>>,
    }
    let mut bus = Bus { handlers: vec![] };
    bus.handlers.push(Box::new(|m| format!("A:{m}")));
    let prefix = String::from("B");
    bus.handlers
        .push(Box::new(move |m| format!("{prefix}:{m}")));
    let out: Vec<String> = bus.handlers.iter().map(|h| h("hi")).collect();
    assert_eq!(out, ["A:hi", "B:hi"]);
}

#[test]
fn demo_cache_in_closure() {
    let mut cache: HashMap<u32, u32> = HashMap::new();
    let mut square = |x: u32| *cache.entry(x).or_insert_with(|| x * x);
    assert_eq!(square(4), 16);
    assert_eq!(square(4), 16);
    assert_eq!(cache.len(), 1);
}
