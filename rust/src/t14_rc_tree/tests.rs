use super::*;
use std::rc::Rc;

fn build() -> (DirRef, DirRef, DirRef) {
    let root = Dir::new("root");
    let a = Dir::add_child(&root, "a");
    let b = Dir::add_child(&a, "b");
    (root, a, b)
}

#[test]
fn structure_and_paths() {
    let (root, a, b) = build();
    assert_eq!(root.path(), "/root");
    assert_eq!(a.path(), "/root/a");
    assert_eq!(b.path(), "/root/a/b");
    assert_eq!(b.parent().unwrap().name(), "a");
    assert!(root.parent().is_none());
    assert_eq!(root.children_names(), vec!["a"]);
}

#[test]
fn duplicate_child_name_returns_existing() {
    let (root, a, _) = build();
    let again = Dir::add_child(&root, "a");
    assert!(Rc::ptr_eq(&a, &again));
    assert_eq!(root.children_names().len(), 1);
}

#[test]
fn children_keep_insertion_order() {
    let root = Dir::new("r");
    for name in ["z", "a", "m"] {
        Dir::add_child(&root, name);
    }
    assert_eq!(root.children_names(), vec!["z", "a", "m"]);
}

#[test]
fn find_relative_paths() {
    let (root, a, b) = build();
    assert!(Rc::ptr_eq(&root.find("a/b").unwrap(), &b));
    assert!(Rc::ptr_eq(&root.find("./a//b/").unwrap(), &b));
    assert!(Rc::ptr_eq(&b.find("..").unwrap(), &a));
    assert!(Rc::ptr_eq(&b.find("../../").unwrap(), &root));
    assert!(root.find("..").is_none());
    assert!(root.find("a/zzz").is_none());
    assert!(Rc::ptr_eq(&a.find("").unwrap(), &a));
}

#[test]
fn count_descendants() {
    let (root, a, _) = build();
    Dir::add_child(&root, "c");
    Dir::add_child(&a, "d");
    assert_eq!(root.count_descendants(), 4);
    assert_eq!(a.count_descendants(), 2);
}

#[test]
fn remove_child_detaches_the_subtree() {
    let (root, a, b) = build();
    assert!(root.remove_child("a"));
    assert!(!root.remove_child("a"));
    assert!(root.children_names().is_empty());
    assert!(a.parent().is_none());
    assert_eq!(a.path(), "/a");
    assert_eq!(b.path(), "/a/b");
}

#[test]
fn no_reference_cycles_parent_is_weak() {
    let (root, a, b) = build();
    assert_eq!(Rc::strong_count(&root), 1);
    assert_eq!(Rc::weak_count(&root), 1);
    assert_eq!(Rc::strong_count(&a), 2);
    assert_eq!(Rc::strong_count(&b), 2);
}

#[test]
fn parent_disappears_when_root_is_dropped() {
    let (root, a, _) = build();
    drop(root);
    assert!(a.parent().is_none());
}

#[test]
fn memory_is_freed_when_everything_is_dropped() {
    let (root, a, b) = build();
    let weak_b = Rc::downgrade(&b);
    drop(b);
    drop(a);
    assert!(weak_b.upgrade().is_some());
    drop(root);
    assert!(weak_b.upgrade().is_none());
}
