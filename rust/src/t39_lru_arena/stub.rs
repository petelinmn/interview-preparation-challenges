use std::collections::HashMap;
use std::hash::Hash;

// ============================================================================
// Задача 39: LRU-кэш за O(1) на арене с индексами (без unsafe)
// ============================================================================
//
// Контекст. В задаче t06 LRU делался за O(n). Теперь все операции должны
// выполняться за O(1): двусвязный список + HashMap. В Rust двусвязный список с
// указателями — это боль (владение, Rc<RefCell>, unsafe), поэтому узлы
// хранятся в Vec («арена»), а ссылки между ними — индексы.
//
// Требования (LruCache<K, V>, K: Eq + Hash + Clone):
//   1. new(capacity): capacity == 0 — кэш ничего не хранит (put игнорируется,
//      возвращает None).
//   2. get(&mut self, key) -> Option<&V> — помечает ключ самым свежим.
//      get_mut(&mut self, key) -> Option<&mut V> — то же, но изменяемо.
//      peek(&self, key) -> Option<&V> — без изменения порядка.
//   3. put(&mut self, key, value) -> Option<(K, V)>: вставка/обновление
//      (ключ становится самым свежим). Если новый ключ не помещается —
//      вытесняется самый давний, и пара возвращается. Обновление существующего
//      ключа ничего не вытесняет (None).
//   4. remove(&mut self, key) -> Option<V>; len(); is_empty(); contains(&key).
//   5. keys_mru_first(&self) -> Vec<K>: ключи от самого свежего к самому
//      давнему (для тестов и отладки).
//   6. Все операции — O(1) (амортизированно). Память под узлы переиспользуется:
//      удалённые и вытесненные слоты возвращаются в список свободных и
//      занимаются снова. arena_len(&self) -> usize — число выделенных
//      слотов; оно НИКОГДА не превышает capacity.
//   7. Без unsafe и без Rc/RefCell.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Потокобезопасность — Mutex снаружи
//     или шардирование? TTL? Размер в байтах?)
//   - Почему двусвязный список сложен в Rust (владение: у узла два
//     «владельца» — prev и next) и как индексы решают проблему?
//   - Почему K: Clone (ключ лежит и в карте, и в узле) и как этого избежать?
//   - Зачем «список свободных слотов»: без него remove оставлял бы дыры.
//
// Проверка:  cargo test t39_lru_arena
//            cargo test --features solution t39_lru_arena   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Node { key, value, prev: usize, next: usize } и константа NIL = usize::MAX.
//   2. Вспомогательные функции detach(i) и attach_front(i) — вся логика списка в них.
//   3. Вытеснение: tail -> detach -> remove из карты -> слот переиспользуй под новый узел.
// ============================================================================

pub struct LruCache<K, V> {
    // TODO: поля
    _index: HashMap<K, usize>,
    _marker: std::marker::PhantomData<V>,
}

impl<K: Eq + Hash + Clone, V> LruCache<K, V> {
    pub fn new(_capacity: usize) -> Self {
        todo!()
    }

    pub fn get(&mut self, _key: &K) -> Option<&V> {
        todo!()
    }

    pub fn get_mut(&mut self, _key: &K) -> Option<&mut V> {
        todo!()
    }

    pub fn peek(&self, _key: &K) -> Option<&V> {
        todo!()
    }

    pub fn put(&mut self, _key: K, _value: V) -> Option<(K, V)> {
        todo!()
    }

    pub fn remove(&mut self, _key: &K) -> Option<V> {
        todo!()
    }

    pub fn len(&self) -> usize {
        todo!()
    }

    pub fn is_empty(&self) -> bool {
        todo!()
    }

    pub fn contains(&self, _key: &K) -> bool {
        todo!()
    }

    pub fn keys_mru_first(&self) -> Vec<K> {
        todo!()
    }

    pub fn arena_len(&self) -> usize {
        todo!()
    }
}
