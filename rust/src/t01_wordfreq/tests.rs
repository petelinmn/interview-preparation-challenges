use super::*;

fn pairs(items: &[(&str, usize)]) -> Vec<(String, usize)> {
    items.iter().map(|(w, c)| (w.to_string(), *c)).collect()
}

#[test]
fn basic() {
    assert_eq!(top_words("a b a c b a", 2), pairs(&[("a", 3), ("b", 2)]));
}

#[test]
fn case_insensitive() {
    assert_eq!(top_words("Go go GO gO", 5), pairs(&[("go", 4)]));
}

#[test]
fn punctuation_separates_words() {
    assert_eq!(
        top_words("Hello, world! Hello... world? (hello)", 3),
        pairs(&[("hello", 3), ("world", 2)])
    );
}

#[test]
fn cyrillic() {
    assert_eq!(
        top_words("Привет мир, привет ПРИВЕТ", 2),
        pairs(&[("привет", 3), ("мир", 1)])
    );
}

#[test]
fn digits_are_part_of_words() {
    assert_eq!(
        top_words("http2 http2 v3 v3 v3 2024", 10),
        pairs(&[("v3", 3), ("http2", 2), ("2024", 1)])
    );
}

#[test]
fn ties_are_broken_by_word_every_time() {
    for _ in 0..20 {
        assert_eq!(
            top_words("pear apple mango banana", 3),
            pairs(&[("apple", 1), ("banana", 1), ("mango", 1)])
        );
    }
}

#[test]
fn limits_and_empty() {
    assert_eq!(top_words("a b c", 100).len(), 3);
    assert!(top_words("a b c", 0).is_empty());
    assert!(top_words("   ,,, !!! ", 5).is_empty());
    assert!(top_words("", 5).is_empty());
}

#[test]
fn special_lowercase_rules_are_handled() {
    // 'İ' в нижнем регистре даёт два символа: ключ обязан быть String.
    let result = top_words("İstanbul ISTANBUL", 5);
    assert_eq!(result.len(), 2);
}
