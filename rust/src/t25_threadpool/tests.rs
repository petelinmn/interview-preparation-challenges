use super::*;
use std::sync::atomic::{AtomicUsize, Ordering};
use std::sync::{Arc, Barrier, mpsc};
use std::time::Duration;

#[test]
fn runs_every_queued_job_before_drop_returns() {
    let counter = Arc::new(AtomicUsize::new(0));
    {
        let pool = ThreadPool::new(4);
        assert_eq!(pool.size(), 4);
        for _ in 0..200 {
            let c = Arc::clone(&counter);
            pool.execute(move || {
                std::thread::sleep(Duration::from_micros(200));
                c.fetch_add(1, Ordering::SeqCst);
            });
        }
    }
    assert_eq!(counter.load(Ordering::SeqCst), 200);
}

#[test]
#[should_panic(expected = "size must be positive")]
fn zero_size_is_rejected() {
    let _ = ThreadPool::new(0);
}

#[test]
fn jobs_really_run_in_parallel() {
    let pool = ThreadPool::new(4);
    let barrier = Arc::new(Barrier::new(4));
    let (tx, rx) = mpsc::channel();
    for _ in 0..4 {
        let b = Arc::clone(&barrier);
        let tx = tx.clone();
        pool.execute(move || {
            b.wait(); // вернётся только если все 4 задачи идут одновременно
            tx.send(()).unwrap();
        });
    }
    for _ in 0..4 {
        rx.recv_timeout(Duration::from_secs(5))
            .expect("задачи должны выполняться параллельно");
    }
}

#[test]
fn a_panicking_job_does_not_kill_the_worker() {
    let pool = ThreadPool::new(1);
    pool.execute(|| panic!("boom"));
    let (tx, rx) = mpsc::channel();
    pool.execute(move || tx.send("alive").unwrap());
    assert_eq!(rx.recv_timeout(Duration::from_secs(5)), Ok("alive"));
}

#[test]
fn the_single_worker_keeps_fifo_order() {
    let pool = ThreadPool::new(1);
    let (tx, rx) = mpsc::channel();
    for i in 0..20 {
        let tx = tx.clone();
        pool.execute(move || tx.send(i).unwrap());
    }
    drop(tx);
    let got: Vec<i32> = rx.iter().collect();
    assert_eq!(got, (0..20).collect::<Vec<_>>());
}

#[test]
fn run_all_preserves_order_regardless_of_completion_time() {
    let pool = ThreadPool::new(4);
    let jobs: Vec<Task<usize>> = (0..8usize)
        .map(|i| {
            Box::new(move || {
                std::thread::sleep(Duration::from_millis((8 - i as u64) * 5));
                i * i
            }) as Task<usize>
        })
        .collect();
    let results = pool.run_all(jobs);
    assert_eq!(results, (0..8).map(|i| Some(i * i)).collect::<Vec<_>>());
}

#[test]
fn run_all_marks_panicked_jobs_as_none() {
    let pool = ThreadPool::new(2);
    let jobs: Vec<Task<i32>> = vec![
        Box::new(|| 1),
        Box::new(|| panic!("bad job")),
        Box::new(|| 3),
    ];
    assert_eq!(pool.run_all(jobs), vec![Some(1), None, Some(3)]);
    assert_eq!(pool.run_all::<i32>(vec![]), Vec::<Option<i32>>::new());
}

#[test]
fn a_blocked_job_does_not_prevent_other_workers_from_taking_jobs() {
    let pool = ThreadPool::new(2);
    let (release_tx, release_rx) = mpsc::channel::<()>();
    let (done_tx, done_rx) = mpsc::channel();
    pool.execute(move || {
        let _ = release_rx.recv_timeout(Duration::from_secs(5));
    });
    pool.execute(move || done_tx.send(()).unwrap());
    done_rx
        .recv_timeout(Duration::from_secs(5))
        .expect("второй рабочий должен взять задачу, пока первый занят");
    release_tx.send(()).unwrap();
}
