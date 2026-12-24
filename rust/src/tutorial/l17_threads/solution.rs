// Решение урока 17.
//
// Разбор:
//  * spawn_squares: `move` переносит i внутрь замыкания; join по порядку сохраняет порядок.
//  * parallel_sum / parallel_map: `thread::scope` позволяет потокам занимать срезы
//    без Arc; join внутри scope. Размер куска = ceil(len / parts), чтобы кусков было не больше parts.
//    Для f берём общую ссылку `&f` (Sync), поэтому замыкания потоков остаются Send.
//  * fan_in: каждому потоку свой клон Sender; оригинальный tx уничтожаем, иначе
//    `rx.iter()` никогда не завершится. Потоки не join'им: канал закроется сам, когда
//    последний Sender (в потоке) будет уничтожен.
//  * run_isolated: join() превращает панику потока в Err, `.ok()` делает Option.
use std::sync::mpsc;
use std::thread;

pub fn spawn_squares(n: usize) -> Vec<usize> {
    let handles: Vec<_> = (0..n).map(|i| thread::spawn(move || i * i)).collect();
    handles.into_iter().map(|h| h.join().unwrap()).collect()
}

pub fn parallel_sum(v: &[i64], parts: usize) -> i64 {
    if v.is_empty() {
        return 0;
    }
    let size = v.len().div_ceil(parts.max(1));
    thread::scope(|s| {
        let handles: Vec<_> = v
            .chunks(size)
            .map(|c| s.spawn(move || c.iter().sum::<i64>()))
            .collect();
        handles.into_iter().map(|h| h.join().unwrap()).sum()
    })
}

pub fn parallel_map(v: &[i32], parts: usize, f: impl Fn(i32) -> i32 + Sync) -> Vec<i32> {
    if v.is_empty() {
        return Vec::new();
    }
    let size = v.len().div_ceil(parts.max(1));
    let f = &f;
    thread::scope(|s| {
        let handles: Vec<_> = v
            .chunks(size)
            .map(|c| s.spawn(move || c.iter().map(|&x| f(x)).collect::<Vec<_>>()))
            .collect();
        handles
            .into_iter()
            .flat_map(|h| h.join().unwrap())
            .collect()
    })
}

pub fn fan_in(workers: usize, per_worker: usize) -> Vec<usize> {
    let (tx, rx) = mpsc::channel();
    for w in 0..workers {
        let tx = tx.clone();
        thread::spawn(move || {
            for i in 0..per_worker {
                tx.send(w * 1000 + i).unwrap();
            }
        });
    }
    drop(tx);
    let mut out: Vec<usize> = rx.iter().collect();
    out.sort();
    out
}

pub fn run_isolated<F: FnOnce() -> i32 + Send + 'static>(f: F) -> Option<i32> {
    thread::spawn(f).join().ok()
}
