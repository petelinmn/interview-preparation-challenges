// ============================================================================
// Урок 6. Словари и множества
// ============================================================================
// Проверка:  cargo test l06_maps
//            cargo test --features solution l06_maps
use std::collections::{BTreeMap, BTreeSet, HashMap};

/// Частота слов: разделитель — пробельные символы, слова приводятся к нижнему регистру.
/// Подсказка: `entry(...).or_insert(0)`.
pub fn word_count(text: &str) -> HashMap<String, usize> {
    todo!()
}

/// Сгруппировать слова по длине в СИМВОЛАХ, порядок слов внутри группы — как во входе.
/// Подсказка: `BTreeMap`, `entry(len).or_default().push(...)`.
pub fn group_by_len(words: &[&str]) -> BTreeMap<usize, Vec<String>> {
    todo!()
}

/// Убрать дубликаты, оставив ПЕРВОЕ вхождение каждого элемента (порядок сохраняется).
/// [3, 1, 3, 2, 1] → [3, 1, 2]. Подсказка: `HashSet::insert` возвращает `bool`.
pub fn unique_in_order(v: &[i32]) -> Vec<i32> {
    todo!()
}

/// Ключи словаря по возрастанию.
pub fn sorted_keys(m: &HashMap<String, i32>) -> Vec<String> {
    todo!()
}

/// Объединить два словаря, значения одинаковых ключей складываются.
pub fn merge_sum(a: &HashMap<String, i32>, b: &HashMap<String, i32>) -> HashMap<String, i32> {
    todo!()
}

/// Общие элементы двух срезов как отсортированное множество без дублей.
pub fn intersect(a: &[i32], b: &[i32]) -> BTreeSet<i32> {
    todo!()
}

/// Первый элемент последовательности, который уже встречался раньше
/// (по порядку просмотра), иначе `None`. [2, 5, 1, 5, 2] → Some(5).
pub fn first_repeated(v: &[i32]) -> Option<i32> {
    todo!()
}
