// ============================================================================
// Задача 10: двоичное дерево поиска на Option<Box<Node>>
// ============================================================================
//
// Контекст. Упорядоченное множество чисел без внешних библиотек.
//
// Требования (BinaryTree<T: Ord>):
//   1. new(), insert(value) -> bool (false, если значение уже есть — дубликаты
//      не хранятся), contains(&value), len(), is_empty().
//   2. min() / max() -> Option<&T>.
//   3. height() -> usize: пустое дерево 0, один узел 1.
//   4. in_order() -> Vec<&T> по возрастанию; pre_order(), post_order() —
//      обходы в глубину. Рекурсию можно использовать, но in_order реализуй
//      ИТЕРАТИВНО (со стеком) — дерево может быть вырожденным (20_000 элементов
//      по возрастанию -> глубина 20_000: рекурсия переполнит стек).
//      Для вырожденного дерева высотой 20_000 вызов height() тоже не должен
//      падать: считай итеративно (обход по уровням).
//   5. remove(&value) -> bool: удаление с тремя случаями (лист, один потомок,
//      два потомка — замена наименьшим из правого поддерева).
//   6. Drop для вырожденного дерева не должен переполнять стек.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Балансировка — AVL/красно-чёрное?
//      Почему BTreeSet в std лучше? Дубликаты?)
//   - Как получить &mut на ссылку на узел, чтобы вставить в нужное место
//      (идиома `let mut cur = &mut self.root; while let Some(node) = cur`)?
//   - Почему рекурсивный drop и рекурсивный обход — риск?
//
// Проверка:  cargo test t10_bintree
//            cargo test --features solution t10_bintree   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Node { value, left: Option<Box<Node>>, right: Option<Box<Node>> }.
//   2. Вставка итеративно: cur = &mut node.left / &mut node.right.
//   3. Для remove удобно рекурсивная функция remove_node(Option<Box<Node>>, &T).
// ============================================================================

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
        todo!()
    }
    pub fn insert(&mut self, value: T) -> bool {
        todo!()
    }
    pub fn contains(&self, value: &T) -> bool {
        todo!()
    }
    pub fn len(&self) -> usize {
        todo!()
    }
    pub fn is_empty(&self) -> bool {
        todo!()
    }
    pub fn min(&self) -> Option<&T> {
        todo!()
    }
    pub fn max(&self) -> Option<&T> {
        todo!()
    }
    pub fn height(&self) -> usize {
        todo!()
    }
    pub fn in_order(&self) -> Vec<&T> {
        todo!()
    }
    pub fn pre_order(&self) -> Vec<&T> {
        todo!()
    }
    pub fn post_order(&self) -> Vec<&T> {
        todo!()
    }
    pub fn remove(&mut self, value: &T) -> bool {
        todo!()
    }
}

impl<T: Ord> Default for BinaryTree<T> {
    fn default() -> Self {
        BinaryTree::new()
    }
}

impl<T: Ord> Drop for BinaryTree<T> {
    fn drop(&mut self) {
        todo!()
    }
}
