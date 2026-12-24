//! Примеры к уроку 15. Запуск: `cargo test l15_smart_pointers::demo -- --nocapture`
use std::cell::{Cell, RefCell};
use std::rc::{Rc, Weak};

#[derive(Debug)]
enum List {
    Cons(i32, Box<List>),
    Nil,
}
use List::{Cons, Nil};

impl List {
    fn sum(&self) -> i32 {
        match self {
            Cons(v, rest) => v + rest.sum(),
            Nil => 0,
        }
    }
}

#[test]
fn demo_box_recursive_type() {
    let list = Cons(1, Box::new(Cons(2, Box::new(Cons(3, Box::new(Nil))))));
    assert_eq!(list.sum(), 6);

    let boxed = Box::new(5);
    assert_eq!(*boxed + 1, 6); // разыменование
}

#[test]
fn demo_rc_shared_ownership() {
    let a = Rc::new(String::from("shared"));
    assert_eq!(Rc::strong_count(&a), 1);
    let b = Rc::clone(&a);
    {
        let _c = Rc::clone(&a);
        assert_eq!(Rc::strong_count(&a), 3);
    }
    assert_eq!(Rc::strong_count(&a), 2); // _c ушёл из области
    assert_eq!(*b, "shared");
    assert!(Rc::ptr_eq(&a, &b)); // это один и тот же объект
}

#[test]
fn demo_rc_refcell_mutation() {
    let shared = Rc::new(RefCell::new(vec![1]));
    let other = Rc::clone(&shared);
    other.borrow_mut().push(2);
    assert_eq!(*shared.borrow(), [1, 2]);

    // правило «один писатель» проверяется в рантайме
    let _r = shared.borrow();
    assert!(shared.try_borrow_mut().is_err()); // borrow_mut() здесь запаниковал бы
}

#[test]
fn demo_cell_for_copy_values() {
    let counter = Cell::new(0);
    counter.set(counter.get() + 1);
    let r = &counter; // изменяем через общую ссылку
    r.set(r.get() + 1);
    assert_eq!(counter.get(), 2);
}

#[derive(Debug)]
struct Node {
    name: String,
    parent: RefCell<Weak<Node>>,
    children: RefCell<Vec<Rc<Node>>>,
}

#[test]
fn demo_weak_parent_link() {
    let leaf = Rc::new(Node {
        name: "leaf".into(),
        parent: RefCell::new(Weak::new()),
        children: RefCell::new(vec![]),
    });
    assert!(leaf.parent.borrow().upgrade().is_none());

    let root = Rc::new(Node {
        name: "root".into(),
        parent: RefCell::new(Weak::new()),
        children: RefCell::new(vec![Rc::clone(&leaf)]),
    });
    *leaf.parent.borrow_mut() = Rc::downgrade(&root); // слабая ссылка: цикла нет
    assert_eq!(leaf.parent.borrow().upgrade().unwrap().name, "root");
    assert_eq!(Rc::strong_count(&root), 1); // Weak не считается
    assert_eq!(Rc::weak_count(&root), 1);
    assert_eq!(root.children.borrow().len(), 1);
}

#[test]
fn demo_drop_order() {
    struct Noisy<'a>(&'a RefCell<Vec<&'static str>>, &'static str);
    impl Drop for Noisy<'_> {
        fn drop(&mut self) {
            self.0.borrow_mut().push(self.1);
        }
    }
    let log = RefCell::new(vec![]);
    {
        let _a = Noisy(&log, "a");
        let _b = Noisy(&log, "b");
    } // уничтожаются в обратном порядке объявления
    assert_eq!(*log.borrow(), ["b", "a"]);
}
