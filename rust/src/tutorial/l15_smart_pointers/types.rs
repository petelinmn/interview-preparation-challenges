//! Типы урока 15 (общие для заготовки и решения).
use std::cell::RefCell;
use std::rc::Rc;

/// Узел двоичного дерева поиска. Дубликаты не хранятся.
#[derive(Debug)]
pub struct BstNode {
    pub val: i32,
    pub left: Option<Box<BstNode>>,
    pub right: Option<Box<BstNode>>,
}

#[derive(Debug, Default)]
pub struct Bst {
    pub root: Option<Box<BstNode>>,
}

/// Узел произвольного дерева с общими (разделяемыми) потомками.
#[derive(Debug)]
pub struct TreeNode {
    pub val: i32,
    pub children: Vec<Rc<RefCell<TreeNode>>>,
}
