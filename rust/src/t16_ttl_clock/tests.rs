use super::*;
use std::rc::Rc;
use std::time::Duration;

const SEC: Duration = Duration::from_secs(1);

fn cache(
    ttl: Option<Duration>,
    max: usize,
) -> (
    Rc<ManualClock>,
    TtlCache<&'static str, i32, Rc<ManualClock>>,
) {
    let clock = Rc::new(ManualClock::new());
    (clock.clone(), TtlCache::new(clock, ttl, max))
}

#[test]
fn entry_dies_exactly_at_ttl() {
    let (clock, mut c) = cache(Some(10 * SEC), 0);
    c.insert("a", 1);
    clock.advance(9 * SEC);
    assert_eq!(c.get(&"a"), Some(&1));
    clock.advance(SEC);
    assert_eq!(c.get(&"a"), None);
    assert_eq!(c.len(), 0);
}

#[test]
fn entries_without_ttl_live_forever_and_custom_ttl_overrides() {
    let (clock, mut c) = cache(None, 0);
    c.insert("forever", 1);
    c.insert_with_ttl("short", 2, SEC);
    clock.advance(Duration::from_secs(3600));
    assert_eq!(c.get(&"forever"), Some(&1));
    assert_eq!(c.get(&"short"), None);
}

#[test]
fn overwrite_refreshes_lifetime() {
    let (clock, mut c) = cache(Some(10 * SEC), 0);
    c.insert("a", 1);
    clock.advance(8 * SEC);
    c.insert("a", 2);
    clock.advance(8 * SEC);
    assert_eq!(c.get(&"a"), Some(&2));
}

#[test]
fn len_counts_only_live_entries_and_purge_reports_removed() {
    let (clock, mut c) = cache(Some(SEC), 0);
    c.insert("a", 1);
    c.insert("b", 2);
    c.insert_with_ttl("c", 3, Duration::from_secs(100));
    clock.advance(2 * SEC);
    assert_eq!(c.len(), 1);
    assert_eq!(c.purge(), 2);
    assert_eq!(c.purge(), 0);
    assert_eq!(c.len(), 1);
}

#[test]
fn remove_reports_presence() {
    let (_clock, mut c) = cache(None, 0);
    c.insert("a", 1);
    assert!(c.remove(&"a"));
    assert!(!c.remove(&"a"));
    assert_eq!(c.get(&"a"), None);
}

#[test]
fn full_cache_evicts_entry_expiring_soonest() {
    let (_clock, mut c) = cache(None, 2);
    c.insert_with_ttl("a", 1, 5 * SEC);
    c.insert_with_ttl("b", 2, 50 * SEC);
    c.insert_with_ttl("c", 3, 20 * SEC);
    assert_eq!(c.get(&"a"), None);
    assert_eq!(c.get(&"b"), Some(&2));
    assert_eq!(c.get(&"c"), Some(&3));
}

#[test]
fn eviction_prefers_expired_and_keeps_forever_entries_last() {
    let (clock, mut c) = cache(None, 2);
    c.insert_with_ttl("old", 1, SEC);
    c.insert("forever", 2);
    clock.advance(2 * SEC);
    c.insert("new", 3);
    assert_eq!(c.get(&"forever"), Some(&2), "просроченную удаляют первой");
    assert_eq!(c.get(&"new"), Some(&3));

    let (_clock, mut c) = cache(None, 2);
    c.insert("forever", 1);
    c.insert_with_ttl("temp", 2, 100 * SEC);
    c.insert_with_ttl("third", 3, 100 * SEC);
    assert_eq!(c.get(&"forever"), Some(&1), "вечные вытесняются последними");
}

#[test]
fn overwrite_does_not_evict_neighbours() {
    let (_clock, mut c) = cache(None, 2);
    c.insert("a", 1);
    c.insert("b", 2);
    c.insert("a", 10);
    assert_eq!(c.get(&"a"), Some(&10));
    assert_eq!(c.get(&"b"), Some(&2));
}

#[test]
fn works_with_owned_keys_and_values() {
    let clock = Rc::new(ManualClock::new());
    let mut c: TtlCache<String, Vec<u8>, _> = TtlCache::new(clock.clone(), Some(SEC), 0);
    c.insert("k".to_string(), vec![1, 2, 3]);
    assert_eq!(c.get(&"k".to_string()).map(|v| v.len()), Some(3));
    clock.advance(SEC);
    assert!(c.get(&"k".to_string()).is_none());
}
