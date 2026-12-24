use super::*;

fn iv(s: i64, e: i64) -> Interval {
    Interval::new(s, e)
}

fn ivs(v: &[(i64, i64)]) -> Vec<Interval> {
    v.iter().map(|&(s, e)| iv(s, e)).collect()
}

#[test]
fn merge_overlapping_touching_and_unsorted() {
    assert_eq!(
        merge(ivs(&[(8, 10), (1, 3), (2, 6), (15, 18), (6, 7)])),
        ivs(&[(1, 7), (8, 10), (15, 18)])
    );
    assert_eq!(merge(ivs(&[(1, 3), (3, 5)])), ivs(&[(1, 5)]));
    assert_eq!(merge(ivs(&[(1, 10), (2, 3), (4, 5)])), ivs(&[(1, 10)]));
}

#[test]
fn merge_drops_empty_and_handles_trivial_inputs() {
    assert_eq!(merge(vec![]), vec![]);
    assert_eq!(merge(ivs(&[(5, 5), (7, 3)])), vec![]);
    assert_eq!(
        merge(ivs(&[(1, 2), (4, 4), (5, 6)])),
        ivs(&[(1, 2), (5, 6)])
    );
    assert_eq!(merge(ivs(&[(-5, -1), (-3, 2)])), ivs(&[(-5, 2)]));
}

#[test]
fn insert_into_sorted_list() {
    let base = ivs(&[(1, 3), (6, 9)]);
    assert_eq!(insert(&base, iv(2, 5)), ivs(&[(1, 5), (6, 9)]));
    assert_eq!(insert(&base, iv(4, 5)), ivs(&[(1, 3), (4, 5), (6, 9)]));
    assert_eq!(insert(&base, iv(0, 1)), ivs(&[(0, 3), (6, 9)]));
    assert_eq!(insert(&base, iv(9, 12)), ivs(&[(1, 3), (6, 12)]));
    assert_eq!(insert(&base, iv(-2, 20)), ivs(&[(-2, 20)]));
    assert_eq!(insert(&base, iv(10, 11)), ivs(&[(1, 3), (6, 9), (10, 11)]));
    assert_eq!(insert(&base, iv(-5, -4)), ivs(&[(-5, -4), (1, 3), (6, 9)]));
}

#[test]
fn insert_edge_cases() {
    assert_eq!(insert(&[], iv(1, 2)), ivs(&[(1, 2)]));
    assert_eq!(insert(&ivs(&[(1, 3)]), iv(5, 5)), ivs(&[(1, 3)]));
    let many: Vec<Interval> = (0..1000).map(|i| iv(i * 10, i * 10 + 5)).collect();
    let result = insert(&many, iv(2, 9995));
    assert_eq!(result, ivs(&[(0, 9995)]));
}

#[test]
fn total_covered_counts_overlaps_once() {
    assert_eq!(total_covered(&ivs(&[(1, 5), (3, 8), (10, 12)])), 9);
    assert_eq!(total_covered(&ivs(&[(1, 3), (3, 5)])), 4);
    assert_eq!(total_covered(&[]), 0);
    assert_eq!(total_covered(&ivs(&[(4, 4), (9, 2)])), 0);
}

#[test]
fn free_slots_inside_the_day() {
    let busy = ivs(&[(10, 12), (9, 10), (14, 15), (11, 13)]);
    assert_eq!(
        free_slots(&busy, iv(8, 18)),
        ivs(&[(8, 9), (13, 14), (15, 18)])
    );
}

#[test]
fn free_slots_clips_and_handles_extremes() {
    assert_eq!(free_slots(&[], iv(8, 18)), ivs(&[(8, 18)]));
    assert_eq!(free_slots(&ivs(&[(0, 24)]), iv(8, 18)), vec![]);
    assert_eq!(
        free_slots(&ivs(&[(0, 9), (17, 30)]), iv(8, 18)),
        ivs(&[(9, 17)])
    );
    assert_eq!(free_slots(&ivs(&[(1, 2)]), iv(8, 18)), ivs(&[(8, 18)]));
    assert_eq!(free_slots(&ivs(&[(1, 2)]), iv(5, 5)), vec![]);
}

#[test]
fn max_overlap_is_half_open() {
    assert_eq!(max_overlap(&ivs(&[(0, 30), (5, 10), (15, 20)])), 2);
    assert_eq!(max_overlap(&ivs(&[(1, 3), (3, 5)])), 1);
    assert_eq!(max_overlap(&ivs(&[(1, 4), (2, 5), (3, 6), (5, 7)])), 3);
    assert_eq!(max_overlap(&[]), 0);
    assert_eq!(max_overlap(&ivs(&[(2, 2)])), 0);
    assert_eq!(max_overlap(&ivs(&[(1, 5), (1, 5), (1, 5)])), 3);
}
