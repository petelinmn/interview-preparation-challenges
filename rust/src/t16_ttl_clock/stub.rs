use std::cell::Cell;
use std::collections::HashMap;
use std::hash::Hash;
use std::rc::Rc;
use std::time::Duration;

// ============================================================================
// Задача 16: кэш с TTL и внедряемыми часами
// ============================================================================
//
// Контекст. Кэш должен забывать записи по времени, но тесты не должны ждать
// настоящие секунды. Поэтому время приходит через трейт Clock.
//
// Уже готово (не трогай): трейт Clock, ManualClock (часы для тестов, двигаются
// вручную) и реализация Clock для Rc<T>, чтобы тест мог держать часы и
// передать их кэшу.
//
// Требования (TtlCache<K, V, C: Clock>):
//   1. new(clock, default_ttl: Option<Duration>, max_size: usize): None —
//      записи по умолчанию не истекают; max_size == 0 — размер не ограничен.
//   2. insert(k, v) — со временем жизни по умолчанию;
//      insert_with_ttl(k, v, ttl) — со своим. Запись живёт, пока
//      now < вставка + ttl (в момент ровно вставка + ttl — уже мертва).
//   3. get(&mut self, k) -> Option<&V>: просроченная запись -> None и
//      удаляется из карты.
//   4. len(&self) считает только живые записи; purge(&mut self) -> usize
//      удаляет просроченные и возвращает их число; remove(&mut self, k) -> bool.
//   5. При переполнении max_size (вставка НОВОГО ключа) сначала удаляются
//      просроченные, затем, если места всё ещё нет, запись, которая истекает
//      раньше всех (записи без срока — последними). Перезапись существующего
//      ключа ничего не вытесняет и обновляет срок жизни.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Фоновая очистка? Потокобезопасность?
//     Что вытеснять — по сроку или LRU?)
//   - Почему время передаётся трейтом, а не вызовом Instant::now() внутри?
//   - Почему get принимает &mut self, а len — &self?
//   - Как вернуть &V после remove из той же карты (борроу-чекер)?
//
// Проверка:  cargo test t16_ttl_clock
//            cargo test --features solution t16_ttl_clock   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Entry { value, expires_at: Option<Duration> } — момент истечения.
//   2. В get сначала выясни «просрочено ли» в отдельном выражении, потом
//      удаляй, и только после этого заново бери ссылку.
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

pub struct TtlCache<K, V, C: Clock> {
    // TODO: поля
    _marker: std::marker::PhantomData<(K, V, C)>,
}

impl<K: Eq + Hash + Clone, V, C: Clock> TtlCache<K, V, C> {
    pub fn new(_clock: C, _default_ttl: Option<Duration>, _max_size: usize) -> Self {
        let _: HashMap<K, V> = HashMap::new();
        todo!()
    }

    pub fn insert(&mut self, _key: K, _value: V) {
        todo!()
    }

    pub fn insert_with_ttl(&mut self, _key: K, _value: V, _ttl: Duration) {
        todo!()
    }

    pub fn get(&mut self, _key: &K) -> Option<&V> {
        todo!()
    }

    pub fn remove(&mut self, _key: &K) -> bool {
        todo!()
    }

    pub fn len(&self) -> usize {
        todo!()
    }

    pub fn purge(&mut self) -> usize {
        todo!()
    }
}
