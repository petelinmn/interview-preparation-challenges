//! Примеры к уроку 6. Запуск: `cargo test l06_maps::demo -- --nocapture`
use std::collections::{BTreeMap, BTreeSet, HashMap, HashSet};

#[test]
fn demo_basic_ops() {
    let mut m: HashMap<String, i32> = HashMap::new();
    assert_eq!(m.insert("a".into(), 1), None);
    assert_eq!(m.insert("a".into(), 2), Some(1)); // вернулось старое значение
    assert_eq!(m.get("a"), Some(&2)); // ищем по &str
    assert_eq!(m.get("zzz"), None);
    assert!(m.contains_key("a"));
    assert_eq!(m.remove("a"), Some(2));
    assert!(m.is_empty());
}

#[test]
fn demo_entry_api() {
    let mut counts: HashMap<char, usize> = HashMap::new();
    for c in "hello".chars() {
        *counts.entry(c).or_insert(0) += 1;
    }
    assert_eq!(counts[&'l'], 2);

    let mut groups: HashMap<usize, Vec<&str>> = HashMap::new();
    for w in ["a", "bb", "c", "dd"] {
        groups.entry(w.len()).or_default().push(w);
    }
    assert_eq!(groups[&1], ["a", "c"]);
}

#[test]
fn demo_ordered_output() {
    let m = HashMap::from([("b", 2), ("a", 1), ("c", 3)]);
    let mut keys: Vec<_> = m.keys().copied().collect();
    keys.sort(); // порядок HashMap случаен: сортируем сами
    assert_eq!(keys, ["a", "b", "c"]);

    let bt: BTreeMap<_, _> = m.into_iter().collect(); // или BTreeMap: порядок гарантирован
    assert_eq!(bt.keys().copied().collect::<Vec<_>>(), ["a", "b", "c"]);
    assert_eq!(bt.first_key_value(), Some((&"a", &1)));
}

#[test]
fn demo_iterate_and_modify() {
    let mut m = HashMap::from([("x", 1), ("y", 2), ("z", 3)]);
    for v in m.values_mut() {
        *v *= 10;
    }
    m.retain(|_, v| *v > 10);
    let mut items: Vec<_> = m.into_iter().collect();
    items.sort();
    assert_eq!(items, [("y", 20), ("z", 30)]);
}

#[test]
fn demo_sets() {
    let a: HashSet<i32> = [1, 2, 3].into();
    let b: HashSet<i32> = [2, 3, 4].into();
    let inter: BTreeSet<_> = a.intersection(&b).copied().collect();
    let diff: BTreeSet<_> = a.difference(&b).copied().collect();
    assert_eq!(inter, BTreeSet::from([2, 3]));
    assert_eq!(diff, BTreeSet::from([1]));

    let mut seen = HashSet::new();
    assert!(seen.insert(5)); // новый
    assert!(!seen.insert(5)); // уже был
}

#[test]
fn demo_tuple_keys() {
    let mut grid: HashMap<(i32, i32), char> = HashMap::new();
    grid.insert((0, 1), '#');
    assert_eq!(grid.get(&(0, 1)), Some(&'#'));
    assert_eq!(grid.get(&(1, 1)), None);
}
