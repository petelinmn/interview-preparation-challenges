use super::*;
use std::sync::atomic::{AtomicUsize, Ordering};
use std::sync::{Arc, mpsc};
use std::time::Duration;

#[test]
fn applies_stages_in_order_and_keeps_element_order() {
    let stages: Vec<Stage<i64>> = vec![
        map_stage(|x| x + 1),
        map_stage(|x| x * 2),
        map_stage(|x| x - 3),
    ];
    let out = run_pipeline((0..1000).collect(), stages, 4).unwrap();
    let expected: Vec<i64> = (0..1000).map(|x| (x + 1) * 2 - 3).collect();
    assert_eq!(out, expected);
}

#[test]
fn no_stages_returns_the_input() {
    assert_eq!(
        run_pipeline(vec![1, 2, 3], vec![], 2).unwrap(),
        vec![1, 2, 3]
    );
    assert_eq!(
        run_pipeline(Vec::<i32>::new(), vec![], 2).unwrap(),
        Vec::<i32>::new()
    );
}

#[test]
fn empty_input_with_stages() {
    let out = run_pipeline(Vec::<i32>::new(), vec![map_stage(|x| x + 1)], 1).unwrap();
    assert!(out.is_empty());
}

#[test]
fn works_with_strings_and_zero_buffer() {
    let stages: Vec<Stage<String>> = vec![
        map_stage(|s: String| s.trim().to_string()),
        map_stage(|s: String| s.to_uppercase()),
    ];
    let out = run_pipeline(vec![" a ".into(), "bc ".into()], stages, 0).unwrap();
    assert_eq!(out, vec!["A", "BC"]);
}

#[test]
fn stages_run_concurrently() {
    // две стадии по 30 мс на 10 элементов: последовательно ≈ 600 мс, конвейером ≈ 330 мс
    let slow = || {
        map_stage(|x: u32| {
            std::thread::sleep(Duration::from_millis(30));
            x
        })
    };
    let start = std::time::Instant::now();
    let out = run_pipeline((0..10).collect(), vec![slow(), slow()], 2).unwrap();
    let elapsed = start.elapsed();
    assert_eq!(out.len(), 10);
    assert!(
        elapsed < Duration::from_millis(520),
        "стадии должны перекрываться, заняло {elapsed:?}"
    );
}

#[test]
fn a_slow_consumer_applies_backpressure_to_the_source() {
    let produced = Arc::new(AtomicUsize::new(0));
    let (gate_tx, gate_rx) = mpsc::channel::<()>();
    let gate_rx = std::sync::Mutex::new(gate_rx);
    let p = Arc::clone(&produced);
    let count_stage = map_stage(move |x: usize| {
        p.fetch_add(1, Ordering::SeqCst);
        x
    });
    let blocker = map_stage(move |x: usize| {
        let _ = gate_rx.lock().unwrap().recv_timeout(Duration::from_secs(5));
        x
    });
    let handle = std::thread::spawn(move || {
        run_pipeline((0..10_000).collect(), vec![count_stage, blocker], 2)
            .unwrap()
            .len()
    });
    std::thread::sleep(Duration::from_millis(200));
    let in_flight = produced.load(Ordering::SeqCst);
    assert!(
        in_flight < 20,
        "источник не должен убегать вперёд при заблокированном потребителе: {in_flight}"
    );
    drop(gate_tx); // gate закрыт — blocker перестаёт ждать
    assert_eq!(handle.join().unwrap(), 10_000);
}

#[test]
fn a_panicking_stage_is_reported_without_hanging() {
    let stages: Vec<Stage<i32>> = vec![
        map_stage(|x| x + 1),
        map_stage(|x| {
            if x == 50 {
                panic!("stage failure");
            }
            x
        }),
        map_stage(|x| x * 2),
    ];
    let result = run_pipeline((0..10_000).collect(), stages, 3);
    assert_eq!(result, Err(PipelineError::StagePanicked(1)));
}

#[test]
fn the_first_stage_may_panic_and_the_smallest_index_wins() {
    let stages: Vec<Stage<i32>> = vec![
        map_stage(|_| panic!("first")),
        map_stage(|_| panic!("second")),
    ];
    assert_eq!(
        run_pipeline(vec![1, 2, 3], stages, 1),
        Err(PipelineError::StagePanicked(0))
    );
}

#[test]
fn the_last_stage_may_panic() {
    let stages: Vec<Stage<i32>> = vec![map_stage(|x| x), map_stage(|_| panic!("last"))];
    assert_eq!(
        run_pipeline(vec![1], stages, 1),
        Err(PipelineError::StagePanicked(1))
    );
}
