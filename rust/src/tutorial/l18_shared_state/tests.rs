use super::*;
use std::sync::{Arc, Mutex, mpsc};
use std::thread;
use std::time::Duration;

#[test]
fn counters_are_exact() {
    assert_eq!(count_with_mutex(8, 1000), 8000);
    assert_eq!(count_with_atomic(8, 1000), 8000);
    assert_eq!(count_with_mutex(0, 10), 0);
    assert_eq!(count_with_atomic(3, 0), 0);
}

#[test]
fn cache_basic() {
    let c = Cache::new();
    assert_eq!(c.get("a"), None);
    assert_eq!(c.put("a", 1), None);
    assert_eq!(c.put("a", 2), Some(1));
    assert_eq!(c.get("a"), Some(2));
    assert_eq!(c.len(), 1);
}

#[test]
fn cache_get_or_compute_caches() {
    let c = Cache::new();
    let mut calls = 0;
    assert_eq!(
        c.get_or_compute("k", || {
            calls += 1;
            10
        }),
        10
    );
    assert_eq!(
        c.get_or_compute("k", || {
            calls += 1;
            99
        }),
        10
    );
    assert_eq!(calls, 1);
    assert_eq!(c.get("k"), Some(10));
}

#[test]
fn cache_is_shared_between_threads() {
    let c = Arc::new(Cache::new());
    let computed = Arc::new(Mutex::new(0));
    let hs: Vec<_> = (0..8)
        .map(|_| {
            let c = Arc::clone(&c);
            let computed = Arc::clone(&computed);
            thread::spawn(move || {
                c.get_or_compute("shared", || {
                    *computed.lock().unwrap() += 1;
                    5
                })
            })
        })
        .collect();
    for h in hs {
        assert_eq!(h.join().unwrap(), 5);
    }
    assert_eq!(
        *computed.lock().unwrap(),
        1,
        "f должна вызваться ровно один раз"
    );
    assert_eq!(c.len(), 1);
}

#[test]
fn worker_pool_cases() {
    assert_eq!(worker_pool(vec![3, 1, 2], 2), [1, 4, 9]);
    assert_eq!(worker_pool(vec![5], 0), [25]);
    assert!(worker_pool(vec![], 4).is_empty());
    let big: Vec<u32> = (1..=100).collect();
    let r = worker_pool(big, 8);
    assert_eq!(r.len(), 100);
    assert_eq!(r[99], 10_000);
    assert_eq!(worker_pool(vec![70_000], 1), [4_900_000_000]); // не переполняется u32
}

#[test]
fn transfer_basic() {
    let acc = [Mutex::new(100), Mutex::new(50)];
    assert_eq!(transfer(&acc, 0, 1, 30), Ok(()));
    assert_eq!(*acc[0].lock().unwrap(), 70);
    assert_eq!(*acc[1].lock().unwrap(), 80);
    assert_eq!(transfer(&acc, 1, 0, 80), Ok(()));
    assert_eq!(*acc[0].lock().unwrap(), 150);
    assert_eq!(*acc[1].lock().unwrap(), 0);
}

#[test]
fn transfer_errors_do_not_change_balances() {
    let acc = [Mutex::new(10), Mutex::new(10)];
    assert_eq!(
        transfer(&acc, 0, 1, 11),
        Err("insufficient funds".to_string())
    );
    assert_eq!(transfer(&acc, 0, 0, 1), Err("bad index".to_string()));
    assert_eq!(transfer(&acc, 0, 2, 1), Err("bad index".to_string()));
    assert_eq!(transfer(&acc, 5, 0, 1), Err("bad index".to_string()));
    assert_eq!(*acc[0].lock().unwrap(), 10);
    assert_eq!(*acc[1].lock().unwrap(), 10);
}

#[test]
fn transfer_opposite_directions_do_not_deadlock() {
    let acc = Arc::new([Mutex::new(1_000_000), Mutex::new(1_000_000)]);
    let (tx, rx) = mpsc::channel();
    for dir in 0..2 {
        let acc = Arc::clone(&acc);
        let tx = tx.clone();
        thread::spawn(move || {
            let (from, to) = if dir == 0 { (0, 1) } else { (1, 0) };
            for _ in 0..20_000 {
                let _ = transfer(&acc[..], from, to, 1);
            }
            tx.send(()).unwrap();
        });
    }
    for _ in 0..2 {
        rx.recv_timeout(Duration::from_secs(5))
            .expect("похоже на взаимную блокировку: захватывай замки в порядке индексов");
    }
    let total = *acc[0].lock().unwrap() + *acc[1].lock().unwrap();
    assert_eq!(total, 2_000_000); // деньги не пропали и не появились
}
