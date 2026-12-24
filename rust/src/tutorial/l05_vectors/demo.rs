//! Примеры к уроку 5. Запуск: `cargo test l05_vectors::demo -- --nocapture`

#[test]
fn demo_vec_basics() {
    let mut v = vec![3, 1, 2];
    v.push(5);
    v.sort();
    assert_eq!(v, [1, 2, 3, 5]);
    assert_eq!(v.len(), 4);
    assert_eq!(v.first(), Some(&1));
    assert_eq!(v.get(10), None);
    let removed = v.remove(0); // сдвигает остальные
    assert_eq!((removed, &v[..]), (1, &[2, 3, 5][..]));
}

#[test]
fn demo_arrays_and_slices() {
    let arr = [0; 4]; // [0, 0, 0, 0]
    assert_eq!(arr.len(), 4);
    let v: Vec<i32> = (1..=5).collect();
    let head = &v[..2];
    let (left, right) = v.split_at(3);
    assert_eq!(head, [1, 2]);
    assert_eq!((left, right), (&[1, 2, 3][..], &[4, 5][..]));
}

#[test]
fn demo_chunks_and_windows() {
    let v = [1, 2, 3, 4, 5];
    let chunks: Vec<&[i32]> = v.chunks(2).collect();
    assert_eq!(chunks, [&[1, 2][..], &[3, 4][..], &[5][..]]);
    let sums: Vec<i32> = v.windows(2).map(|w| w[0] + w[1]).collect();
    assert_eq!(sums, [3, 5, 7, 9]);
}

#[test]
fn demo_retain_dedup_drain() {
    let mut v = vec![1, 1, 2, 2, 2, 3, 1];
    v.dedup(); // только подряд идущие
    assert_eq!(v, [1, 2, 3, 1]);
    v.retain(|&x| x != 2);
    assert_eq!(v, [1, 3, 1]);
    let drained: Vec<i32> = v.drain(..2).collect();
    assert_eq!((drained, v), (vec![1, 3], vec![1]));
}

#[test]
fn demo_binary_search() {
    let v = [10, 20, 30, 40];
    assert_eq!(v.binary_search(&30), Ok(2));
    assert_eq!(v.binary_search(&25), Err(2)); // сюда нужно вставить
    let mut w = v.to_vec();
    w.insert(2, 25);
    assert_eq!(w, [10, 20, 25, 30, 40]);
}

#[test]
fn demo_sort_by() {
    let mut words = vec!["pear", "fig", "banana"];
    words.sort_by_key(|w| w.len());
    assert_eq!(words, ["fig", "pear", "banana"]);
    let mut f = vec![2.5, -1.0, 9.0];
    f.sort_by(|a, b| b.partial_cmp(a).unwrap()); // f64 не Ord
    assert_eq!(f, [9.0, 2.5, -1.0]);
}
