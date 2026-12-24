use super::*;

#[test]
fn take_and_len_returns_both() {
    assert_eq!(take_and_len("héllo".to_string()), ("héllo".to_string(), 6));
    assert_eq!(take_and_len(String::new()), (String::new(), 0));
}

#[test]
fn append_owned_concats() {
    assert_eq!(append_owned("ab".to_string(), "cd"), "abcd");
    assert_eq!(append_owned(String::new(), "x"), "x");
    assert_eq!(append_owned("x".to_string(), ""), "x");
}

#[test]
fn drain_all_empties_source() {
    let mut v = vec!["a".to_string(), "b".to_string()];
    let got = drain_all(&mut v);
    assert_eq!(got, ["a", "b"]);
    assert!(v.is_empty());
}

#[test]
fn drain_all_on_empty() {
    let mut v: Vec<String> = Vec::new();
    assert!(drain_all(&mut v).is_empty());
}

#[test]
fn first_or_default_cases() {
    assert_eq!(first_or_default(vec!["x".into(), "y".into()]), "x");
    assert_eq!(first_or_default(vec![]), "");
}

#[test]
fn duplicate_is_independent() {
    let src = [1, 2, 3];
    let mut copy = duplicate(&src);
    copy[0] = 99;
    assert_eq!(src, [1, 2, 3]);
    assert_eq!(copy, [99, 2, 3]);
    assert!(duplicate(&[]).is_empty());
}

#[test]
fn replace_name_returns_old() {
    let mut s = "old".to_string();
    let prev = replace_name(&mut s, "new".to_string());
    assert_eq!(prev, "old");
    assert_eq!(s, "new");
}
