use std::collections::BTreeMap;

// ============================================================================
// РЕШЕНИЕ задачи 33. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: регистр, веса и топ-K, потокобезопасность, объём данных
// (radix tree / double-array trie), нужны ли нечёткий поиск и юникод-нормализация.
//
// Разбор.
//   - Node владеет детьми: BTreeMap<char, Node> — дети отсортированы, поэтому
//     обход в глубину сразу даёт слова по возрастанию, а Box не нужен (BTreeMap
//     сам хранит значения в куче).
//   - insert: курсор — `&mut Node`; на каждом символе
//     `node = node.children.entry(c).or_default()`. Это переприсваивание &mut
//     проходит borrow checker, потому что старый курсор больше не используется.
//   - contains/starts_with: идём по символам с `?`-подобным ранним выходом.
//   - with_prefix: спуск до узла префикса, затем DFS со стеком символов. При
//     достижении limit обход прекращается — возвращаем bool «продолжать?»
//     вверх по рекурсии.
//   - remove: рекурсия возвращает (удалено, узел_пуст). Родитель, получив
//     «пуст», удаляет ребёнка из своей карты. Узел «пуст», если не терминальный
//     и без детей. Так цепочка c-a-r-t схлопывается до c-a-r при удалении
//     "cart", но "car" (терминальный) остаётся, а при удалении "car" при
//     наличии "cart" ветка сохраняется.
//   - Глубина рекурсии = длине слова, а не числу слов.
//   - len считаем отдельным счётчиком — O(1).
//
// Что обычно спрашивают дальше:
//   - Radix tree (сжатие цепочек), топ-K по частоте (хранить лучшие в узле),
//     расстояние Левенштейна по trie, DAWG.
// ============================================================================

#[derive(Default)]
struct Node {
    children: BTreeMap<char, Node>,
    terminal: bool,
}

pub struct Trie {
    root: Node,
    words: usize,
}

impl Trie {
    pub fn new() -> Self {
        Trie {
            root: Node::default(),
            words: 0,
        }
    }

    pub fn insert(&mut self, word: &str) -> bool {
        let mut node = &mut self.root;
        for c in word.chars() {
            node = node.children.entry(c).or_default();
        }
        if node.terminal {
            return false;
        }
        node.terminal = true;
        self.words += 1;
        true
    }

    fn find(&self, prefix: &str) -> Option<&Node> {
        let mut node = &self.root;
        for c in prefix.chars() {
            node = node.children.get(&c)?;
        }
        Some(node)
    }

    pub fn contains(&self, word: &str) -> bool {
        self.find(word).is_some_and(|n| n.terminal)
    }

    pub fn starts_with(&self, prefix: &str) -> bool {
        match self.find(prefix) {
            Some(n) => n.terminal || !n.children.is_empty(),
            None => false,
        }
    }

    pub fn with_prefix(&self, prefix: &str, limit: usize) -> Vec<String> {
        let mut out = Vec::new();
        let Some(start) = self.find(prefix) else {
            return out;
        };
        let mut buf = prefix.to_string();
        fn walk(node: &Node, buf: &mut String, out: &mut Vec<String>, limit: usize) -> bool {
            if node.terminal {
                out.push(buf.clone());
                if limit > 0 && out.len() >= limit {
                    return false;
                }
            }
            for (&c, child) in &node.children {
                buf.push(c);
                let go_on = walk(child, buf, out, limit);
                buf.pop();
                if !go_on {
                    return false;
                }
            }
            true
        }
        walk(start, &mut buf, &mut out, limit);
        out
    }

    pub fn remove(&mut self, word: &str) -> bool {
        let chars: Vec<char> = word.chars().collect();
        fn rec(node: &mut Node, chars: &[char]) -> (bool, bool) {
            match chars.split_first() {
                None => {
                    if !node.terminal {
                        return (false, false);
                    }
                    node.terminal = false;
                    (true, node.children.is_empty())
                }
                Some((c, rest)) => {
                    let Some(child) = node.children.get_mut(c) else {
                        return (false, false);
                    };
                    let (removed, child_empty) = rec(child, rest);
                    if child_empty {
                        node.children.remove(c);
                    }
                    (
                        removed,
                        removed && !node.terminal && node.children.is_empty(),
                    )
                }
            }
        }
        let (removed, _) = rec(&mut self.root, &chars);
        if removed {
            self.words -= 1;
        }
        removed
    }

    pub fn len(&self) -> usize {
        self.words
    }

    pub fn is_empty(&self) -> bool {
        self.words == 0
    }

    pub fn node_count(&self) -> usize {
        fn count(node: &Node) -> usize {
            1 + node.children.values().map(count).sum::<usize>()
        }
        count(&self.root)
    }
}
