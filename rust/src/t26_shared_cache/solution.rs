use std::collections::HashMap;
use std::hash::Hash;
use std::sync::{Arc, OnceLock, RwLock};

// ============================================================================
// РЕШЕНИЕ задачи 26. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: вытеснение (LRU/TTL), асинхронный init (tokio OnceCell),
// соотношение чтений и записей, число ключей, нужна ли статистика.
//
// Разбор.
//   - Карта: ключ -> Arc<OnceLock<Arc<V>>>. «Ячейка» OnceLock заполняется
//     ровно один раз: get_or_init блокирует конкурентов ТОЛЬКО на этой ячейке,
//     пока первый поток вычисляет значение. Блокировка всей карты на время
//     init остановила бы работу со всеми ключами.
//   - Две фазы: (1) под read-блокировкой ищем ячейку — самый частый путь,
//     читатели не мешают друг другу; (2) если ячейки нет, берём write и
//     вставляем её через entry().or_default() (повторная проверка внутри
//     entry исключает гонку «двое вставили свою»). Затем отпускаем блокировку и
//     вызываем cell.get_or_init(init).
//   - Паника в init: OnceLock остаётся пустым — следующий вызов повторит
//     вычисление; а блокировка карты не отравлена, потому что в этот момент
//     мы её не держим.
//   - Возвращаем Arc<V>: значение можно использовать после remove ключа, без
//     удержания блокировки и без клонирования V.
//   - len() считает только заполненные ячейки (ячейка могла появиться, а
//     вычисление ещё идёт).
//   - Clone вручную: derive потребовал бы K: Clone, V: Clone, а клонируем
//     только Arc.
//
// Что обычно спрашивают дальше:
//   - Шардирование карты (несколько RwLock), DashMap, moka, LazyLock,
//     thundering herd и stale-while-revalidate.
// ============================================================================

pub struct SharedCache<K, V> {
    map: Arc<RwLock<HashMap<K, Arc<OnceLock<Arc<V>>>>>>,
}

impl<K, V> Clone for SharedCache<K, V> {
    fn clone(&self) -> Self {
        SharedCache {
            map: Arc::clone(&self.map),
        }
    }
}

impl<K: Eq + Hash + Clone + Send + Sync, V: Send + Sync> SharedCache<K, V> {
    pub fn new() -> Self {
        SharedCache {
            map: Arc::new(RwLock::new(HashMap::new())),
        }
    }

    fn cell(&self, key: &K) -> Option<Arc<OnceLock<Arc<V>>>> {
        self.map
            .read()
            .unwrap_or_else(|e| e.into_inner())
            .get(key)
            .cloned()
    }

    pub fn get(&self, key: &K) -> Option<Arc<V>> {
        self.cell(key)?.get().cloned()
    }

    pub fn insert(&self, key: K, value: V) -> Option<Arc<V>> {
        let cell = OnceLock::new();
        let _ = cell.set(Arc::new(value));
        let mut map = self.map.write().unwrap_or_else(|e| e.into_inner());
        map.insert(key, Arc::new(cell))
            .and_then(|old| old.get().cloned())
    }

    pub fn get_or_insert_with(&self, key: K, init: impl FnOnce() -> V) -> Arc<V> {
        let cell = match self.cell(&key) {
            Some(cell) => cell,
            None => {
                let mut map = self.map.write().unwrap_or_else(|e| e.into_inner());
                Arc::clone(map.entry(key).or_default())
            }
        };
        Arc::clone(cell.get_or_init(|| Arc::new(init())))
    }

    pub fn remove(&self, key: &K) -> bool {
        self.map
            .write()
            .unwrap_or_else(|e| e.into_inner())
            .remove(key)
            .is_some()
    }

    pub fn len(&self) -> usize {
        self.map
            .read()
            .unwrap_or_else(|e| e.into_inner())
            .values()
            .filter(|c| c.get().is_some())
            .count()
    }
}
