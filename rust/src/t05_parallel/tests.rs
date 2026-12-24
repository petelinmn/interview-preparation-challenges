use super::*;

#[test]
fn sum_matches_sequential_for_any_worker_count() {
    let data: Vec<u64> = (1..=1000).collect();
    let expected: u64 = data.iter().map(|x| x * x).sum();

    for workers in [0, 1, 2, 3, 7, 10, 999, 1000, 5000] {
        assert_eq!(
            parallel_sum_squares(&data, workers),
            expected,
            "workers={workers}"
        );
    }
}

#[test]
fn sum_of_empty_and_tiny_inputs() {
    assert_eq!(parallel_sum_squares(&[], 4), 0);
    assert_eq!(parallel_sum_squares(&[5], 4), 25);
    assert_eq!(parallel_sum_squares(&[1, 2], 8), 5);
}

#[test]
fn sum_borrows_data_without_moving_it() {
    let data = vec![1u64, 2, 3];
    let _ = parallel_sum_squares(&data, 2);
    assert_eq!(data.len(), 3);
}

#[test]
fn shared_counter_counts_all_words() {
    let texts = vec![
        "one two three".to_string(),
        "".to_string(),
        "  spaced   out \n words ".to_string(),
        "single".to_string(),
    ];
    assert_eq!(count_words_shared(texts), 3 + 0 + 3 + 1);
}

#[test]
fn shared_counter_is_exact_under_contention() {
    let texts: Vec<String> = (0..200).map(|_| "a b c d e".to_string()).collect();
    for _ in 0..5 {
        assert_eq!(count_words_shared(texts.clone()), 1000);
    }
    assert_eq!(count_words_shared(Vec::new()), 0);
}

#[test]
fn channel_collects_every_value_sorted() {
    assert_eq!(collect_with_channel(0), Vec::<usize>::new());
    assert_eq!(collect_with_channel(1), vec![0]);
    assert_eq!(collect_with_channel(6), vec![0, 1, 4, 9, 16, 25]);
}

#[test]
fn channel_terminates_for_many_senders() {
    let result = collect_with_channel(200);
    assert_eq!(result.len(), 200);
    assert_eq!(result[199], 199 * 199);
}
