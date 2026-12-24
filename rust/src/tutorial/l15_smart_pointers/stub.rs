// ============================================================================
// Урок 15. Умные указатели (типы лежат в types.rs)
// ============================================================================
// Проверка:  cargo test l15_smart_pointers
//            cargo test --features solution l15_smart_pointers
use super::types::*;
use std::cell::RefCell;
use std::rc::Rc;

impl Bst {
    pub fn new() -> Self {
        todo!()
    }

    /// Вставить значение. Вернуть `true`, если его не было, и `false` для дубликата.
    /// Подсказка: рекурсивная вспомогательная функция над `&mut Option<Box<BstNode>>`.
    pub fn insert(&mut self, v: i32) -> bool {
        todo!()
    }

    pub fn contains(&self, v: i32) -> bool {
        todo!()
    }

    /// Все значения по возрастанию (симметричный обход: левое, узел, правое).
    pub fn in_order(&self) -> Vec<i32> {
        todo!()
    }

    /// Высота: пустое дерево = 0, один узел = 1.
    pub fn height(&self) -> usize {
        todo!()
    }
}

/// Две ручки на ОДИН и тот же счётчик со значением `initial`.
pub fn shared_pair(initial: i32) -> (Rc<RefCell<i32>>, Rc<RefCell<i32>>) {
    todo!()
}

/// Увеличить значение за ручкой на 1.
pub fn bump(cell: &Rc<RefCell<i32>>) {
    todo!()
}

/// Сколько сейчас ручек (сильных ссылок) указывает на этот счётчик.
pub fn handle_count(cell: &Rc<RefCell<i32>>) -> usize {
    todo!()
}

/// Новый узел без потомков.
pub fn new_node(val: i32) -> Rc<RefCell<TreeNode>> {
    todo!()
}

/// Добавить `child` потомком `parent` (потомок остаётся доступен и снаружи).
pub fn add_child(parent: &Rc<RefCell<TreeNode>>, child: &Rc<RefCell<TreeNode>>) {
    todo!()
}

/// Сумма значений узла и всех его потомков (если узел достижим двумя путями, считается дважды).
pub fn tree_sum(node: &Rc<RefCell<TreeNode>>) -> i32 {
    todo!()
}
