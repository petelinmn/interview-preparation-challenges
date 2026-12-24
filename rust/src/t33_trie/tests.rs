use super::*;

fn trie(words: &[&str]) -> Trie {
    let mut t = Trie::new();
    for w in words {
        t.insert(w);
    }
    t
}

#[test]
fn insert_reports_novelty_and_len_counts_words() {
    let mut t = Trie::new();
    assert!(t.is_empty());
    assert!(t.insert("car"));
    assert!(!t.insert("car"));
    assert!(t.insert("cart"));
    assert!(t.insert("cat"));
    assert_eq!(t.len(), 3);
    assert!(!t.is_empty());
}

#[test]
fn contains_vs_starts_with() {
    let t = trie(&["car", "cart"]);
    assert!(t.contains("car"));
    assert!(t.contains("cart"));
    assert!(!t.contains("ca"));
    assert!(!t.contains("carts"));
    assert!(t.starts_with("ca"));
    assert!(t.starts_with("cart"));
    assert!(!t.starts_with("cb"));
    assert!(!t.starts_with("carts"));
    assert!(t.starts_with(""));
    assert!(!Trie::new().starts_with(""));
}

#[test]
fn empty_string_is_a_valid_word() {
    let mut t = Trie::new();
    assert!(!t.contains(""));
    assert!(t.insert(""));
    assert!(t.contains(""));
    assert_eq!(t.with_prefix("", 0), vec![""]);
    assert!(t.remove(""));
    assert!(!t.contains(""));
    assert!(t.is_empty());
    assert!(!t.remove(""));
}

#[test]
fn with_prefix_is_sorted_and_limited() {
    let t = trie(&["tea", "ten", "to", "tear", "team", "a", "ted"]);
    assert_eq!(
        t.with_prefix("te", 0),
        vec!["tea", "team", "tear", "ted", "ten"]
    );
    assert_eq!(t.with_prefix("te", 2), vec!["tea", "team"]);
    assert_eq!(t.with_prefix("t", 1), vec!["tea"]);
    assert_eq!(t.with_prefix("", 0).len(), 7);
    assert_eq!(t.with_prefix("", 0)[0], "a");
    assert!(t.with_prefix("x", 0).is_empty());
    assert_eq!(t.with_prefix("to", 0), vec!["to"]);
}

#[test]
fn unicode_words() {
    let t = trie(&["я", "яблоко", "яблони", "😀", "😀x"]);
    assert_eq!(t.with_prefix("ябл", 0), vec!["яблоко", "яблони"]);
    assert_eq!(t.with_prefix("😀", 0), vec!["😀", "😀x"]);
    assert!(t.contains("я"));
    assert!(!t.contains("яб"));
    assert_eq!(t.len(), 5);
}

#[test]
fn remove_prunes_dead_branches_but_keeps_prefix_words() {
    let mut t = trie(&["car", "cart"]);
    let before = t.node_count();
    assert!(t.remove("cart"));
    assert!(t.contains("car"));
    assert!(!t.contains("cart"));
    assert_eq!(t.node_count(), before - 1);
    assert!(t.remove("car"));
    assert_eq!(t.node_count(), 1, "остаться должен только корень");
    assert!(t.is_empty());
}

#[test]
fn removing_an_inner_word_keeps_the_longer_ones() {
    let mut t = trie(&["car", "cart", "cat"]);
    let nodes = t.node_count();
    assert!(t.remove("car"));
    assert_eq!(t.node_count(), nodes, "ветка к cart ещё нужна");
    assert!(t.contains("cart"));
    assert!(t.contains("cat"));
    assert_eq!(t.len(), 2);
}

#[test]
fn remove_of_missing_words_is_false_and_harmless() {
    let mut t = trie(&["car"]);
    assert!(!t.remove("ca"));
    assert!(!t.remove("cart"));
    assert!(!t.remove("zzz"));
    assert_eq!(t.len(), 1);
    assert!(t.contains("car"));
}

#[test]
fn very_long_words_work() {
    let word: String = "ab".repeat(500);
    let mut t = Trie::new();
    t.insert(&word);
    assert!(t.contains(&word));
    assert_eq!(t.node_count(), 1001);
    assert!(t.remove(&word));
    assert_eq!(t.node_count(), 1);
}

#[test]
fn many_words_round_trip() {
    let mut t = Trie::new();
    let words: Vec<String> = (0..3000)
        .map(|i| format!("w{:05}", (i * 7919) % 100_000))
        .collect();
    for w in &words {
        t.insert(w);
    }
    let unique: std::collections::BTreeSet<&String> = words.iter().collect();
    assert_eq!(t.len(), unique.len());
    let all = t.with_prefix("", 0);
    assert_eq!(all.len(), unique.len());
    assert!(all.windows(2).all(|w| w[0] < w[1]));
    for w in &words {
        t.remove(w);
    }
    assert_eq!(t.node_count(), 1);
    assert!(t.is_empty());
}
