use super::*;

#[test]
fn remove_at_cases() {
    let mut v = vec![10, 20, 30];
    assert_eq!(remove_at(&mut v, 1), Some(20));
    assert_eq!(v, [10, 30]);
    assert_eq!(remove_at(&mut v, 2), None);
    assert_eq!(v, [10, 30]);
    let mut e: Vec<i32> = vec![];
    assert_eq!(remove_at(&mut e, 0), None);
}

#[test]
fn chunk_cases() {
    assert_eq!(
        chunk(&[1, 2, 3, 4, 5], 2),
        vec![vec![1, 2], vec![3, 4], vec![5]]
    );
    assert_eq!(chunk(&[1, 2], 5), vec![vec![1, 2]]);
    assert!(chunk(&[1, 2], 0).is_empty());
    assert!(chunk(&[], 3).is_empty());
}

#[test]
fn dedup_consecutive_cases() {
    assert_eq!(dedup_consecutive(&[1, 1, 2, 1, 1]), [1, 2, 1]);
    assert_eq!(dedup_consecutive(&[]), Vec::<i32>::new());
    assert_eq!(dedup_consecutive(&[5, 5, 5]), [5]);
}

#[test]
fn rotate_by_cases() {
    let mut v = [1, 2, 3, 4, 5];
    rotate_by(&mut v, 2);
    assert_eq!(v, [3, 4, 5, 1, 2]);
    rotate_by(&mut v, 7); // 7 % 5 == 2
    assert_eq!(v, [5, 1, 2, 3, 4]);
    rotate_by(&mut v, 0);
    assert_eq!(v, [5, 1, 2, 3, 4]);
    let mut e: [i32; 0] = [];
    rotate_by(&mut e, 3);
}

#[test]
fn filter_even_cases() {
    assert_eq!(filter_even(&[1, 2, 3, 4, -2, -3, 0]), [2, 4, -2, 0]);
    assert!(filter_even(&[1, 3]).is_empty());
    assert!(filter_even(&[]).is_empty());
}

#[test]
fn insert_sorted_cases() {
    let mut v = vec![1, 3, 5];
    insert_sorted(&mut v, 4);
    assert_eq!(v, [1, 3, 4, 5]);
    insert_sorted(&mut v, 0);
    insert_sorted(&mut v, 9);
    assert_eq!(v, [0, 1, 3, 4, 5, 9]);
    let mut e = vec![];
    insert_sorted(&mut e, 7);
    assert_eq!(e, [7]);
}

#[test]
fn insert_sorted_equal_goes_after() {
    // различимы только позицией, поэтому проверяем длину и порядок значений
    let mut v = vec![2, 2];
    insert_sorted(&mut v, 2);
    assert_eq!(v, [2, 2, 2]);
}

#[test]
fn window_sums_cases() {
    assert_eq!(window_sums(&[1, 2, 3, 4], 2), [3, 5, 7]);
    assert_eq!(window_sums(&[1, 2, 3, 4], 4), [10]);
    assert_eq!(window_sums(&[1, 2, 3, 4], 1), [1, 2, 3, 4]);
    assert!(window_sums(&[1, 2], 3).is_empty());
    assert!(window_sums(&[1, 2], 0).is_empty());
}
