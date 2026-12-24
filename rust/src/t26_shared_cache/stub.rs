use std::collections::HashMap;
use std::hash::Hash;
use std::sync::{Arc, OnceLock, RwLock};

// ============================================================================
// Задача 26: потокобезопасный кэш на Arc<RwLock<HashMap>> с однократной загрузкой
// ============================================================================
//
// Контекст. Несколько потоков читают общий кэш. Дорогое вычисление значения
// для ключа должно выполняться РОВНО ОДИН раз, даже если за ним одновременно
// пришло много потоков, и не должно блокировать работу с другими ключами.
//
// Требования (SharedCache<K, V>):
//   1. new(); Clone — дешёвое копирование, все копии видят одни данные
//      (внутри Arc). K: Eq + Hash + Clone + Send + Sync, V: Send + Sync.
//   2. get(&self, key) -> Option<Arc<V>>: значение, если оно уже вычислено.
//   3. insert(&self, key, value) -> Option<Arc<V>>: кладёт готовое значение,
//      возвращает прежнее (если было вычислено).
//   4. get_or_insert_with(&self, key: K, init: impl FnOnce() -> V) -> Arc<V>:
//      если значения нет — вычисляет его. Для одного ключа init выполняется
//      НЕ БОЛЕЕ одного раза, остальные потоки ждут и получают тот же Arc.
//      Пока один ключ вычисляется, чтение и вычисление ДРУГИХ ключей идут
//      без ожидания (init вызывается вне блокировки карты).
//   5. Если init запаниковал, кэш остаётся рабочим: ключ можно вычислить
//      повторно, а блокировка карты не «отравляется» навсегда.
//   6. remove(&self, key) -> bool; len(&self) считает только вычисленные
//      значения.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Вытеснение? Асинхронный init? Сколько
//     потоков и какое соотношение чтений и записей?)
//   - Почему RwLock, а не Mutex? Что такое «шторм» на пустом ключе?
//   - Почему нельзя вызывать init под write-блокировкой всей карты?
//   - Как OnceLock решает «ровно один раз» и чем отличается от Once?
//
// Проверка:  cargo test t26_shared_cache
//            cargo test --features solution t26_shared_cache   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. HashMap<K, Arc<OnceLock<Arc<V>>>> — у каждого ключа своя «ячейка».
//   2. Сначала найди ячейку под read-блокировкой; нет — вставь под write
//      (entry().or_default()). Затем cell.get_or_init(init) уже без блокировки.
// ============================================================================

pub struct SharedCache<K, V> {
    // TODO: поля
    _map: Arc<RwLock<HashMap<K, Arc<OnceLock<Arc<V>>>>>>,
}

impl<K, V> Clone for SharedCache<K, V> {
    fn clone(&self) -> Self {
        todo!()
    }
}

impl<K: Eq + Hash + Clone + Send + Sync, V: Send + Sync> SharedCache<K, V> {
    pub fn new() -> Self {
        todo!()
    }

    pub fn get(&self, _key: &K) -> Option<Arc<V>> {
        todo!()
    }

    pub fn insert(&self, _key: K, _value: V) -> Option<Arc<V>> {
        todo!()
    }

    pub fn get_or_insert_with(&self, _key: K, _init: impl FnOnce() -> V) -> Arc<V> {
        todo!()
    }

    pub fn remove(&self, _key: &K) -> bool {
        todo!()
    }

    pub fn len(&self) -> usize {
        todo!()
    }
}
