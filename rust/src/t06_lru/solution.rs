use std::collections::{HashMap, VecDeque};
use std::hash::Hash;

// ============================================================================
// РЕШЕНИЕ задачи 6. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Потокобезопасность: оборачивают в Mutex снаружи; для высокой нагрузки —
//     шардирование кэша.
//   - Лимит по байтам вместо штук потребует веса записей.
//
// Разбор.
//   - HashMap хранит значения, VecDeque — порядок использования (старый
//     слева). «Потрогать» ключ = найти позицию, удалить, добавить в конец:
//     O(n) по длине очереди. Этого хватает для небольших кэшей.
//   - O(1): двусвязный список. В Rust он неудобен из-за владения; решение без
//     unsafe — Vec-арена узлов с индексами prev/next и HashMap<K, индекс>,
//     свободные слоты переиспользуются. Готовое: крейт lru.
//   - get требует &mut self, потому что меняет порядок — это честно
//     отражено в типе. peek читает без побочных эффектов, &self.
//   - Clone у ключа: ключ лежит и в карте, и в очереди. Альтернативы —
//     Rc<K> или хранить в очереди индексы.
//   - Возврат вытесненной пары (k, v) удобнее, чем молчаливое удаление:
//     вызывающий может сбросить значение на диск.
//   - capacity == 0: нельзя вставлять, иначе len > capacity; проверка в начале put.
//
// Что обычно спрашивают дальше:
//   - Как добавить TTL и инвалидацию? LFU вместо LRU? Concurrent-версия?
// ============================================================================

pub struct LruCache<K, V> {
    capacity: usize,
    map: HashMap<K, V>,
    order: VecDeque<K>,
}

impl<K: Eq + Hash + Clone, V> LruCache<K, V> {
    pub fn new(capacity: usize) -> Self {
        LruCache {
            capacity,
            map: HashMap::new(),
            order: VecDeque::new(),
        }
    }

    fn touch(&mut self, key: &K) {
        if let Some(pos) = self.order.iter().position(|k| k == key) {
            let k = self.order.remove(pos).unwrap();
            self.order.push_back(k);
        }
    }

    pub fn get(&mut self, key: &K) -> Option<&V> {
        if self.map.contains_key(key) {
            self.touch(key);
        }
        self.map.get(key)
    }

    pub fn put(&mut self, key: K, value: V) -> Option<(K, V)> {
        if self.capacity == 0 {
            return None;
        }
        if self.map.contains_key(&key) {
            self.touch(&key);
            self.map.insert(key, value);
            return None;
        }

        let mut evicted = None;
        if self.map.len() == self.capacity {
            if let Some(oldest) = self.order.pop_front() {
                let old_value = self.map.remove(&oldest).expect("order and map are in sync");
                evicted = Some((oldest, old_value));
            }
        }
        self.order.push_back(key.clone());
        self.map.insert(key, value);
        evicted
    }

    pub fn peek(&self, key: &K) -> Option<&V> {
        self.map.get(key)
    }

    pub fn len(&self) -> usize {
        self.map.len()
    }

    pub fn is_empty(&self) -> bool {
        self.map.is_empty()
    }

    pub fn contains(&self, key: &K) -> bool {
        self.map.contains_key(key)
    }
}
