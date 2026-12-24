use super::*;

#[test]
fn stores_and_reads() {
    let mut cache = LruCache::new(2);
    assert!(cache.is_empty());
    assert_eq!(cache.put("a", 1), None);
    assert_eq!(cache.put("b", 2), None);

    assert_eq!(cache.get(&"a"), Some(&1));
    assert_eq!(cache.get(&"b"), Some(&2));
    assert_eq!(cache.get(&"zzz"), None);
    assert_eq!(cache.len(), 2);
}

#[test]
fn evicts_the_least_recently_used() {
    let mut cache = LruCache::new(2);
    cache.put("a", 1);
    cache.put("b", 2);

    assert_eq!(cache.put("c", 3), Some(("a", 1)));
    assert!(!cache.contains(&"a"));
    assert!(cache.contains(&"b"));
    assert!(cache.contains(&"c"));
}

#[test]
fn get_refreshes_the_order() {
    let mut cache = LruCache::new(2);
    cache.put("a", 1);
    cache.put("b", 2);
    cache.get(&"a");

    assert_eq!(cache.put("c", 3), Some(("b", 2)));
    assert!(cache.contains(&"a"));
}

#[test]
fn peek_does_not_refresh() {
    let mut cache = LruCache::new(2);
    cache.put("a", 1);
    cache.put("b", 2);
    assert_eq!(cache.peek(&"a"), Some(&1));

    assert_eq!(cache.put("c", 3), Some(("a", 1)));
}

#[test]
fn update_replaces_value_refreshes_and_evicts_nothing() {
    let mut cache = LruCache::new(2);
    cache.put("a", 1);
    cache.put("b", 2);

    assert_eq!(cache.put("a", 10), None);
    assert_eq!(cache.len(), 2);
    assert_eq!(cache.peek(&"a"), Some(&10));
    // "a" теперь свежий, значит вытеснится "b".
    assert_eq!(cache.put("c", 3), Some(("b", 2)));
}

#[test]
fn zero_capacity_stores_nothing() {
    let mut cache = LruCache::new(0);
    assert_eq!(cache.put("a", 1), None);
    assert_eq!(cache.len(), 0);
    assert_eq!(cache.get(&"a"), None);
}

#[test]
fn capacity_one() {
    let mut cache = LruCache::new(1);
    cache.put(1, "x");
    assert_eq!(cache.put(2, "y"), Some((1, "x")));
    assert_eq!(cache.len(), 1);
    assert_eq!(cache.get(&2), Some(&"y"));
}

#[test]
fn long_sequence_keeps_the_most_recent_keys() {
    let mut cache = LruCache::new(3);
    for i in 0..100 {
        cache.put(i, i * 2);
    }

    assert_eq!(cache.len(), 3);
    for i in 97..100 {
        assert_eq!(cache.peek(&i), Some(&(i * 2)));
    }
    assert!(!cache.contains(&96));
}

#[test]
fn works_with_owned_string_keys() {
    let mut cache: LruCache<String, Vec<u8>> = LruCache::new(2);
    cache.put("k1".to_string(), vec![1]);
    cache.put("k2".to_string(), vec![2]);

    let hit = cache.get(&"k1".to_string()).cloned();
    assert_eq!(hit, Some(vec![1]));
}
