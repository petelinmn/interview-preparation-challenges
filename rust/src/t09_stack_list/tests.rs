use super::*;

#[test]
fn push_pop_peek() {
    let mut s = Stack::new();
    assert!(s.is_empty());
    assert_eq!(s.pop(), None);
    assert_eq!(s.peek(), None);
    s.push(1);
    s.push(2);
    s.push(3);
    assert_eq!(s.len(), 3);
    assert_eq!(s.peek(), Some(&3));
    assert_eq!(s.pop(), Some(3));
    assert_eq!(s.pop(), Some(2));
    assert_eq!(s.len(), 1);
    assert_eq!(s.pop(), Some(1));
    assert!(s.is_empty());
    assert_eq!(s.len(), 0);
}

#[test]
fn peek_mut_changes_the_top() {
    let mut s = Stack::new();
    s.push(String::from("a"));
    s.peek_mut().unwrap().push('!');
    assert_eq!(s.pop().as_deref(), Some("a!"));
    assert!(Stack::<i32>::new().peek_mut().is_none());
}

#[test]
fn reverse_in_place() {
    let mut s: Stack<i32> = (1..=4).collect();
    assert_eq!(format!("{s:?}"), "[4, 3, 2, 1]");
    s.reverse();
    assert_eq!(format!("{s:?}"), "[1, 2, 3, 4]");
    assert_eq!(s.len(), 4);
    let mut empty: Stack<i32> = Stack::new();
    empty.reverse();
    assert!(empty.is_empty());
}

#[test]
fn iterators() {
    let mut s: Stack<i32> = vec![1, 2, 3].into_iter().collect();
    assert_eq!(s.iter().copied().collect::<Vec<_>>(), vec![3, 2, 1]);
    for x in s.iter_mut() {
        *x *= 10;
    }
    assert_eq!(s.iter().copied().collect::<Vec<_>>(), vec![30, 20, 10]);
    assert_eq!(s.into_iter().collect::<Vec<_>>(), vec![30, 20, 10]);
}

#[test]
fn works_with_non_copy_values_without_cloning() {
    struct NoClone(u32);
    let mut s = Stack::new();
    s.push(NoClone(1));
    s.push(NoClone(2));
    s.reverse();
    assert_eq!(s.pop().map(|n| n.0), Some(1));
}

#[test]
fn drops_every_element_exactly_once() {
    use std::rc::Rc;
    let marker = Rc::new(());
    {
        let mut s = Stack::new();
        for _ in 0..10 {
            s.push(Rc::clone(&marker));
        }
        s.pop();
        assert_eq!(Rc::strong_count(&marker), 10);
    }
    assert_eq!(Rc::strong_count(&marker), 1);
}

#[test]
fn long_list_drop_does_not_overflow_the_stack() {
    let mut s = Stack::new();
    for i in 0..1_000_000u32 {
        s.push(i);
    }
    assert_eq!(s.len(), 1_000_000);
    drop(s);
}

#[test]
fn debug_of_empty() {
    assert_eq!(format!("{:?}", Stack::<i32>::new()), "[]");
}
