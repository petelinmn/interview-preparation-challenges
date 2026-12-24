use std::collections::HashMap;
use std::hash::Hash;

// ============================================================================
// РЕШЕНИЕ задачи 39. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: потокобезопасность (Mutex/шардирование), TTL, учёт
// размера в байтах, статистика попаданий, нужна ли итерация.
//
// Разбор.
//   - Структура: HashMap<K, usize> (ключ -> индекс узла) + двусвязный список
//     узлов в Vec. «Голова» списка — самый свежий, «хвост» — самый давний.
//     Поиск — O(1) через карту, перенос в голову и удаление из середины —
//     O(1), потому что узел знает своих соседей (prev/next).
//   - Почему индексы, а не указатели: в Rust у узла двусвязного списка
//     получается два владельца (prev.next и next.prev). Безопасные варианты —
//     Rc<RefCell<Node>> + Weak (громоздко) или индексы в арене: ссылки
//     становятся обычными числами, и borrow checker не мешает.
//   - NIL = usize::MAX — «нет соседа».
//   - Вся работа со списком сведена к двум операциям: detach(i) (вынуть узел,
//     «сшив» соседей) и attach_front(i) (поставить в голову). get = detach +
//     attach_front. Любые баги в списке — только здесь.
//   - Вытеснение: берём хвост, detach, удаляем его ключ из карты и ПЕРЕИСПОЛЬЗУЕМ
//     тот же слот под новый узел (mem::replace) — арена не растёт.
//   - remove освобождает слот в список свободных (free), следующий put его
//     займёт. Поэтому arena_len() <= capacity всегда.
//   - Ключ хранится дважды (в карте и в узле), поэтому K: Clone. Чтобы
//     избежать — Rc<K> или хранение хэша и сравнение ключа через арену
//     (hashbrown raw entry).
//   - get_mut после detach/attach_front: обновляем порядок, затем возвращаем
//     &mut значения из арены.
//
// Что обычно спрашивают дальше:
//   - Шардирование по хэшу ключа, LRU-K / 2Q / TinyLFU, крейты lru и moka.
// ============================================================================

const NIL: usize = usize::MAX;

struct Node<K, V> {
    key: K,
    value: V,
    prev: usize,
    next: usize,
}

pub struct LruCache<K, V> {
    capacity: usize,
    index: HashMap<K, usize>,
    nodes: Vec<Option<Node<K, V>>>,
    free: Vec<usize>,
    head: usize,
    tail: usize,
}

impl<K: Eq + Hash + Clone, V> LruCache<K, V> {
    pub fn new(capacity: usize) -> Self {
        LruCache {
            capacity,
            index: HashMap::new(),
            nodes: Vec::new(),
            free: Vec::new(),
            head: NIL,
            tail: NIL,
        }
    }

    fn node(&self, i: usize) -> &Node<K, V> {
        self.nodes[i].as_ref().expect("live node")
    }

    fn node_mut(&mut self, i: usize) -> &mut Node<K, V> {
        self.nodes[i].as_mut().expect("live node")
    }

    fn detach(&mut self, i: usize) {
        let (prev, next) = {
            let n = self.node(i);
            (n.prev, n.next)
        };
        if prev != NIL {
            self.node_mut(prev).next = next;
        } else {
            self.head = next;
        }
        if next != NIL {
            self.node_mut(next).prev = prev;
        } else {
            self.tail = prev;
        }
        let n = self.node_mut(i);
        n.prev = NIL;
        n.next = NIL;
    }

    fn attach_front(&mut self, i: usize) {
        let old_head = self.head;
        {
            let n = self.node_mut(i);
            n.prev = NIL;
            n.next = old_head;
        }
        if old_head != NIL {
            self.node_mut(old_head).prev = i;
        } else {
            self.tail = i;
        }
        self.head = i;
    }

    fn touch(&mut self, i: usize) {
        if self.head != i {
            self.detach(i);
            self.attach_front(i);
        }
    }

    pub fn get(&mut self, key: &K) -> Option<&V> {
        let i = *self.index.get(key)?;
        self.touch(i);
        Some(&self.node(i).value)
    }

    pub fn get_mut(&mut self, key: &K) -> Option<&mut V> {
        let i = *self.index.get(key)?;
        self.touch(i);
        Some(&mut self.node_mut(i).value)
    }

    pub fn peek(&self, key: &K) -> Option<&V> {
        let i = *self.index.get(key)?;
        Some(&self.node(i).value)
    }

    pub fn put(&mut self, key: K, value: V) -> Option<(K, V)> {
        if self.capacity == 0 {
            return None;
        }
        if let Some(&i) = self.index.get(&key) {
            self.node_mut(i).value = value;
            self.touch(i);
            return None;
        }
        let mut evicted = None;
        let slot = if self.index.len() >= self.capacity {
            let t = self.tail;
            self.detach(t);
            let old = self.nodes[t].take().expect("tail is live");
            self.index.remove(&old.key);
            evicted = Some((old.key, old.value));
            t
        } else if let Some(s) = self.free.pop() {
            s
        } else {
            self.nodes.push(None);
            self.nodes.len() - 1
        };
        self.nodes[slot] = Some(Node {
            key: key.clone(),
            value,
            prev: NIL,
            next: NIL,
        });
        self.index.insert(key, slot);
        self.attach_front(slot);
        evicted
    }

    pub fn remove(&mut self, key: &K) -> Option<V> {
        let i = self.index.remove(key)?;
        self.detach(i);
        let node = self.nodes[i].take().expect("live node");
        self.free.push(i);
        Some(node.value)
    }

    pub fn len(&self) -> usize {
        self.index.len()
    }

    pub fn is_empty(&self) -> bool {
        self.index.is_empty()
    }

    pub fn contains(&self, key: &K) -> bool {
        self.index.contains_key(key)
    }

    pub fn keys_mru_first(&self) -> Vec<K> {
        let mut keys = Vec::with_capacity(self.len());
        let mut i = self.head;
        while i != NIL {
            let n = self.node(i);
            keys.push(n.key.clone());
            i = n.next;
        }
        keys
    }

    pub fn arena_len(&self) -> usize {
        self.nodes.len()
    }
}
