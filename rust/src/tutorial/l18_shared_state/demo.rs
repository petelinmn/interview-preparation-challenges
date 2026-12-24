//! Примеры к уроку 18. Запуск: `cargo test l18_shared_state::demo -- --nocapture`
use std::collections::HashMap;
use std::sync::atomic::{AtomicBool, AtomicUsize, Ordering};
use std::sync::{Arc, Condvar, LazyLock, Mutex, OnceLock, RwLock};
use std::thread;

#[test]
fn demo_arc_mutex_counter() {
    let counter = Arc::new(Mutex::new(0));
    let handles: Vec<_> = (0..8)
        .map(|_| {
            let c = Arc::clone(&counter);
            thread::spawn(move || {
                for _ in 0..1000 {
                    *c.lock().unwrap() += 1;
                }
            })
        })
        .collect();
    for h in handles {
        h.join().unwrap();
    }
    assert_eq!(*counter.lock().unwrap(), 8000);
    assert_eq!(Arc::strong_count(&counter), 1); // клоны ушли вместе с потоками
}

#[test]
fn demo_guard_scope() {
    let m = Mutex::new(vec![1]);
    {
        let mut g = m.lock().unwrap();
        g.push(2);
    } // охранник уничтожен — блокировка снята
    assert_eq!(m.lock().unwrap().len(), 2);
    assert!(m.try_lock().is_ok());
    let _g = m.lock().unwrap();
    assert!(m.try_lock().is_err()); // занят
}

#[test]
fn demo_rwlock() {
    let cfg = RwLock::new(HashMap::from([("mode", "fast")]));
    {
        let r1 = cfg.read().unwrap();
        let r2 = cfg.read().unwrap(); // читателей может быть много
        assert_eq!(r1["mode"], r2["mode"]);
    }
    cfg.write().unwrap().insert("mode", "safe");
    assert_eq!(cfg.read().unwrap()["mode"], "safe");
}

#[test]
fn demo_atomics() {
    let hits = Arc::new(AtomicUsize::new(0));
    let stop = Arc::new(AtomicBool::new(false));
    let hs: Vec<_> = (0..4)
        .map(|_| {
            let h = Arc::clone(&hits);
            thread::spawn(move || {
                for _ in 0..500 {
                    h.fetch_add(1, Ordering::SeqCst);
                }
            })
        })
        .collect();
    for h in hs {
        h.join().unwrap();
    }
    stop.store(true, Ordering::SeqCst);
    assert_eq!(hits.load(Ordering::SeqCst), 2000);
    assert!(stop.load(Ordering::SeqCst));
}

#[test]
fn demo_condvar_wait_for_flag() {
    let pair = Arc::new((Mutex::new(false), Condvar::new()));
    let p2 = Arc::clone(&pair);
    thread::spawn(move || {
        let (lock, cv) = &*p2;
        *lock.lock().unwrap() = true;
        cv.notify_one();
    });
    let (lock, cv) = &*pair;
    let mut ready = lock.lock().unwrap();
    while !*ready {
        ready = cv.wait(ready).unwrap(); // отпускает мьютекс на время ожидания
    }
    assert!(*ready);
}

static CONFIG: LazyLock<Vec<&'static str>> = LazyLock::new(|| vec!["a", "b"]);
static ONCE: OnceLock<usize> = OnceLock::new();

#[test]
fn demo_lazy_statics() {
    assert_eq!(CONFIG.len(), 2); // инициализируется при первом обращении
    assert_eq!(*ONCE.get_or_init(|| 7), 7);
    assert_eq!(*ONCE.get_or_init(|| 99), 7); // второй раз не выполняется
}

#[test]
fn demo_poisoning() {
    let m = Arc::new(Mutex::new(1));
    let m2 = Arc::clone(&m);
    let _ = thread::spawn(move || {
        let _g = m2.lock().unwrap();
        panic!("падаем под замком");
    })
    .join();
    assert!(m.is_poisoned());
    let value = m.lock().unwrap_or_else(|e| e.into_inner()); // осознанно забираем данные
    assert_eq!(*value, 1);
}
