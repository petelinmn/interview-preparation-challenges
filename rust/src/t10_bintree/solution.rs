// ============================================================================
// РЕШЕНИЕ задачи 10. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: нужна ли балансировка, дубликаты, итератор вместо Vec,
// потокобезопасность.
//
// Разбор.
//   - Дерево в Rust — Option<Box<Node>>: узел владеет детьми, указателей на
//     родителя нет (иначе нужны Rc/Weak). Это делает владение очевидным.
//   - Итеративная вставка: курсор `cur: &mut Option<Box<Node>>` спускается,
//     пока не найдёт пустое место; присваиваем `*cur = Some(...)`. Идиома
//     `while let Some(node) = cur` с переприсваиванием курсора проходит borrow
//     checker благодаря NLL.
//   - Рекурсия по вырожденному дереву (отсортированный вход) — это связный
//     список глубиной n, и обход/drop по рекурсии падает на ~100 тыс. уровней.
//     Поэтому in_order, height и Drop сделаны итеративно (стек/очередь Vec).
//   - Удаление: лист — просто None; один потомок — заменяем узел потомком;
//     два — берём минимальный узел правого поддерева, переносим его значение
//     (вырезая этот узел) и оставляем структуру.
//   - Сложность: средняя O(log n), худшая O(n) без балансировки.
//
// Что обычно спрашивают дальше:
//   - AVL / красно-чёрное / B-дерево (почему BTreeMap быстрее из-за кэша).
//   - Как реализовать Iterator (in-order) без Vec.
// ============================================================================

use std::cmp::Ordering;

pub struct BinaryTree<T: Ord> {
    root: Option<Box<Node<T>>>,
    len: usize,
}

struct Node<T> {
    value: T,
    left: Option<Box<Node<T>>>,
    right: Option<Box<Node<T>>>,
}

impl<T: Ord> BinaryTree<T> {
    pub fn new() -> Self {
        BinaryTree { root: None, len: 0 }
    }

    pub fn insert(&mut self, value: T) -> bool {
        let mut cur = &mut self.root;
        while let Some(node) = cur {
            match value.cmp(&node.value) {
                Ordering::Less => cur = &mut node.left,
                Ordering::Greater => cur = &mut node.right,
                Ordering::Equal => return false,
            }
        }
        *cur = Some(Box::new(Node {
            value,
            left: None,
            right: None,
        }));
        self.len += 1;
        true
    }

    pub fn contains(&self, value: &T) -> bool {
        let mut cur = &self.root;
        while let Some(node) = cur {
            match value.cmp(&node.value) {
                Ordering::Less => cur = &node.left,
                Ordering::Greater => cur = &node.right,
                Ordering::Equal => return true,
            }
        }
        false
    }

    pub fn len(&self) -> usize {
        self.len
    }

    pub fn is_empty(&self) -> bool {
        self.len == 0
    }

    pub fn min(&self) -> Option<&T> {
        let mut node = self.root.as_deref()?;
        while let Some(left) = node.left.as_deref() {
            node = left;
        }
        Some(&node.value)
    }

    pub fn max(&self) -> Option<&T> {
        let mut node = self.root.as_deref()?;
        while let Some(right) = node.right.as_deref() {
            node = right;
        }
        Some(&node.value)
    }

    pub fn height(&self) -> usize {
        let mut level: Vec<&Node<T>> = self.root.as_deref().into_iter().collect();
        let mut height = 0;
        while !level.is_empty() {
            height += 1;
            let mut next = Vec::new();
            for node in level {
                next.extend(node.left.as_deref());
                next.extend(node.right.as_deref());
            }
            level = next;
        }
        height
    }

    pub fn in_order(&self) -> Vec<&T> {
        let mut result = Vec::with_capacity(self.len);
        let mut stack: Vec<&Node<T>> = Vec::new();
        let mut cur = self.root.as_deref();
        while cur.is_some() || !stack.is_empty() {
            while let Some(node) = cur {
                stack.push(node);
                cur = node.left.as_deref();
            }
            let node = stack.pop().unwrap();
            result.push(&node.value);
            cur = node.right.as_deref();
        }
        result
    }

    pub fn pre_order(&self) -> Vec<&T> {
        let mut result = Vec::with_capacity(self.len);
        let mut stack: Vec<&Node<T>> = self.root.as_deref().into_iter().collect();
        while let Some(node) = stack.pop() {
            result.push(&node.value);
            stack.extend(node.right.as_deref());
            stack.extend(node.left.as_deref());
        }
        result
    }

    pub fn post_order(&self) -> Vec<&T> {
        let mut result = Vec::with_capacity(self.len);
        let mut stack: Vec<&Node<T>> = self.root.as_deref().into_iter().collect();
        while let Some(node) = stack.pop() {
            result.push(&node.value);
            stack.extend(node.left.as_deref());
            stack.extend(node.right.as_deref());
        }
        result.reverse();
        result
    }

    pub fn remove(&mut self, value: &T) -> bool {
        let removed = Self::remove_node(&mut self.root, value);
        if removed {
            self.len -= 1;
        }
        removed
    }

    fn remove_node(slot: &mut Option<Box<Node<T>>>, value: &T) -> bool {
        let Some(node) = slot else { return false };
        match value.cmp(&node.value) {
            Ordering::Less => Self::remove_node(&mut node.left, value),
            Ordering::Greater => Self::remove_node(&mut node.right, value),
            Ordering::Equal => {
                let mut taken = slot.take().unwrap();
                *slot = match (taken.left.take(), taken.right.take()) {
                    (None, None) => None,
                    (Some(child), None) | (None, Some(child)) => Some(child),
                    (Some(left), Some(right)) => {
                        let mut right = Some(right);
                        let min_value = Self::pop_min(&mut right);
                        Some(Box::new(Node {
                            value: min_value,
                            left: Some(left),
                            right,
                        }))
                    }
                };
                true
            }
        }
    }

    fn pop_min(slot: &mut Option<Box<Node<T>>>) -> T {
        let mut cur = slot;
        while cur.as_ref().unwrap().left.is_some() {
            cur = &mut cur.as_mut().unwrap().left;
        }
        let node = cur.take().unwrap();
        let Node { value, right, .. } = *node;
        *cur = right;
        value
    }
}

impl<T: Ord> Default for BinaryTree<T> {
    fn default() -> Self {
        BinaryTree::new()
    }
}

impl<T: Ord> Drop for BinaryTree<T> {
    fn drop(&mut self) {
        let mut stack: Vec<Box<Node<T>>> = self.root.take().into_iter().collect();
        while let Some(mut node) = stack.pop() {
            stack.extend(node.left.take());
            stack.extend(node.right.take());
        }
    }
}
