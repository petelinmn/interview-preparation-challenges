use super::*;

#[test]
fn fib_sequence() {
    let first: Vec<u64> = Fib::new().take(10).collect();
    assert_eq!(first, vec![0, 1, 1, 2, 3, 5, 8, 13, 21, 34]);
}

#[test]
fn fib_ends_on_overflow_instead_of_panicking() {
    let all: Vec<u64> = Fib::new().collect();
    assert_eq!(all.len(), 94);
    assert_eq!(all.last(), Some(&12200160415121876738));
}

#[test]
fn fib_composes_with_adapters() {
    let even_sum: u64 = Fib::new()
        .take_while(|&x| x < 4_000_000)
        .filter(|x| x % 2 == 0)
        .sum();
    assert_eq!(even_sum, 4_613_732);
}

#[test]
fn primes_are_lazy_and_correct() {
    assert_eq!(
        primes().take(10).collect::<Vec<_>>(),
        vec![2, 3, 5, 7, 11, 13, 17, 19, 23, 29]
    );
    assert_eq!(primes().nth(99), Some(541));
}

#[test]
fn pairwise() {
    assert_eq!(
        [1, 2, 3, 4].iter().pairwise().collect::<Vec<_>>(),
        vec![(&1, &2), (&2, &3), (&3, &4)]
    );
    assert_eq!(
        vec![1, 2].into_iter().pairwise().collect::<Vec<_>>(),
        vec![(1, 2)]
    );
    assert_eq!(vec![1].into_iter().pairwise().count(), 0);
    assert_eq!(Vec::<i32>::new().into_iter().pairwise().count(), 0);
    let diffs: Vec<i32> = [1, 4, 9, 16]
        .iter()
        .pairwise()
        .map(|(a, b)| b - a)
        .collect();
    assert_eq!(diffs, vec![3, 5, 7]);
}

#[test]
fn run_lengths_encoding() {
    let chars: Vec<char> = "aaabcc".chars().collect();
    assert_eq!(run_lengths(&chars), vec![('a', 3), ('b', 1), ('c', 2)]);
    assert_eq!(run_lengths::<i32>(&[]), vec![]);
    assert_eq!(run_lengths(&[1, 1, 2, 1]), vec![(1, 2), (2, 1), (1, 1)]);
}

#[test]
fn top_n_keeps_the_largest_in_descending_order() {
    assert_eq!(top_n(vec![5, 1, 9, 3, 7], 3), vec![9, 7, 5]);
    assert_eq!(top_n(vec![1, 2], 5), vec![2, 1]);
    assert_eq!(top_n(vec![1, 2], 0), Vec::<i32>::new());
    assert_eq!(top_n(vec![3, 3, 3], 2), vec![3, 3]);
}

#[test]
fn top_n_works_on_an_infinite_prefix_without_collecting() {
    let result = top_n((0..1_000_000u64).map(|x| (x * 7919) % 1_000_003), 3);
    assert_eq!(result.len(), 3);
    assert!(result[0] >= result[1] && result[1] >= result[2]);
}

#[test]
fn interleave() {
    assert_eq!(
        super::interleave(vec![1, 3, 5], vec![2, 4, 6]),
        vec![1, 2, 3, 4, 5, 6]
    );
    assert_eq!(super::interleave(vec![1], vec![2, 3, 4]), vec![1, 2, 3, 4]);
    assert_eq!(super::interleave(vec![1, 2, 3], vec![]), vec![1, 2, 3]);
    assert_eq!(super::interleave::<i32>(vec![], vec![]), vec![]);
    let strings = super::interleave(vec!["a".to_string()], vec!["b".to_string()]);
    assert_eq!(strings, vec!["a", "b"]);
}
