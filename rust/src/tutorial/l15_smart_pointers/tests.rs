use super::*;
use std::rc::Rc;

fn bst_of(items: &[i32]) -> Bst {
    let mut t = Bst::new();
    for &x in items {
        t.insert(x);
    }
    t
}

#[test]
fn bst_empty() {
    let t = Bst::new();
    assert!(!t.contains(1));
    assert!(t.in_order().is_empty());
    assert_eq!(t.height(), 0);
}

#[test]
fn bst_insert_reports_duplicates() {
    let mut t = Bst::new();
    assert!(t.insert(5));
    assert!(t.insert(3));
    assert!(!t.insert(5));
    assert!(!t.insert(3));
    assert_eq!(t.in_order(), [3, 5]);
}

#[test]
fn bst_in_order_is_sorted() {
    let t = bst_of(&[5, 2, 8, 1, 9, 3, 7]);
    assert_eq!(t.in_order(), [1, 2, 3, 5, 7, 8, 9]);
}

#[test]
fn bst_contains() {
    let t = bst_of(&[5, 2, 8, 1]);
    for x in [5, 2, 8, 1] {
        assert!(t.contains(x), "{x}");
    }
    for x in [0, 3, 6, 9] {
        assert!(!t.contains(x), "{x}");
    }
}

#[test]
fn bst_height() {
    assert_eq!(bst_of(&[5]).height(), 1);
    assert_eq!(bst_of(&[5, 3, 7]).height(), 2);
    assert_eq!(bst_of(&[1, 2, 3, 4]).height(), 4); // вырожденное «бамбуковое» дерево
}

#[test]
fn bst_handles_deep_tree() {
    let items: Vec<i32> = (0..2000).collect();
    let t = bst_of(&items);
    assert_eq!(t.height(), 2000);
    assert_eq!(t.in_order().len(), 2000);
}

#[test]
fn shared_pair_is_one_cell() {
    let (a, b) = shared_pair(5);
    bump(&a);
    assert_eq!(*b.borrow(), 6);
    bump(&b);
    assert_eq!(*a.borrow(), 7);
    assert!(Rc::ptr_eq(&a, &b));
}

#[test]
fn handle_count_follows_drops() {
    let (a, b) = shared_pair(0);
    assert_eq!(handle_count(&a), 2);
    drop(b);
    assert_eq!(handle_count(&a), 1);
}

#[test]
fn tree_sum_cases() {
    let root = new_node(1);
    let a = new_node(2);
    let b = new_node(3);
    let c = new_node(4);
    add_child(&root, &a);
    add_child(&root, &b);
    add_child(&a, &c);
    assert_eq!(tree_sum(&root), 10);
    assert_eq!(tree_sum(&a), 6);
    assert_eq!(tree_sum(&c), 4);
}

#[test]
fn tree_children_are_shared_not_copied() {
    let root = new_node(1);
    let child = new_node(10);
    add_child(&root, &child);
    child.borrow_mut().val = 100; // меняем снаружи
    assert_eq!(tree_sum(&root), 101); // родитель видит изменение
    assert_eq!(Rc::strong_count(&child), 2);
}
