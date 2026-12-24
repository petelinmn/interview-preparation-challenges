use std::cell::Cell;
use std::collections::VecDeque;
use std::rc::Rc;
use std::time::Duration;

// ============================================================================
// РЕШЕНИЕ задачи 40. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: один процесс или кластер (Redis + Lua, GCRA), допустим
// ли всплеск, что вернуть клиенту (Retry-After), ключи (по клиенту/IP).
//
// Разбор.
//   - Token bucket: «корзина» вмещает capacity токенов и пополняется с
//     постоянной скоростью; запрос забирает токены. Допускает всплеск до
//     capacity и затем средний поток refill_per_sec.
//   - Целочисленная арифметика: токены хранятся в «милли-токенах»
//     (1 токен = 1000). Пополнение за elapsed_ms миллисекунд = elapsed_ms *
//     rate милли-токенов (rate токенов/с = rate/1000 токенов за мс). Никаких f64
//     — нет накопленной погрешности.
//   - Точка последнего пополнения сдвигается на ЦЕЛЫЕ миллисекунды: иначе дробная
//     часть времени терялась бы при частых опросах, и поток «отставал» бы от
//     заявленной скорости.
//   - Пополнение лениво: считается в момент обращения, без таймеров и потоков.
//   - time_until: недостающие милли-токены / rate, округление ВВЕРХ до
//     миллисекунды — клиенту безопасно подождать это время и получить токены.
//   - Sliding window (лог): VecDeque меток времени разрешённых событий.
//     Устаревшие (<= now - window) удаляем с головы; если осталось < limit —
//     разрешаем и добавляем метку. Память O(limit). Точнее fixed window (нет
//     двойного всплеска на стыке окон), но дороже по памяти.
//   - Отклонённые запросы не записываем: иначе настойчивый клиент никогда бы
//     не вышел из блокировки.
//
// Что обычно спрашивают дальше:
//   - Leaky bucket, GCRA (одно значение на ключ), sliding window counter
//     (две корзины), распределённый лимитер, справедливость между клиентами.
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
    clock: C,
    capacity_milli: u64,
    rate: u64,
    tokens_milli: u64,
    last_refill: Duration,
}

impl<C: Clock> TokenBucket<C> {
    pub fn new(capacity: u32, refill_per_sec: u32, clock: C) -> Self {
        let now = clock.now();
        TokenBucket {
            clock,
            capacity_milli: u64::from(capacity) * 1000,
            rate: u64::from(refill_per_sec),
            tokens_milli: u64::from(capacity) * 1000,
            last_refill: now,
        }
    }

    fn refill(&mut self) {
        let now = self.clock.now();
        let elapsed_ms = now.saturating_sub(self.last_refill).as_millis() as u64;
        if elapsed_ms == 0 {
            return;
        }
        self.last_refill += Duration::from_millis(elapsed_ms);
        let added = elapsed_ms.saturating_mul(self.rate);
        self.tokens_milli = self
            .tokens_milli
            .saturating_add(added)
            .min(self.capacity_milli);
    }

    pub fn try_acquire(&mut self, n: u32) -> bool {
        self.refill();
        let need = u64::from(n) * 1000;
        if need <= self.tokens_milli {
            self.tokens_milli -= need;
            true
        } else {
            false
        }
    }

    pub fn available(&mut self) -> u32 {
        self.refill();
        (self.tokens_milli / 1000) as u32
    }

    pub fn time_until(&mut self, n: u32) -> Option<Duration> {
        self.refill();
        let need = u64::from(n) * 1000;
        if need > self.capacity_milli {
            return None;
        }
        if need <= self.tokens_milli {
            return Some(Duration::ZERO);
        }
        if self.rate == 0 {
            return None;
        }
        let missing = need - self.tokens_milli;
        let ms = missing.div_ceil(self.rate);
        Some(Duration::from_millis(ms))
    }
}

pub struct SlidingWindow<C: Clock> {
    clock: C,
    limit: usize,
    window: Duration,
    events: VecDeque<Duration>,
}

impl<C: Clock> SlidingWindow<C> {
    pub fn new(limit: usize, window: Duration, clock: C) -> Self {
        SlidingWindow {
            clock,
            limit,
            window,
            events: VecDeque::new(),
        }
    }

    fn expire(&mut self) {
        let now = self.clock.now();
        while let Some(&oldest) = self.events.front() {
            if now.saturating_sub(oldest) >= self.window {
                self.events.pop_front();
            } else {
                break;
            }
        }
    }

    pub fn allow(&mut self) -> bool {
        self.expire();
        if self.events.len() < self.limit {
            self.events.push_back(self.clock.now());
            true
        } else {
            false
        }
    }

    pub fn remaining(&mut self) -> usize {
        self.expire();
        self.limit - self.events.len()
    }
}
