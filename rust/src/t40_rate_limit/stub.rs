use std::cell::Cell;
use std::collections::VecDeque;
use std::rc::Rc;
use std::time::Duration;

// ============================================================================
// Задача 40: ограничители частоты — token bucket и скользящее окно
// ============================================================================
//
// Контекст. API нельзя перегружать: нужны два классических ограничителя.
// Время приходит через трейт Clock, чтобы тесты не спали.
//
// Уже готово (не трогай): трейт Clock, ManualClock и impl Clock для Rc<T>.
//
// Требования:
//   1. TokenBucket<C: Clock>::new(capacity: u32, refill_per_sec: u32, clock: C):
//      бакет изначально ПОЛОН. Токены пополняются непрерывно со скоростью
//      refill_per_sec в секунду, но не выше capacity.
//        try_acquire(&mut self, n: u32) -> bool — забирает n токенов, если
//          хватает (n == 0 — всегда true); иначе false и ничего не списывает;
//        available(&mut self) -> u32 — целое число доступных токенов (дробная
//          часть НЕ теряется между вызовами);
//        time_until(&mut self, n: u32) -> Option<Duration> — через сколько
//          будет доступно n токенов (ZERO, если уже можно); None, если n >
//          capacity или пополнение нулевое, а токенов не хватает.
//        Погрешность не накапливается: пополнение считается целочисленно
//        (например, в «милли-токенах»), а не f64.
//   2. SlidingWindow<C: Clock>::new(limit: usize, window: Duration, clock: C):
//      allow(&mut self) -> bool — не более limit событий за любое окно
//      длиной window (событие в момент t учитывается в окне (t - window, t]:
//      событие, произошедшее ровно window назад, уже не считается).
//      Отклонённые запросы НЕ записываются. limit == 0 — всегда false.
//      Память O(limit): храни только метки времени разрешённых событий и
//      выбрасывай устаревшие.
//   3. remaining(&mut self) -> usize — сколько событий ещё можно разрешить
//      прямо сейчас.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Один процесс или кластер — Redis?
//     Допустим ли всплеск (burst)? Что вернуть клиенту — Retry-After?)
//   - Token bucket против sliding window против leaky bucket: разрешённый
//     всплеск, сглаживание, память.
//   - Почему f64 для токенов опасен (накопление ошибки) и как работает
//     целочисленная арифметика с «милли-токенами»?
//   - Почему отклонённые запросы не должны продлевать блокировку?
//
// Проверка:  cargo test t40_rate_limit
//            cargo test --features solution t40_rate_limit   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. milli = токены * 1000; за elapsed_ms прибавляется elapsed_ms * rate.
//   2. last_refill сдвигай на ЦЕЛЫЕ миллисекунды, чтобы не терять остаток времени.
// ============================================================================

pub trait Clock {
    /// Время с произвольной точки отсчёта (монотонное).
    fn now(&self) -> Duration;
}

/// Часы, которые двигаются вручную (для тестов).
pub struct ManualClock {
    now: Cell<Duration>,
}

impl ManualClock {
    pub fn new() -> Self {
        ManualClock {
            now: Cell::new(Duration::ZERO),
        }
    }

    pub fn advance(&self, d: Duration) {
        self.now.set(self.now.get() + d);
    }
}

impl Clock for ManualClock {
    fn now(&self) -> Duration {
        self.now.get()
    }
}

impl<T: Clock + ?Sized> Clock for Rc<T> {
    fn now(&self) -> Duration {
        (**self).now()
    }
}

pub struct TokenBucket<C: Clock> {
    // TODO: поля
    _clock: C,
}

impl<C: Clock> TokenBucket<C> {
    pub fn new(_capacity: u32, _refill_per_sec: u32, _clock: C) -> Self {
        todo!()
    }

    pub fn try_acquire(&mut self, _n: u32) -> bool {
        todo!()
    }

    pub fn available(&mut self) -> u32 {
        todo!()
    }

    pub fn time_until(&mut self, _n: u32) -> Option<Duration> {
        todo!()
    }
}

pub struct SlidingWindow<C: Clock> {
    // TODO: поля
    _clock: C,
    _events: VecDeque<Duration>,
}

impl<C: Clock> SlidingWindow<C> {
    pub fn new(_limit: usize, _window: Duration, _clock: C) -> Self {
        todo!()
    }

    pub fn allow(&mut self) -> bool {
        todo!()
    }

    pub fn remaining(&mut self) -> usize {
        todo!()
    }
}
