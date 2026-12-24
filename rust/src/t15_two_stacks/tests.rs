use super::*;

#[test]
fn min_stack_tracks_minimum_through_pops() {
    let mut s = MinStack::new();
    assert!(s.is_empty());
    assert_eq!(s.min(), None);
    s.push(5);
    s.push(3);
    s.push(7);
    s.push(3);
    s.push(1);
    assert_eq!(s.min(), Some(&1));
    assert_eq!(s.top(), Some(&1));
    assert_eq!(s.pop(), Some(1));
    assert_eq!(s.min(), Some(&3));
    assert_eq!(s.pop(), Some(3));
    assert_eq!(
        s.min(),
        Some(&3),
        "второй экземпляр минимума должен остаться"
    );
    assert_eq!(s.pop(), Some(7));
    assert_eq!(s.pop(), Some(3));
    assert_eq!(s.min(), Some(&5));
    assert_eq!(s.len(), 1);
    assert_eq!(s.pop(), Some(5));
    assert_eq!(s.pop(), None);
    assert_eq!(s.top(), None);
}

#[test]
fn min_stack_works_with_strings() {
    let mut s = MinStack::new();
    s.push("pear".to_string());
    s.push("apple".to_string());
    s.push("zebra".to_string());
    assert_eq!(s.min().map(String::as_str), Some("apple"));
    s.pop();
    s.pop();
    assert_eq!(s.min().map(String::as_str), Some("pear"));
}

#[test]
fn queue_is_fifo_with_interleaved_operations() {
    let mut q = Queue::new();
    assert_eq!(q.pop(), None);
    assert_eq!(q.peek(), None);
    q.push(1);
    q.push(2);
    q.push(3);
    assert_eq!(q.peek(), Some(&1));
    assert_eq!(q.pop(), Some(1));
    q.push(4);
    assert_eq!(q.len(), 3);
    assert_eq!(q.pop(), Some(2));
    assert_eq!(q.pop(), Some(3));
    assert_eq!(q.pop(), Some(4));
    assert!(q.is_empty());
    assert_eq!(q.pop(), None);
}

#[test]
fn queue_handles_many_elements_quickly() {
    let mut q = Queue::new();
    for i in 0..200_000 {
        q.push(i);
    }
    for i in 0..100_000 {
        assert_eq!(q.pop(), Some(i));
        q.push(i + 1_000_000);
    }
    assert_eq!(q.len(), 200_000);
    assert_eq!(q.peek(), Some(&100_000));
}

#[test]
fn queue_holds_non_clone_values() {
    struct NoClone(u8);
    let mut q = Queue::new();
    q.push(NoClone(1));
    q.push(NoClone(2));
    assert_eq!(q.pop().map(|x| x.0), Some(1));
    assert_eq!(q.peek().map(|x| x.0), Some(2));
}

#[test]
fn sliding_max_classic() {
    assert_eq!(
        sliding_max(&[1, 3, -1, -3, 5, 3, 6, 7], 3),
        vec![3, 3, 5, 5, 6, 7]
    );
}

#[test]
fn sliding_max_edge_cases() {
    assert_eq!(sliding_max(&[], 1), Vec::<i32>::new());
    assert_eq!(sliding_max(&[1, 2], 0), Vec::<i32>::new());
    assert_eq!(sliding_max(&[1, 2], 3), Vec::<i32>::new());
    assert_eq!(sliding_max(&[4, 2, 9], 1), vec![4, 2, 9]);
    assert_eq!(sliding_max(&[4, 2, 9], 3), vec![9]);
    assert_eq!(sliding_max(&[5, 5, 5, 5], 2), vec![5, 5, 5]);
    assert_eq!(sliding_max(&[9, 8, 7, 6], 2), vec![9, 8, 7]);
    assert_eq!(sliding_max(&[i32::MIN, i32::MAX], 2), vec![i32::MAX]);
}

#[test]
fn sliding_max_matches_naive_on_large_input() {
    let nums: Vec<i32> = (0..20_000).map(|i| (i * 7919 % 1009) - 500).collect();
    let k = 50;
    let expected: Vec<i32> = nums.windows(k).map(|w| *w.iter().max().unwrap()).collect();
    assert_eq!(sliding_max(&nums, k), expected);
}
