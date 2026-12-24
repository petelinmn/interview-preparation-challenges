use super::*;

#[test]
fn stores_and_reads() {
    let mut c = LruCache::new(2);
    assert!(c.is_empty());
    assert_eq!(c.put("a", 1), None);
    assert_eq!(c.put("b", 2), None);
    assert_eq!(c.get(&"a"), Some(&1));
    assert_eq!(c.get(&"zzz"), None);
    assert_eq!(c.len(), 2);
    assert!(c.contains(&"b"));
    assert!(!c.contains(&"zzz"));
}

#[test]
fn evicts_the_least_recently_used() {
    let mut c = LruCache::new(2);
    c.put("a", 1);
    c.put("b", 2);
    c.get(&"a");
    assert_eq!(c.put("c", 3), Some(("b", 2)));
    assert!(!c.contains(&"b"));
    assert_eq!(c.keys_mru_first(), vec!["c", "a"]);
}

#[test]
fn update_refreshes_without_evicting() {
    let mut c = LruCache::new(2);
    c.put("a", 1);
    c.put("b", 2);
    assert_eq!(c.put("a", 10), None);
    assert_eq!(c.keys_mru_first(), vec!["a", "b"]);
    assert_eq!(c.peek(&"a"), Some(&10));
    assert_eq!(c.put("c", 3), Some(("b", 2)));
}

#[test]
fn peek_does_not_change_the_order() {
    let mut c = LruCache::new(3);
    c.put(1, "a");
    c.put(2, "b");
    c.put(3, "c");
    assert_eq!(c.peek(&1), Some(&"a"));
    assert_eq!(c.keys_mru_first(), vec![3, 2, 1]);
    assert_eq!(c.put(4, "d"), Some((1, "a")));
}

#[test]
fn get_mut_updates_value_and_order() {
    let mut c = LruCache::new(2);
    c.put("a", 1);
    c.put("b", 2);
    *c.get_mut(&"a").unwrap() += 100;
    assert_eq!(c.peek(&"a"), Some(&101));
    assert_eq!(c.keys_mru_first(), vec!["a", "b"]);
    assert!(c.get_mut(&"zzz").is_none());
}

#[test]
fn zero_capacity_stores_nothing() {
    let mut c = LruCache::new(0);
    assert_eq!(c.put("a", 1), None);
    assert!(c.is_empty());
    assert_eq!(c.get(&"a"), None);
    assert_eq!(c.arena_len(), 0);
}

#[test]
fn capacity_one() {
    let mut c = LruCache::new(1);
    assert_eq!(c.put("a", 1), None);
    assert_eq!(c.put("b", 2), Some(("a", 1)));
    assert_eq!(c.get(&"a"), None);
    assert_eq!(c.get(&"b"), Some(&2));
    assert_eq!(c.keys_mru_first(), vec!["b"]);
}

#[test]
fn remove_works_for_head_tail_and_middle() {
    let mut c = LruCache::new(5);
    for i in 1..=5 {
        c.put(i, i * 10);
    }
    assert_eq!(c.remove(&5), Some(50)); // голова
    assert_eq!(c.remove(&1), Some(10)); // хвост
    assert_eq!(c.remove(&3), Some(30)); // середина
    assert_eq!(c.remove(&3), None);
    assert_eq!(c.keys_mru_first(), vec![4, 2]);
    assert_eq!(c.len(), 2);
    c.put(6, 60);
    c.put(7, 70);
    c.put(8, 80);
    assert_eq!(c.keys_mru_first(), vec![8, 7, 6, 4, 2]);
    assert_eq!(c.remove(&8), Some(80));
    assert_eq!(c.remove(&7), Some(70));
    assert_eq!(c.remove(&6), Some(60));
    assert_eq!(c.remove(&4), Some(40));
    assert_eq!(c.remove(&2), Some(20));
    assert!(c.is_empty());
    assert!(c.keys_mru_first().is_empty());
    c.put(1, 1);
    assert_eq!(c.keys_mru_first(), vec![1]);
}

#[test]
fn slots_are_reused_so_the_arena_never_exceeds_capacity() {
    let mut c = LruCache::new(3);
    for i in 0..1000 {
        c.put(i, i);
        if i % 5 == 0 {
            c.remove(&(i - 1));
        }
        assert!(c.arena_len() <= 3, "арена выросла до {}", c.arena_len());
    }
    assert!(c.len() <= 3);
}

#[test]
fn touching_the_head_is_harmless() {
    let mut c = LruCache::new(2);
    c.put("a", 1);
    c.put("b", 2);
    c.get(&"b");
    c.get(&"b");
    assert_eq!(c.keys_mru_first(), vec!["b", "a"]);
}

#[test]
fn matches_a_naive_model_on_random_operations() {
    let cap = 6;
    let mut cache = LruCache::new(cap);
    let mut model: Vec<(u32, u32)> = Vec::new(); // MRU first
    let mut seed = 2024u64;
    for step in 0..5000u32 {
        seed = seed
            .wrapping_mul(6364136223846793005)
            .wrapping_add(1442695040888963407);
        let key = (seed >> 33) as u32 % 12;
        match (seed >> 20) % 4 {
            0 | 1 => {
                let evicted = cache.put(key, step);
                if let Some(pos) = model.iter().position(|e| e.0 == key) {
                    model.remove(pos);
                    model.insert(0, (key, step));
                    assert_eq!(evicted, None);
                } else {
                    model.insert(0, (key, step));
                    if model.len() > cap {
                        let old = model.pop().unwrap();
                        assert_eq!(evicted, Some(old));
                    } else {
                        assert_eq!(evicted, None);
                    }
                }
            }
            2 => {
                let got = cache.get(&key).copied();
                let want = model.iter().position(|e| e.0 == key).map(|pos| {
                    let e = model.remove(pos);
                    model.insert(0, e);
                    e.1
                });
                assert_eq!(got, want);
            }
            _ => {
                let got = cache.remove(&key);
                let want = model
                    .iter()
                    .position(|e| e.0 == key)
                    .map(|pos| model.remove(pos).1);
                assert_eq!(got, want);
            }
        }
        let keys: Vec<u32> = model.iter().map(|e| e.0).collect();
        assert_eq!(cache.keys_mru_first(), keys, "шаг {step}");
        assert_eq!(cache.len(), model.len());
        assert!(cache.arena_len() <= cap);
    }
}

#[test]
fn large_workload_is_fast() {
    let mut c = LruCache::new(10_000);
    for i in 0..300_000u64 {
        c.put(i % 20_000, i);
        c.get(&(i % 7_919));
    }
    assert_eq!(c.len(), 10_000);
}
