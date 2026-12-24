use super::*;
use std::collections::BTreeMap;

fn inv() -> Inventory {
    let mut i = Inventory::new();
    i.add("fruit:apple", 10);
    i.add("fruit:pear", 3);
    i.add("tool:hammer", 1);
    i.add("misc", 7);
    i
}

#[test]
fn add_and_get() {
    let mut i = inv();
    assert_eq!(i.get("fruit:apple"), 10);
    i.add("fruit:apple", 5);
    assert_eq!(i.get("fruit:apple"), 15);
    assert_eq!(i.get("nothing"), 0);
    i.add("ghost", 0);
    assert_eq!(i.sku_count(), 4, "нулевой приход не создаёт запись");
}

#[test]
fn add_saturates_instead_of_panicking() {
    let mut i = Inventory::new();
    i.add("x", u32::MAX);
    i.add("x", 10);
    assert_eq!(i.get("x"), u32::MAX);
}

#[test]
fn remove_reports_remaining_and_deletes_empty_entries() {
    let mut i = inv();
    assert_eq!(i.remove("fruit:apple", 4), Ok(6));
    assert_eq!(i.remove("tool:hammer", 1), Ok(0));
    assert_eq!(i.sku_count(), 3);
    assert_eq!(i.get("tool:hammer"), 0);
}

#[test]
fn remove_errors() {
    let mut i = inv();
    assert_eq!(i.remove("nope", 1), Err(InvError::Unknown("nope".into())));
    assert_eq!(
        i.remove("fruit:pear", 5),
        Err(InvError::Insufficient {
            sku: "fruit:pear".into(),
            available: 3,
            requested: 5
        })
    );
    assert_eq!(i.get("fruit:pear"), 3);
    assert_eq!(i.remove("misc", 0), Ok(7));
    assert_eq!(i.remove("nope", 0), Err(InvError::Unknown("nope".into())));
}

#[test]
fn low_stock_is_sorted_by_quantity_then_name() {
    let mut i = inv();
    i.add("b", 3);
    i.add("a", 3);
    assert_eq!(
        i.low_stock(3),
        vec![
            ("tool:hammer".to_string(), 1),
            ("a".to_string(), 3),
            ("b".to_string(), 3),
            ("fruit:pear".to_string(), 3),
        ]
    );
    assert!(i.low_stock(0).is_empty());
}

#[test]
fn totals_by_category() {
    let totals = inv().totals_by_category(':');
    let expected: BTreeMap<String, u64> = [
        ("fruit".to_string(), 13),
        ("tool".to_string(), 1),
        ("other".to_string(), 7),
    ]
    .into_iter()
    .collect();
    assert_eq!(totals, expected);
    assert_eq!(
        totals.keys().collect::<Vec<_>>(),
        vec!["fruit", "other", "tool"],
        "BTreeMap даёт отсортированный порядок"
    );
}

#[test]
fn totals_do_not_overflow_u32() {
    let mut i = Inventory::new();
    i.add("c:a", u32::MAX);
    i.add("c:b", u32::MAX);
    assert_eq!(i.totals_by_category(':')["c"], 2 * u32::MAX as u64);
}

#[test]
fn order_applies_all_lines() {
    let mut i = inv();
    i.apply_order(&[("fruit:apple", 4), ("misc", 7), ("fruit:apple", 1)])
        .unwrap();
    assert_eq!(i.get("fruit:apple"), 5);
    assert_eq!(i.get("misc"), 0);
    assert_eq!(i.sku_count(), 3);
}

#[test]
fn order_is_atomic() {
    let mut i = inv();
    let err = i
        .apply_order(&[("fruit:apple", 2), ("fruit:pear", 99)])
        .unwrap_err();
    assert_eq!(
        err,
        InvError::Insufficient {
            sku: "fruit:pear".into(),
            available: 3,
            requested: 99
        }
    );
    assert_eq!(
        i.get("fruit:apple"),
        10,
        "первая строка не должна примениться"
    );
    assert_eq!(i.get("fruit:pear"), 3);
}

#[test]
fn duplicate_lines_are_summed_before_checking() {
    let mut i = inv();
    let err = i
        .apply_order(&[("fruit:pear", 2), ("fruit:pear", 2)])
        .unwrap_err();
    assert!(matches!(
        err,
        InvError::Insufficient {
            available: 3,
            requested: 4,
            ..
        }
    ));
    assert_eq!(i.get("fruit:pear"), 3);
}

#[test]
fn first_error_follows_order_of_first_appearance() {
    let mut i = inv();
    for _ in 0..20 {
        let err = i
            .apply_order(&[("zzz", 1), ("fruit:pear", 100), ("aaa", 1)])
            .unwrap_err();
        assert_eq!(err, InvError::Unknown("zzz".into()));
    }
}

#[test]
fn errors_display() {
    assert_eq!(InvError::Unknown("x".into()).to_string(), "unknown sku x");
    assert_eq!(
        InvError::Insufficient {
            sku: "x".into(),
            available: 1,
            requested: 2
        }
        .to_string(),
        "not enough x: available 1, requested 2"
    );
}
