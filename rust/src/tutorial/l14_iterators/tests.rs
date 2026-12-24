use super::*;

#[test]
fn fib_start() {
    let first: Vec<u64> = Fib::new().take(10).collect();
    assert_eq!(first, [0, 1, 1, 2, 3, 5, 8, 13, 21, 34]);
}

#[test]
fn fib_adapters_work() {
    let small: Vec<u64> = Fib::new().take_while(|&x| x < 30).collect();
    assert_eq!(small, [0, 1, 1, 2, 3, 5, 8, 13, 21]);
    let even_sum: u64 = Fib::new()
        .take_while(|&x| x < 100)
        .filter(|x| x % 2 == 0)
        .sum();
    assert_eq!(even_sum, 44); // 0 + 2 + 8 + 34
}

#[test]
fn fib_ends_before_overflow() {
    assert_eq!(Fib::new().count(), 94);
    assert_eq!(Fib::new().last(), Some(12_200_160_415_121_876_738));
    let mut it = Fib::new().skip(93);
    assert!(it.next().is_some());
    assert_eq!(it.next(), None);
    assert_eq!(it.next(), None); // после конца остаётся None
}

#[test]
fn sum_sq_even_cases() {
    assert_eq!(sum_sq_even(&[1, 2, 3, 4]), 20);
    assert_eq!(sum_sq_even(&[1, 3]), 0);
    assert_eq!(sum_sq_even(&[]), 0);
    assert_eq!(sum_sq_even(&[-2]), 4);
}

#[test]
fn word_lengths_cases() {
    assert_eq!(word_lengths("a bb  ccc"), [1, 2, 3]);
    assert_eq!(word_lengths("привет мир"), [6, 3]);
    assert!(word_lengths("  ").is_empty());
}

#[test]
fn top_n_cases() {
    assert_eq!(top_n(&[3, 1, 4, 1, 5, 9, 2, 6], 3), [9, 6, 5]);
    assert_eq!(top_n(&[5, 5, 1], 2), [5, 5]);
    assert_eq!(top_n(&[2, 1], 5), [2, 1]);
    assert!(top_n(&[1, 2], 0).is_empty());
    assert!(top_n(&[], 3).is_empty());
}

#[test]
fn top_n_does_not_modify_input() {
    let v = [3, 1, 2];
    let _ = top_n(&v, 2);
    assert_eq!(v, [3, 1, 2]);
}

#[test]
fn running_totals_cases() {
    assert_eq!(running_totals(&[1, 2, 3]), [1, 3, 6]);
    assert_eq!(running_totals(&[5, -5, 5]), [5, 0, 5]);
    assert!(running_totals(&[]).is_empty());
}

#[test]
fn interleave_cases() {
    assert_eq!(interleave(&[1, 2, 3], &[10, 20]), [1, 10, 2, 20, 3]);
    assert_eq!(interleave(&[1], &[10, 20, 30]), [1, 10, 20, 30]);
    assert_eq!(interleave(&[], &[7, 8]), [7, 8]);
    assert_eq!(interleave(&[1, 2], &[3, 4]), [1, 3, 2, 4]);
    assert!(interleave(&[], &[]).is_empty());
}

#[test]
fn run_length_cases() {
    assert_eq!(run_length(&[1, 1, 2, 2, 2, 1]), [(1, 2), (2, 3), (1, 1)]);
    assert_eq!(run_length(&[7]), [(7, 1)]);
    assert!(run_length(&[]).is_empty());
}

#[test]
fn partition_even_odd_cases() {
    assert_eq!(
        partition_even_odd(&[1, 2, 3, 4, 5]),
        (vec![2, 4], vec![1, 3, 5])
    );
    assert_eq!(partition_even_odd(&[-1, 0]), (vec![0], vec![-1]));
    assert_eq!(partition_even_odd(&[]), (vec![], vec![]));
}
