use std::cell::Cell;
use std::collections::HashMap;
use std::hash::Hash;
use std::rc::Rc;
use std::time::Duration;

// ============================================================================
// РЕШЕНИЕ задачи 16. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: фоновая очистка, потокобезопасность (Mutex снаружи или
// шардирование), политика вытеснения (по сроку или LRU), метрики.
//
// Разбор.
//   - Время приходит через трейт Clock: тесты двигают ManualClock вручную и не
//     спят. Rc<T>: Clock позволяет тесту оставить себе Rc<ManualClock> и
//     передать клон кэшу.
//   - Хранится момент ИСТЕЧЕНИЯ (expires_at), а не момент создания: у записей
//     разные TTL, а сравнение сводится к `now >= expires_at`. None — вечная.
//   - get(&mut self): ленивое удаление просроченного меняет карту, поэтому
//     нужен &mut. len(&self) такого права не имеет и просто не считает мёртвых.
//   - Борроу-чекер: нельзя держать &Entry из `self.map.get` и одновременно
//     вызывать `self.map.remove`. Сначала вычисляем bool «просрочено»
//     (ссылка умирает), затем удаляем, затем берём новую ссылку для результата.
//   - Вытеснение: сначала purge (просроченное — бесплатно), затем запись с
//     минимальным expires_at; None считаем Duration::MAX. Линейный поиск O(n) —
//     для больших кэшей нужна куча/индекс по сроку.
//   - Перезапись существующего ключа вытеснять никого не должна — проверяем
//     contains_key до проверки размера.
//
// Что обычно спрашивают дальше:
//   - LRU вместо «ближайший срок», шардированный Mutex, moka/quick_cache,
//     time wheel для миллионов записей.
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

struct Entry<V> {
    value: V,
    expires_at: Option<Duration>,
}

impl<V> Entry<V> {
    fn is_expired(&self, now: Duration) -> bool {
        matches!(self.expires_at, Some(t) if now >= t)
    }
}

pub struct TtlCache<K, V, C: Clock> {
    clock: C,
    default_ttl: Option<Duration>,
    max_size: usize,
    map: HashMap<K, Entry<V>>,
}

impl<K: Eq + Hash + Clone, V, C: Clock> TtlCache<K, V, C> {
    pub fn new(clock: C, default_ttl: Option<Duration>, max_size: usize) -> Self {
        TtlCache {
            clock,
            default_ttl,
            max_size,
            map: HashMap::new(),
        }
    }

    pub fn insert(&mut self, key: K, value: V) {
        let ttl = self.default_ttl;
        self.put(key, value, ttl);
    }

    pub fn insert_with_ttl(&mut self, key: K, value: V, ttl: Duration) {
        self.put(key, value, Some(ttl));
    }

    fn put(&mut self, key: K, value: V, ttl: Option<Duration>) {
        let now = self.clock.now();
        if self.max_size > 0 && !self.map.contains_key(&key) && self.map.len() >= self.max_size {
            self.purge();
            if self.map.len() >= self.max_size {
                let victim = self
                    .map
                    .iter()
                    .min_by_key(|(_, e)| e.expires_at.unwrap_or(Duration::MAX))
                    .map(|(k, _)| k.clone());
                if let Some(k) = victim {
                    self.map.remove(&k);
                }
            }
        }
        self.map.insert(
            key,
            Entry {
                value,
                expires_at: ttl.map(|t| now + t),
            },
        );
    }

    pub fn get(&mut self, key: &K) -> Option<&V> {
        let now = self.clock.now();
        let expired = self.map.get(key)?.is_expired(now);
        if expired {
            self.map.remove(key);
            return None;
        }
        self.map.get(key).map(|e| &e.value)
    }

    pub fn remove(&mut self, key: &K) -> bool {
        self.map.remove(key).is_some()
    }

    pub fn len(&self) -> usize {
        let now = self.clock.now();
        self.map.values().filter(|e| !e.is_expired(now)).count()
    }

    pub fn purge(&mut self) -> usize {
        let now = self.clock.now();
        let before = self.map.len();
        self.map.retain(|_, e| !e.is_expired(now));
        before - self.map.len()
    }
}
