// Решение урока 15.
//
// Разбор:
//  * Bst: каждая рекурсивная функция принимает `&Option<Box<BstNode>>` или
//    `&mut Option<...>`. Для вставки в пустое место просто присваиваем
//    `*slot = Some(Box::new(...))`: Box выделяет узел в куче.
//  * contains: итеративный спуск по ссылкам, без рекурсии.
//  * shared_pair: клон Rc увеличивает счётчик, данные одни.
//  * tree_sum: borrow() даёт `Ref<TreeNode>`, живущий до конца функции;
//    рекурсия берёт только читающие ссылки, паники из-за RefCell нет.
use super::types::*;
use std::cell::RefCell;
use std::rc::Rc;

fn insert_into(slot: &mut Option<Box<BstNode>>, v: i32) -> bool {
    match slot {
        None => {
            *slot = Some(Box::new(BstNode {
                val: v,
                left: None,
                right: None,
            }));
            true
        }
        Some(node) => {
            if v < node.val {
                insert_into(&mut node.left, v)
            } else if v > node.val {
                insert_into(&mut node.right, v)
            } else {
                false
            }
        }
    }
}

fn collect(slot: &Option<Box<BstNode>>, out: &mut Vec<i32>) {
    if let Some(n) = slot {
        collect(&n.left, out);
        out.push(n.val);
        collect(&n.right, out);
    }
}

fn depth(slot: &Option<Box<BstNode>>) -> usize {
    match slot {
        None => 0,
        Some(n) => 1 + depth(&n.left).max(depth(&n.right)),
    }
}

impl Bst {
    pub fn new() -> Self {
        Bst { root: None }
    }

    pub fn insert(&mut self, v: i32) -> bool {
        insert_into(&mut self.root, v)
    }

    pub fn contains(&self, v: i32) -> bool {
        let mut cur = &self.root;
        while let Some(n) = cur {
            if v == n.val {
                return true;
            }
            cur = if v < n.val { &n.left } else { &n.right };
        }
        false
    }

    pub fn in_order(&self) -> Vec<i32> {
        let mut out = Vec::new();
        collect(&self.root, &mut out);
        out
    }

    pub fn height(&self) -> usize {
        depth(&self.root)
    }
}

pub fn shared_pair(initial: i32) -> (Rc<RefCell<i32>>, Rc<RefCell<i32>>) {
    let a = Rc::new(RefCell::new(initial));
    let b = Rc::clone(&a);
    (a, b)
}

pub fn bump(cell: &Rc<RefCell<i32>>) {
    *cell.borrow_mut() += 1;
}

pub fn handle_count(cell: &Rc<RefCell<i32>>) -> usize {
    Rc::strong_count(cell)
}

pub fn new_node(val: i32) -> Rc<RefCell<TreeNode>> {
    Rc::new(RefCell::new(TreeNode {
        val,
        children: Vec::new(),
    }))
}

pub fn add_child(parent: &Rc<RefCell<TreeNode>>, child: &Rc<RefCell<TreeNode>>) {
    parent.borrow_mut().children.push(Rc::clone(child));
}

pub fn tree_sum(node: &Rc<RefCell<TreeNode>>) -> i32 {
    let n = node.borrow();
    n.val + n.children.iter().map(tree_sum).sum::<i32>()
}
