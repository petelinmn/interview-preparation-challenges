use super::*;
use std::cmp::Ordering;

fn pseudo_random(n: usize, modulo: i64, seed: u64) -> Vec<i64> {
    let mut s = seed;
    (0..n)
        .map(|_| {
            s = s
                .wrapping_mul(6364136223846793005)
                .wrapping_add(1442695040888963407);
            ((s >> 33) as i64) % modulo
        })
        .collect()
}

#[test]
fn merge_sort_matches_std() {
    for (n, m, seed) in [
        (0, 10, 1),
        (1, 10, 2),
        (2, 10, 3),
        (100, 1000, 4),
        (1000, 5, 5),
        (5000, 1_000_000, 6),
    ] {
        let v = pseudo_random(n, m, seed);
        let mut expected = v.clone();
        expected.sort();
        assert_eq!(merge_sort(&v), expected, "n={n}");
    }
}

#[test]
fn merge_sort_does_not_modify_the_input() {
    let v = vec![3, 1, 2];
    let sorted = merge_sort(&v);
    assert_eq!(v, vec![3, 1, 2]);
    assert_eq!(sorted, vec![1, 2, 3]);
}

#[derive(Debug, Clone, PartialEq, Eq)]
struct Rec {
    key: u32,
    id: u32,
}
impl PartialOrd for Rec {
    fn partial_cmp(&self, other: &Self) -> Option<Ordering> {
        Some(self.cmp(other))
    }
}
impl Ord for Rec {
    fn cmp(&self, other: &Self) -> Ordering {
        self.key.cmp(&other.key) // id намеренно не участвует
    }
}

#[test]
fn merge_sort_is_stable() {
    let input: Vec<Rec> = (0..200).map(|id| Rec { key: id % 3, id }).collect();
    let sorted = merge_sort(&input);
    for w in sorted.windows(2) {
        if w[0].key == w[1].key {
            assert!(w[0].id < w[1].id, "нарушена устойчивость: {w:?}");
        } else {
            assert!(w[0].key < w[1].key);
        }
    }
}

#[test]
fn merge_sort_works_for_strings() {
    let v = vec!["pear".to_string(), "apple".to_string(), "fig".to_string()];
    assert_eq!(merge_sort(&v), vec!["apple", "fig", "pear"]);
}

#[test]
fn quick_select_finds_every_rank() {
    let v = pseudo_random(300, 50, 7);
    let mut sorted = v.clone();
    sorted.sort();
    for k in 0..v.len() {
        assert_eq!(quick_select(&v, k), Some(sorted[k]), "k={k}");
    }
    assert_eq!(quick_select(&v, v.len()), None);
    assert_eq!(quick_select::<i64>(&[], 0), None);
}

#[test]
fn quick_select_is_fast_on_sorted_and_constant_inputs() {
    let sorted: Vec<i64> = (0..200_000).collect();
    assert_eq!(quick_select(&sorted, 123_456), Some(123_456));
    let reversed: Vec<i64> = (0..200_000).rev().collect();
    assert_eq!(quick_select(&reversed, 5), Some(5));
    let same = vec![7i64; 200_000];
    assert_eq!(quick_select(&same, 100_000), Some(7));
}

#[test]
fn bounds_on_duplicates_and_edges() {
    let v = [1, 2, 2, 2, 5, 8];
    assert_eq!(lower_bound(&v, &2), 1);
    assert_eq!(upper_bound(&v, &2), 4);
    assert_eq!(lower_bound(&v, &0), 0);
    assert_eq!(upper_bound(&v, &0), 0);
    assert_eq!(lower_bound(&v, &9), 6);
    assert_eq!(upper_bound(&v, &9), 6);
    assert_eq!(lower_bound(&v, &3), 4);
    assert_eq!(upper_bound(&v, &3), 4);
    let empty: [i32; 0] = [];
    assert_eq!(lower_bound(&empty, &1), 0);
    assert_eq!(upper_bound(&empty, &1), 0);
    assert_eq!(upper_bound(&v, &2) - lower_bound(&v, &2), 3);
}

#[test]
fn bounds_match_partition_point() {
    let mut v = pseudo_random(500, 40, 9);
    v.sort();
    for x in -2..45 {
        assert_eq!(lower_bound(&v, &x), v.partition_point(|e| *e < x));
        assert_eq!(upper_bound(&v, &x), v.partition_point(|e| *e <= x));
    }
}

#[test]
fn inversions() {
    assert_eq!(count_inversions(&[]), 0);
    assert_eq!(count_inversions(&[1]), 0);
    assert_eq!(count_inversions(&[1, 2, 3]), 0);
    assert_eq!(count_inversions(&[3, 2, 1]), 3);
    assert_eq!(count_inversions(&[2, 4, 1, 3, 5]), 3);
    assert_eq!(count_inversions(&[2, 2, 2]), 0, "равные — не инверсии");
}

#[test]
fn inversions_match_naive_and_do_not_overflow() {
    let v = pseudo_random(400, 100, 11);
    let mut naive = 0u64;
    for i in 0..v.len() {
        for j in i + 1..v.len() {
            if v[i] > v[j] {
                naive += 1;
            }
        }
    }
    assert_eq!(count_inversions(&v), naive);
    let big: Vec<i64> = (0..100_000).rev().collect();
    assert_eq!(count_inversions(&big), 100_000u64 * 99_999 / 2);
}

#[test]
fn sortedness_by_key() {
    let words = ["a", "bb", "ccc"];
    assert!(is_sorted_by_key(&words, |w| w.len()));
    assert!(!is_sorted_by_key(&words, |w| std::cmp::Reverse(w.len())));
    assert!(is_sorted_by_key(&[] as &[i32], |x| *x));
    assert!(is_sorted_by_key(&[1, 1, 1], |x| *x));
}
