//! Примеры к уроку 14. Запуск: `cargo test l14_iterators::demo -- --nocapture`
use std::collections::HashMap;

#[test]
fn demo_basic_chain() {
    let v = vec![1, 2, 3, 4, 5, 6];
    let result: Vec<i32> = v.iter().filter(|&&x| x % 2 == 0).map(|x| x * x).collect();
    assert_eq!(result, [4, 16, 36]);
    assert_eq!(v.iter().sum::<i32>(), 21);
    assert_eq!(v.iter().max(), Some(&6));
    assert!(v.iter().any(|&x| x > 5));
    assert!(v.iter().all(|&x| x > 0));
    assert_eq!(v.iter().position(|&x| x == 4), Some(3));
}

#[test]
fn demo_lazy() {
    let mut calls = 0;
    let it = (1..=5).map(|x| {
        calls += 1;
        x * 2
    }); // ничего не вычислено
    let first_two: Vec<_> = it.take(2).collect(); // вычислены только два
    assert_eq!(first_two, [2, 4]);
    assert_eq!(calls, 2);
}

#[test]
fn demo_enumerate_zip_chain_rev() {
    let names = ["a", "b", "c"];
    let indexed: Vec<String> = names
        .iter()
        .enumerate()
        .map(|(i, n)| format!("{i}{n}"))
        .collect();
    assert_eq!(indexed, ["0a", "1b", "2c"]);
    let zipped: Vec<(i32, char)> = [1, 2, 3].into_iter().zip("xy".chars()).collect();
    assert_eq!(zipped, [(1, 'x'), (2, 'y')]); // по короткому
    let chained: Vec<i32> = (1..3).chain(7..9).rev().collect();
    assert_eq!(chained, [8, 7, 2, 1]);
    assert_eq!((0..10).step_by(4).collect::<Vec<_>>(), [0, 4, 8]);
}

#[test]
fn demo_fold_scan_flat_map() {
    let sum = (1..=4).fold(0, |acc, x| acc + x);
    assert_eq!(sum, 10);
    let running: Vec<i32> = [1, 2, 3]
        .iter()
        .scan(0, |s, &x| {
            *s += x;
            Some(*s)
        })
        .collect();
    assert_eq!(running, [1, 3, 6]);
    let flat: Vec<char> = ["ab", "c"].iter().flat_map(|s| s.chars()).collect();
    assert_eq!(flat, ['a', 'b', 'c']);
    let nested = vec![vec![1], vec![], vec![2, 3]];
    assert_eq!(nested.into_iter().flatten().collect::<Vec<_>>(), [1, 2, 3]);
}

#[test]
fn demo_collect_targets() {
    let s: String = ['h', 'i'].iter().collect();
    let m: HashMap<&str, usize> = ["aa", "b"].iter().map(|w| (*w, w.len())).collect();
    let opt: Option<Vec<i32>> = ["1", "2"].iter().map(|s| s.parse().ok()).collect();
    let none: Option<Vec<i32>> = ["1", "x"].iter().map(|s| s.parse().ok()).collect();
    assert_eq!(s, "hi");
    assert_eq!(m["aa"], 2);
    assert_eq!(opt, Some(vec![1, 2]));
    assert_eq!(none, None);
    let (evens, odds): (Vec<i32>, Vec<i32>) = (1..=5).partition(|x| x % 2 == 0);
    assert_eq!((evens, odds), (vec![2, 4], vec![1, 3, 5]));
}

struct Countdown(u32);

impl Iterator for Countdown {
    type Item = u32;
    fn next(&mut self) -> Option<u32> {
        if self.0 == 0 {
            None
        } else {
            self.0 -= 1;
            Some(self.0 + 1)
        }
    }
}

#[test]
fn demo_custom_iterator() {
    assert_eq!(Countdown(3).collect::<Vec<_>>(), [3, 2, 1]);
    // все методы Iterator доступны «бесплатно»
    assert_eq!(Countdown(5).filter(|x| x % 2 == 1).sum::<u32>(), 9);
    let mut it = Countdown(2).peekable();
    assert_eq!(it.peek(), Some(&2));
    assert_eq!(it.next(), Some(2));
}

#[test]
fn demo_max_by_key_returns_last_on_ties() {
    let words = ["aa", "bb", "c"];
    assert_eq!(words.iter().max_by_key(|w| w.len()), Some(&"bb")); // последний из равных
    assert_eq!(words.iter().min_by_key(|w| w.len()), Some(&"c"));
    let fl = [2.5, -1.0, 7.25];
    let mx = fl.iter().copied().fold(f64::MIN, f64::max);
    assert_eq!(mx, 7.25);
}
