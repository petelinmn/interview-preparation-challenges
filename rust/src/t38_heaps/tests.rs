use super::*;

fn naive_median(v: &[f64]) -> f64 {
    let mut s = v.to_vec();
    s.sort_by(|a, b| a.total_cmp(b));
    let n = s.len();
    if n % 2 == 1 {
        s[n / 2]
    } else {
        (s[n / 2 - 1] + s[n / 2]) / 2.0
    }
}

#[test]
fn median_steps() {
    let mut m = RunningMedian::new();
    assert_eq!(m.median(), None);
    for (x, want) in [(5.0, 5.0), (15.0, 10.0), (1.0, 5.0), (3.0, 4.0), (8.0, 5.0)] {
        m.add(x);
        assert_eq!(m.median(), Some(want), "после {x}");
    }
}

#[test]
fn median_ignores_nan_and_handles_infinities_and_duplicates() {
    let mut m = RunningMedian::new();
    m.add(f64::NAN);
    assert_eq!(m.median(), None);
    for _ in 0..4 {
        m.add(2.0);
    }
    m.add(f64::NAN);
    assert_eq!(m.median(), Some(2.0));
    m.add(f64::INFINITY);
    m.add(f64::NEG_INFINITY);
    assert_eq!(m.median(), Some(2.0));
}

#[test]
fn median_matches_naive_on_random_input() {
    let mut m = RunningMedian::new();
    let mut all = Vec::new();
    let mut seed = 5u64;
    for _ in 0..1500 {
        seed = seed
            .wrapping_mul(6364136223846793005)
            .wrapping_add(1442695040888963407);
        let x = ((seed >> 33) % 200) as f64 - 100.0;
        all.push(x);
        m.add(x);
        assert_eq!(m.median(), Some(naive_median(&all)));
    }
}

#[test]
fn median_is_fast() {
    let mut m = RunningMedian::new();
    for i in 0..100_000 {
        m.add((i % 977) as f64);
    }
    assert!(m.median().is_some());
}

#[test]
fn topk_keeps_the_largest_descending() {
    let mut t = TopK::new(3);
    for x in [5, 1, 9, 3, 7, 9, 2, 8] {
        t.add(x);
    }
    assert_eq!(t.into_sorted_desc(), vec![9, 9, 8]);
}

#[test]
fn topk_edge_cases() {
    let mut t = TopK::new(5);
    t.add("b");
    t.add("a");
    assert_eq!(t.into_sorted_desc(), vec!["b", "a"]);
    let mut zero = TopK::new(0);
    zero.add(1);
    assert!(zero.into_sorted_desc().is_empty());
    let empty: TopK<i32> = TopK::new(3);
    assert!(empty.into_sorted_desc().is_empty());
}

#[test]
fn topk_works_with_tuples_and_matches_naive() {
    let mut t = TopK::new(4);
    let mut all = Vec::new();
    let mut seed = 3u64;
    for i in 0..3000u32 {
        seed = seed
            .wrapping_mul(6364136223846793005)
            .wrapping_add(1442695040888963407);
        let item = ((seed >> 40) as u32 % 500, i);
        all.push(item);
        t.add(item);
    }
    all.sort_by(|a, b| b.cmp(a));
    all.truncate(4);
    assert_eq!(t.into_sorted_desc(), all);
}

#[test]
fn window_average() {
    let mut w = WindowAvg::new(3);
    let got: Vec<f64> = [1.0, 2.0, 3.0, 4.0, 5.0]
        .iter()
        .map(|&x| w.add(x))
        .collect();
    assert_eq!(got, vec![1.0, 1.5, 2.0, 3.0, 4.0]);
    let mut one = WindowAvg::new(0);
    one.add(5.0);
    assert_eq!(one.add(7.0), 7.0);
}

#[test]
fn window_average_does_not_drift_after_huge_values() {
    let mut w = WindowAvg::new(4);
    let mut last = 0.0;
    for i in 0..50_000 {
        last = w.add(0.1);
        if i == 20_000 {
            for _ in 0..4 {
                w.add(1e15);
            }
        }
    }
    assert!((last - 0.1).abs() < 1e-9, "накопилась погрешность: {last}");
}

#[test]
fn kth_largest_cases() {
    let v = [3, 2, 1, 5, 6, 4];
    assert_eq!(kth_largest(&v, 1), Some(6));
    assert_eq!(kth_largest(&v, 2), Some(5));
    assert_eq!(kth_largest(&v, 6), Some(1));
    assert_eq!(kth_largest(&v, 7), None);
    assert_eq!(kth_largest(&v, 0), None);
    assert_eq!(kth_largest(&[], 1), None);
    assert_eq!(kth_largest(&[2, 2, 3, 3, 4], 3), Some(3));
    assert_eq!(kth_largest(&[i64::MIN, i64::MAX], 2), Some(i64::MIN));
}

#[test]
fn merging_sorted_lists() {
    assert_eq!(
        merge_sorted(vec![vec![1, 4, 7], vec![2, 5], vec![], vec![0, 9, 10]]),
        vec![0, 1, 2, 4, 5, 7, 9, 10]
    );
    assert_eq!(merge_sorted(vec![]), Vec::<i32>::new());
    assert_eq!(merge_sorted(vec![vec![], vec![]]), Vec::<i32>::new());
    assert_eq!(merge_sorted(vec![vec![1, 1], vec![1]]), vec![1, 1, 1]);
}

#[test]
fn merging_many_lists_matches_sorting() {
    let lists: Vec<Vec<i32>> = (0..50)
        .map(|i| {
            (0..100)
                .map(|j| (j * 7 + i * 3) % 997)
                .map(|x| x as i32)
                .collect::<Vec<_>>()
        })
        .map(|mut l| {
            l.sort();
            l
        })
        .collect();
    let mut expected: Vec<i32> = lists.iter().flatten().copied().collect();
    expected.sort();
    assert_eq!(merge_sorted(lists), expected);
}
