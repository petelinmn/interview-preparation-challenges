// Решение урока 18.
//
// Разбор:
//  * count_with_mutex: каждый поток получает свой клон Arc; охранник живёт одну
//    итерацию, поэтому потоки не ждут друг друга дольше необходимого.
//  * count_with_atomic: fetch_add атомарен, мьютекс не нужен.
//  * Cache: RwLock<HashMap>. get_or_compute: двойная проверка. Под read смотрим быстрый путь;
//    если нет значения, берём write и делаем entry().or_insert_with(f): если другой поток
//    успел вставить значение между двумя блокировками, f не вызывается (FnOnce остаётся неиспользованным).
//  * worker_pool: Receiver не Clone и не Sync, поэтому Arc<Mutex<Receiver>>; охранник лок'а
//    живёт только на время recv() (`let job = rx.lock().unwrap().recv()` освобождает мьютекс
//    сразу после выражения); потоки завершаются, когда канал заданий закрыт.
//  * transfer: два замка берём в порядке индексов, значит цикл ожидания невозможен.
use super::types::*;
use std::collections::HashMap;
use std::sync::atomic::{AtomicUsize, Ordering};
use std::sync::{Arc, Mutex, mpsc};
use std::thread;

pub fn count_with_mutex(threads: usize, per_thread: usize) -> usize {
    let counter = Arc::new(Mutex::new(0usize));
    let handles: Vec<_> = (0..threads)
        .map(|_| {
            let c = Arc::clone(&counter);
            thread::spawn(move || {
                for _ in 0..per_thread {
                    *c.lock().unwrap() += 1;
                }
            })
        })
        .collect();
    for h in handles {
        h.join().unwrap();
    }
    let total = *counter.lock().unwrap();
    total
}

pub fn count_with_atomic(threads: usize, per_thread: usize) -> usize {
    let counter = Arc::new(AtomicUsize::new(0));
    let handles: Vec<_> = (0..threads)
        .map(|_| {
            let c = Arc::clone(&counter);
            thread::spawn(move || {
                for _ in 0..per_thread {
                    c.fetch_add(1, Ordering::SeqCst);
                }
            })
        })
        .collect();
    for h in handles {
        h.join().unwrap();
    }
    counter.load(Ordering::SeqCst)
}

impl Cache {
    pub fn new() -> Self {
        Cache {
            map: std::sync::RwLock::new(HashMap::new()),
        }
    }

    pub fn get(&self, key: &str) -> Option<i32> {
        self.map.read().unwrap().get(key).copied()
    }

    pub fn put(&self, key: &str, value: i32) -> Option<i32> {
        self.map.write().unwrap().insert(key.to_string(), value)
    }

    pub fn len(&self) -> usize {
        self.map.read().unwrap().len()
    }

    pub fn get_or_compute(&self, key: &str, f: impl FnOnce() -> i32) -> i32 {
        if let Some(v) = self.get(key) {
            return v;
        }
        let mut w = self.map.write().unwrap();
        *w.entry(key.to_string()).or_insert_with(f)
    }
}

pub fn worker_pool(jobs: Vec<u32>, workers: usize) -> Vec<u64> {
    let (job_tx, job_rx) = mpsc::channel::<u32>();
    let (res_tx, res_rx) = mpsc::channel::<u64>();
    let job_rx = Arc::new(Mutex::new(job_rx));
    for _ in 0..workers.max(1) {
        let rx = Arc::clone(&job_rx);
        let tx = res_tx.clone();
        thread::spawn(move || {
            loop {
                let job = rx.lock().unwrap().recv(); // замок отпущен сразу после recv
                match job {
                    Ok(j) => tx.send(j as u64 * j as u64).unwrap(),
                    Err(_) => break, // канал заданий закрыт
                }
            }
        });
    }
    drop(res_tx);
    for j in jobs {
        job_tx.send(j).unwrap();
    }
    drop(job_tx);
    let mut out: Vec<u64> = res_rx.iter().collect();
    out.sort();
    out
}

pub fn transfer(
    accounts: &[Mutex<i64>],
    from: usize,
    to: usize,
    amount: i64,
) -> Result<(), String> {
    if from == to || from >= accounts.len() || to >= accounts.len() {
        return Err("bad index".to_string());
    }
    let (lo, hi) = (from.min(to), from.max(to));
    let mut first = accounts[lo].lock().unwrap();
    let mut second = accounts[hi].lock().unwrap();
    let (src, dst) = if from == lo {
        (&mut *first, &mut *second)
    } else {
        (&mut *second, &mut *first)
    };
    if *src < amount {
        return Err("insufficient funds".to_string());
    }
    *src -= amount;
    *dst += amount;
    Ok(())
}
