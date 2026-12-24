use super::*;
use std::collections::{BTreeMap, BTreeSet, HashMap};

fn map(items: &[(&str, i32)]) -> HashMap<String, i32> {
    items.iter().map(|(k, v)| (k.to_string(), *v)).collect()
}

#[test]
fn word_count_cases() {
    let m = word_count("Go go GO rust  Rust\tzig");
    assert_eq!(m.len(), 3);
    assert_eq!(m["go"], 3);
    assert_eq!(m["rust"], 2);
    assert_eq!(m["zig"], 1);
    assert!(word_count("").is_empty());
    assert!(word_count("   ").is_empty());
}

#[test]
fn group_by_len_cases() {
    let g = group_by_len(&["bb", "a", "cc", "дд", "ddd"]);
    let mut want: BTreeMap<usize, Vec<String>> = BTreeMap::new();
    want.insert(1, vec!["a".to_string()]);
    want.insert(
        2,
        vec!["bb".to_string(), "cc".to_string(), "дд".to_string()],
    );
    want.insert(3, vec!["ddd".to_string()]);
    assert_eq!(g, want);
    assert!(group_by_len(&[]).is_empty());
}

#[test]
fn unique_in_order_cases() {
    assert_eq!(unique_in_order(&[3, 1, 3, 2, 1]), [3, 1, 2]);
    assert_eq!(unique_in_order(&[]), Vec::<i32>::new());
    assert_eq!(unique_in_order(&[7, 7, 7]), [7]);
}

#[test]
fn sorted_keys_cases() {
    assert_eq!(
        sorted_keys(&map(&[("b", 1), ("a", 2), ("c", 3)])),
        ["a", "b", "c"]
    );
    assert!(sorted_keys(&HashMap::new()).is_empty());
}

#[test]
fn merge_sum_cases() {
    let a = map(&[("x", 1), ("y", 2)]);
    let b = map(&[("y", 10), ("z", 5)]);
    assert_eq!(merge_sum(&a, &b), map(&[("x", 1), ("y", 12), ("z", 5)]));
    assert_eq!(merge_sum(&a, &HashMap::new()), a);
    assert_eq!(merge_sum(&HashMap::new(), &b), b);
}

#[test]
fn intersect_cases() {
    assert_eq!(
        intersect(&[1, 2, 2, 3], &[3, 2, 2, 9]),
        BTreeSet::from([2, 3])
    );
    assert!(intersect(&[1], &[2]).is_empty());
    assert!(intersect(&[], &[1]).is_empty());
}

#[test]
fn first_repeated_cases() {
    assert_eq!(first_repeated(&[2, 5, 1, 5, 2]), Some(5));
    assert_eq!(first_repeated(&[1, 2, 3]), None);
    assert_eq!(first_repeated(&[]), None);
    assert_eq!(first_repeated(&[4, 4]), Some(4));
}
