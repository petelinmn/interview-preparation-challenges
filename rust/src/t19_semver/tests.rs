use super::*;
use std::cmp::Ordering;

fn v(s: &str) -> Version {
    s.parse().unwrap_or_else(|e| panic!("{s}: {e:?}"))
}

#[test]
fn parses_and_displays() {
    assert_eq!(v("1.2.3").to_string(), "1.2.3");
    assert_eq!(v("0.0.0").to_string(), "0.0.0");
    assert_eq!(v("1.2.3-alpha.1").to_string(), "1.2.3-alpha.1");
    assert_eq!(v("1.0.0-x-y.7.beta-2").to_string(), "1.0.0-x-y.7.beta-2");
    assert_eq!(v("1.2.3+build.5").to_string(), "1.2.3");
    assert_eq!(v("1.2.3-rc.1+meta").to_string(), "1.2.3-rc.1");
}

#[test]
fn rejects_malformed_input() {
    let cases: &[(&str, ParseError)] = &[
        ("", ParseError::Empty),
        ("1", ParseError::WrongFormat),
        ("1.2", ParseError::WrongFormat),
        ("1.2.3.4", ParseError::WrongFormat),
        ("1.2.3-", ParseError::WrongFormat),
        ("1.2.3-a..b", ParseError::WrongFormat),
        ("a.b.c", ParseError::BadNumber),
        ("1.2.x", ParseError::BadNumber),
        ("1..3", ParseError::BadNumber),
        ("-1.2.3", ParseError::WrongFormat),
        ("1.2.99999999999999999999", ParseError::BadNumber),
        ("01.2.3", ParseError::LeadingZero),
        ("1.02.3", ParseError::LeadingZero),
        ("1.2.3-01", ParseError::LeadingZero),
        ("1.2.3-a_b", ParseError::BadIdentifier),
        ("1.2.3-é", ParseError::BadIdentifier),
    ];
    for (input, expected) in cases {
        assert_eq!(
            &input.parse::<Version>().unwrap_err(),
            expected,
            "{input:?}"
        );
    }
}

#[test]
fn orders_by_numbers_not_strings() {
    assert!(v("1.2.10") > v("1.2.9"));
    assert!(v("1.10.0") > v("1.9.9"));
    assert!(v("2.0.0") > v("1.99.99"));
    assert_eq!(v("1.2.3"), v("1.2.3"));
}

#[test]
fn follows_the_semver_spec_example_chain() {
    let chain = [
        "1.0.0-alpha",
        "1.0.0-alpha.1",
        "1.0.0-alpha.beta",
        "1.0.0-beta",
        "1.0.0-beta.2",
        "1.0.0-beta.11",
        "1.0.0-rc.1",
        "1.0.0",
    ];
    for pair in chain.windows(2) {
        assert!(v(pair[0]) < v(pair[1]), "{} < {}", pair[0], pair[1]);
        assert!(v(pair[1]) > v(pair[0]));
    }
}

#[test]
fn numeric_identifiers_sort_before_alphanumeric() {
    assert!(v("1.0.0-1") < v("1.0.0-a"));
    assert!(v("1.0.0-9") < v("1.0.0-10"));
    assert!(v("1.0.0-a") < v("1.0.0-b"));
    assert!(
        v("1.0.0-A") < v("1.0.0-a"),
        "ASCII: заглавные раньше строчных"
    );
}

#[test]
fn build_metadata_is_ignored_for_equality() {
    assert_eq!(v("1.0.0+a"), v("1.0.0+b"));
    assert_eq!(v("1.0.0+a").cmp(&v("1.0.0")), Ordering::Equal);
}

#[test]
fn sorting_a_list() {
    let mut list: Vec<Version> = ["2.0.0", "1.0.0-rc.1", "1.0.0", "1.0.0-alpha", "0.9.9"]
        .iter()
        .map(|s| v(s))
        .collect();
    list.sort();
    let sorted: Vec<String> = list.iter().map(|x| x.to_string()).collect();
    assert_eq!(
        sorted,
        ["0.9.9", "1.0.0-alpha", "1.0.0-rc.1", "1.0.0", "2.0.0"]
    );
    assert_eq!(list.iter().max().unwrap().to_string(), "2.0.0");
}

#[test]
fn bumps() {
    assert_eq!(v("1.2.3").bump_patch().to_string(), "1.2.4");
    assert_eq!(v("1.2.3").bump_minor().to_string(), "1.3.0");
    assert_eq!(v("1.2.3").bump_major().to_string(), "2.0.0");
    assert_eq!(v("1.2.3-rc.1").bump_patch().to_string(), "1.2.3");
    assert_eq!(v("1.2.3-rc.1").bump_minor().to_string(), "1.3.0");
    assert_eq!(v("1.2.3-rc.1").bump_major().to_string(), "2.0.0");
}

#[test]
fn caret_compatibility() {
    assert!(v("1.5.0").matches_caret(&v("1.2.3")));
    assert!(v("1.2.3").matches_caret(&v("1.2.3")));
    assert!(!v("1.2.2").matches_caret(&v("1.2.3")));
    assert!(!v("2.0.0").matches_caret(&v("1.2.3")));
    assert!(v("0.2.9").matches_caret(&v("0.2.3")));
    assert!(!v("0.3.0").matches_caret(&v("0.2.3")));
    assert!(!v("1.4.0-rc.1").matches_caret(&v("1.2.3")));
    assert!(v("1.4.0-rc.1").matches_caret(&v("1.4.0-alpha")));
}
