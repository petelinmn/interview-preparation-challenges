// Решение урока 6.
//
// Разбор:
//  * word_count: entry().or_insert(0) делает один поиск и даёт `&mut usize`.
//  * group_by_len: BTreeMap, чтобы вывод был упорядочен по длине.
//  * unique_in_order: HashSet::insert возвращает true для нового элемента,
//    поэтому он же служит фильтром: `filter(|x| seen.insert(*x))`.
//  * merge_sum: клонируем первый словарь и добавляем второй через entry.
//  * first_repeated: останавливаемся на первом, для кого insert вернул false.
use std::collections::{BTreeMap, BTreeSet, HashMap, HashSet};

pub fn word_count(text: &str) -> HashMap<String, usize> {
    let mut m = HashMap::new();
    for w in text.split_whitespace() {
        *m.entry(w.to_lowercase()).or_insert(0) += 1;
    }
    m
}

pub fn group_by_len(words: &[&str]) -> BTreeMap<usize, Vec<String>> {
    let mut m: BTreeMap<usize, Vec<String>> = BTreeMap::new();
    for w in words {
        m.entry(w.chars().count()).or_default().push(w.to_string());
    }
    m
}

pub fn unique_in_order(v: &[i32]) -> Vec<i32> {
    let mut seen = HashSet::new();
    v.iter().copied().filter(|x| seen.insert(*x)).collect()
}

pub fn sorted_keys(m: &HashMap<String, i32>) -> Vec<String> {
    let mut keys: Vec<String> = m.keys().cloned().collect();
    keys.sort();
    keys
}

pub fn merge_sum(a: &HashMap<String, i32>, b: &HashMap<String, i32>) -> HashMap<String, i32> {
    let mut out = a.clone();
    for (k, v) in b {
        *out.entry(k.clone()).or_insert(0) += v;
    }
    out
}

pub fn intersect(a: &[i32], b: &[i32]) -> BTreeSet<i32> {
    let set_a: HashSet<i32> = a.iter().copied().collect();
    b.iter().copied().filter(|x| set_a.contains(x)).collect()
}

pub fn first_repeated(v: &[i32]) -> Option<i32> {
    let mut seen = HashSet::new();
    v.iter().copied().find(|x| !seen.insert(*x))
}
