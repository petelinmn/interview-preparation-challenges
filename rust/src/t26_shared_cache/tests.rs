use super::*;
use std::sync::Arc;
use std::sync::atomic::{AtomicUsize, Ordering};
use std::sync::mpsc;
use std::thread;
use std::time::Duration;

#[test]
fn basic_insert_get_remove() {
    let cache: SharedCache<String, i32> = SharedCache::new();
    assert_eq!(cache.get(&"a".to_string()), None);
    assert_eq!(cache.insert("a".to_string(), 1), None);
    assert_eq!(cache.get(&"a".to_string()).as_deref(), Some(&1));
    assert_eq!(cache.insert("a".to_string(), 2).as_deref(), Some(&1));
    assert_eq!(cache.len(), 1);
    assert!(cache.remove(&"a".to_string()));
    assert!(!cache.remove(&"a".to_string()));
    assert_eq!(cache.len(), 0);
}

#[test]
fn get_or_insert_with_computes_once_sequentially() {
    let cache: SharedCache<u32, String> = SharedCache::new();
    let calls = AtomicUsize::new(0);
    let a = cache.get_or_insert_with(1, || {
        calls.fetch_add(1, Ordering::SeqCst);
        "one".to_string()
    });
    let b = cache.get_or_insert_with(1, || {
        calls.fetch_add(1, Ordering::SeqCst);
        "other".to_string()
    });
    assert_eq!(*a, "one");
    assert!(Arc::ptr_eq(&a, &b));
    assert_eq!(calls.load(Ordering::SeqCst), 1);
}

#[test]
fn many_threads_share_one_computation() {
    let cache: SharedCache<&'static str, u64> = SharedCache::new();
    let calls = Arc::new(AtomicUsize::new(0));
    let handles: Vec<_> = (0..16)
        .map(|_| {
            let cache = cache.clone();
            let calls = Arc::clone(&calls);
            thread::spawn(move || {
                cache.get_or_insert_with("k", || {
                    calls.fetch_add(1, Ordering::SeqCst);
                    thread::sleep(Duration::from_millis(50));
                    42
                })
            })
        })
        .collect();
    let values: Vec<Arc<u64>> = handles.into_iter().map(|h| h.join().unwrap()).collect();
    assert_eq!(
        calls.load(Ordering::SeqCst),
        1,
        "init должен выполниться один раз"
    );
    assert!(values.iter().all(|v| **v == 42));
    assert!(values.windows(2).all(|w| Arc::ptr_eq(&w[0], &w[1])));
}

#[test]
fn a_slow_key_does_not_block_other_keys() {
    let cache: SharedCache<&'static str, i32> = SharedCache::new();
    let (started_tx, started_rx) = mpsc::channel();
    let (release_tx, release_rx) = mpsc::channel::<()>();

    let slow = {
        let cache = cache.clone();
        thread::spawn(move || {
            cache.get_or_insert_with("slow", || {
                started_tx.send(()).unwrap();
                let _ = release_rx.recv_timeout(Duration::from_secs(5));
                1
            })
        })
    };
    started_rx
        .recv_timeout(Duration::from_secs(5))
        .expect("медленная загрузка не стартовала");

    // пока "slow" вычисляется, другие ключи и чтение должны работать
    let (tx, rx) = mpsc::channel();
    let c2 = cache.clone();
    thread::spawn(move || {
        let v = c2.get_or_insert_with("fast", || 2);
        let missing = c2.get(&"slow");
        tx.send((*v, missing.is_none())).unwrap();
    });
    let (fast, slow_missing) = rx
        .recv_timeout(Duration::from_secs(5))
        .expect("блокировка карты не должна удерживаться во время init");
    assert_eq!(fast, 2);
    assert!(slow_missing, "вычисляемое значение ещё не видно через get");
    assert_eq!(cache.len(), 1, "len считает только вычисленные");

    release_tx.send(()).unwrap();
    assert_eq!(*slow.join().unwrap(), 1);
    assert_eq!(cache.len(), 2);
}

#[test]
fn a_panicking_init_leaves_the_cache_usable() {
    let cache: SharedCache<u8, i32> = SharedCache::new();
    let c = cache.clone();
    let result = thread::spawn(move || {
        c.get_or_insert_with(1, || panic!("init failed"));
    })
    .join();
    assert!(result.is_err());
    assert_eq!(cache.get(&1), None);
    assert_eq!(*cache.get_or_insert_with(1, || 7), 7);
    assert_eq!(*cache.get_or_insert_with(2, || 8), 8);
}

#[test]
fn clones_share_the_same_data() {
    let a: SharedCache<u8, &str> = SharedCache::new();
    let b = a.clone();
    a.insert(1, "x");
    assert_eq!(b.get(&1).as_deref(), Some(&"x"));
    b.remove(&1);
    assert_eq!(a.get(&1), None);
}

#[test]
fn values_outlive_removal() {
    let cache: SharedCache<u8, String> = SharedCache::new();
    let v = cache.get_or_insert_with(1, || "keep".to_string());
    cache.remove(&1);
    assert_eq!(*v, "keep");
}

#[test]
fn concurrent_readers_and_writers_stay_consistent() {
    let cache: SharedCache<u32, u32> = SharedCache::new();
    let handles: Vec<_> = (0..8)
        .map(|t| {
            let cache = cache.clone();
            thread::spawn(move || {
                for i in 0..500 {
                    let key = i % 50;
                    let v = cache.get_or_insert_with(key, || key * 10);
                    assert_eq!(*v, key * 10);
                    if t == 0 && i % 100 == 99 {
                        cache.remove(&key);
                    }
                }
            })
        })
        .collect();
    for h in handles {
        h.join().unwrap();
    }
    assert!(cache.len() <= 50);
}
