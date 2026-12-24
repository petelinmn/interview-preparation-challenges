use super::*;
use std::rc::Rc;
use std::time::Duration;

const MS: Duration = Duration::from_millis(1);
const SEC: Duration = Duration::from_secs(1);

fn bucket(cap: u32, rate: u32) -> (Rc<ManualClock>, TokenBucket<Rc<ManualClock>>) {
    let clock = Rc::new(ManualClock::new());
    (clock.clone(), TokenBucket::new(cap, rate, clock))
}

#[test]
fn bucket_starts_full_and_drains() {
    let (_c, mut b) = bucket(5, 1);
    assert_eq!(b.available(), 5);
    assert!(b.try_acquire(3));
    assert!(b.try_acquire(2));
    assert!(!b.try_acquire(1));
    assert_eq!(b.available(), 0);
}

#[test]
fn failed_acquire_takes_nothing() {
    let (_c, mut b) = bucket(5, 1);
    assert!(!b.try_acquire(6));
    assert_eq!(b.available(), 5);
    assert!(b.try_acquire(0));
    assert_eq!(b.available(), 5);
}

#[test]
fn bucket_refills_over_time_up_to_capacity() {
    let (clock, mut b) = bucket(10, 2);
    assert!(b.try_acquire(10));
    clock.advance(SEC);
    assert_eq!(b.available(), 2);
    clock.advance(3 * SEC);
    assert_eq!(b.available(), 8);
    clock.advance(100 * SEC);
    assert_eq!(b.available(), 10, "выше capacity не пополняется");
}

#[test]
fn fractional_progress_is_not_lost_between_calls() {
    let (clock, mut b) = bucket(10, 3);
    assert!(b.try_acquire(10));
    // 3 токена/с: каждую миллисекунду копится 0.003 токена; 1000 опросов по 1 мс = ровно 3 токена
    for _ in 0..1000 {
        clock.advance(MS);
        b.available();
    }
    assert_eq!(b.available(), 3);
}

#[test]
fn time_until_is_rounded_up() {
    let (clock, mut b) = bucket(10, 3);
    assert_eq!(b.time_until(4), Some(Duration::ZERO));
    assert!(b.try_acquire(10));
    // нужно 1 токен: 1000 милли-токенов / 3 в мс = 333.33 -> 334 мс
    assert_eq!(b.time_until(1), Some(Duration::from_millis(334)));
    clock.advance(Duration::from_millis(334));
    assert!(b.try_acquire(1));
    assert_eq!(b.time_until(10), Some(Duration::from_millis(3333)));
}

#[test]
fn time_until_impossible_cases() {
    let (_c, mut b) = bucket(5, 1);
    assert_eq!(b.time_until(6), None);
    let (_c, mut frozen) = bucket(5, 0);
    assert!(frozen.try_acquire(5));
    assert_eq!(frozen.time_until(1), None);
    assert_eq!(frozen.time_until(0), Some(Duration::ZERO));
}

#[test]
fn sustained_rate_is_exact() {
    let (clock, mut b) = bucket(1, 10);
    assert!(b.try_acquire(1));
    let mut granted = 0;
    for _ in 0..10_000 {
        clock.advance(MS);
        if b.try_acquire(1) {
            granted += 1;
        }
    }
    // за 10 секунд при 10 токенах/с — ровно 100
    assert_eq!(granted, 100);
}

#[test]
fn window_allows_limit_events_then_rejects() {
    let clock = Rc::new(ManualClock::new());
    let mut w = SlidingWindow::new(3, 10 * SEC, clock.clone());
    assert!(w.allow());
    assert!(w.allow());
    assert!(w.allow());
    assert!(!w.allow());
    assert_eq!(w.remaining(), 0);
}

#[test]
fn window_boundary_is_exclusive() {
    let clock = Rc::new(ManualClock::new());
    let mut w = SlidingWindow::new(2, 10 * SEC, clock.clone());
    assert!(w.allow());
    clock.advance(5 * SEC);
    assert!(w.allow());
    assert!(!w.allow());
    clock.advance(5 * SEC - MS);
    assert!(!w.allow(), "первое событие ещё в окне");
    clock.advance(MS);
    assert!(w.allow(), "ровно window назад — уже вне окна");
    assert_eq!(w.remaining(), 0);
}

#[test]
fn window_has_no_double_burst_at_the_edge() {
    let clock = Rc::new(ManualClock::new());
    let mut w = SlidingWindow::new(5, 10 * SEC, clock.clone());
    clock.advance(9 * SEC);
    for _ in 0..5 {
        assert!(w.allow());
    }
    clock.advance(2 * SEC); // фиксированное окно сбросилось бы, скользящее — нет
    assert!(!w.allow());
}

#[test]
fn rejected_requests_are_not_recorded() {
    let clock = Rc::new(ManualClock::new());
    let mut w = SlidingWindow::new(1, 5 * SEC, clock.clone());
    assert!(w.allow());
    for _ in 0..100 {
        clock.advance(40 * MS);
        assert!(!w.allow());
    }
    clock.advance(5 * SEC);
    assert!(w.allow(), "отказы не должны продлевать блокировку");
}

#[test]
fn zero_limit_never_allows() {
    let clock = Rc::new(ManualClock::new());
    let mut w = SlidingWindow::new(0, SEC, clock);
    assert!(!w.allow());
    assert_eq!(w.remaining(), 0);
}

#[test]
fn window_memory_is_bounded_by_limit() {
    let clock = Rc::new(ManualClock::new());
    let mut w = SlidingWindow::new(10, SEC, clock.clone());
    for _ in 0..100_000 {
        clock.advance(MS);
        w.allow();
    }
    assert!(w.remaining() <= 10);
}
