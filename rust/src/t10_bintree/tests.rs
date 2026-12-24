use super::*;

fn sample() -> BinaryTree<i32> {
    let mut t = BinaryTree::new();
    for x in [50, 30, 70, 20, 40, 60, 80] {
        assert!(t.insert(x));
    }
    t
}

#[test]
fn insert_contains_len() {
    let mut t = sample();
    assert_eq!(t.len(), 7);
    assert!(t.contains(&60));
    assert!(!t.contains(&65));
    assert!(!t.insert(60));
    assert_eq!(t.len(), 7);
    assert!(BinaryTree::<i32>::new().is_empty());
}

#[test]
fn min_max_height() {
    let t = sample();
    assert_eq!((t.min(), t.max()), (Some(&20), Some(&80)));
    assert_eq!(t.height(), 3);
    let empty = BinaryTree::<i32>::new();
    assert_eq!((empty.min(), empty.max(), empty.height()), (None, None, 0));
}

#[test]
fn traversals() {
    let t = sample();
    let ints = |v: Vec<&i32>| v.into_iter().copied().collect::<Vec<_>>();
    assert_eq!(ints(t.in_order()), vec![20, 30, 40, 50, 60, 70, 80]);
    assert_eq!(ints(t.pre_order()), vec![50, 30, 20, 40, 70, 60, 80]);
    assert_eq!(ints(t.post_order()), vec![20, 40, 30, 60, 80, 70, 50]);
}

#[test]
fn remove_leaf_one_child_two_children() {
    let mut t = sample();
    assert!(t.remove(&20));
    assert!(!t.remove(&20));
    assert!(t.remove(&30));
    assert!(t.remove(&50));
    assert_eq!(t.len(), 4);
    let ints: Vec<i32> = t.in_order().into_iter().copied().collect();
    assert_eq!(ints, vec![40, 60, 70, 80]);
    assert!(!t.contains(&50));
}

#[test]
fn remove_root_when_it_is_the_only_node() {
    let mut t = BinaryTree::new();
    t.insert(1);
    assert!(t.remove(&1));
    assert!(t.is_empty());
    assert!(!t.remove(&1));
}

#[test]
fn remove_keeps_ordering_for_many_random_like_operations() {
    let mut t = BinaryTree::new();
    let mut reference = std::collections::BTreeSet::new();
    let mut x: u64 = 12345;
    for _ in 0..2000 {
        x = x
            .wrapping_mul(6364136223846793005)
            .wrapping_add(1442695040888963407);
        let v = ((x >> 33) % 300) as i32;
        if x % 3 == 0 {
            assert_eq!(t.remove(&v), reference.remove(&v));
        } else {
            assert_eq!(t.insert(v), reference.insert(v));
        }
    }
    let got: Vec<i32> = t.in_order().into_iter().copied().collect();
    assert_eq!(got, reference.iter().copied().collect::<Vec<_>>());
    assert_eq!(t.len(), reference.len());
}

#[test]
fn degenerate_tree_does_not_overflow_a_small_stack() {
    // Маленький стек потока: рекурсивный обход или drop на 20 000 уровнях упадёт.
    let handle = std::thread::Builder::new()
        .stack_size(128 * 1024)
        .spawn(|| {
            let mut t = BinaryTree::new();
            for i in 0..20_000 {
                t.insert(i);
            }
            assert_eq!(t.height(), 20_000);
            assert_eq!(t.in_order().len(), 20_000);
            assert_eq!(t.pre_order().len(), 20_000);
            assert_eq!(t.post_order().len(), 20_000);
            drop(t);
        })
        .unwrap();
    handle.join().unwrap();
}

#[test]
fn works_with_strings() {
    let mut t = BinaryTree::new();
    for w in ["pear", "apple", "mango"] {
        t.insert(w.to_string());
    }
    let words: Vec<&str> = t.in_order().into_iter().map(|s| s.as_str()).collect();
    assert_eq!(words, vec!["apple", "mango", "pear"]);
}
