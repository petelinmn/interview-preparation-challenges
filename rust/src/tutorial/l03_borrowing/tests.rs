use super::*;

#[test]
fn add_suffix_appends() {
    let mut s = "ab".to_string();
    add_suffix(&mut s, "cd");
    assert_eq!(s, "abcd");
    add_suffix(&mut s, "");
    assert_eq!(s, "abcd");
}

#[test]
fn longest_picks_longer_and_first_on_tie() {
    assert_eq!(longest("ab", "abc"), "abc");
    assert_eq!(longest("abc", "ab"), "abc");
    assert_eq!(longest("xx", "yy"), "xx");
    assert_eq!(longest("", ""), "");
}

#[test]
fn first_word_cases() {
    assert_eq!(first_word("hello world"), "hello");
    assert_eq!(first_word("   padded  text"), "padded");
    assert_eq!(first_word("single"), "single");
    assert_eq!(first_word(""), "");
    assert_eq!(first_word("   "), "");
}

#[test]
fn first_word_is_a_slice_of_the_input() {
    let s = String::from("abc def");
    let w = first_word(&s);
    let start = w.as_ptr() as usize - s.as_ptr() as usize;
    assert_eq!(start, 0, "результат должен быть срезом исходной строки");
}

#[test]
fn swap_ends_cases() {
    let mut v = [1, 2, 3, 4];
    swap_ends(&mut v);
    assert_eq!(v, [4, 2, 3, 1]);

    let mut two = [1, 2];
    swap_ends(&mut two);
    assert_eq!(two, [2, 1]);

    let mut one = [7];
    swap_ends(&mut one);
    assert_eq!(one, [7]);

    let mut empty: [i32; 0] = [];
    swap_ends(&mut empty);
}

#[test]
fn split_pair_cases() {
    assert_eq!(split_pair("key=value", '='), Some(("key", "value")));
    assert_eq!(split_pair("a=b=c", '='), Some(("a", "b=c")));
    assert_eq!(split_pair("=x", '='), Some(("", "x")));
    assert_eq!(split_pair("nothing", '='), None);
}

#[test]
fn increment_all_cases() {
    let mut v = [1, -1, 0];
    increment_all(&mut v);
    assert_eq!(v, [2, 0, 1]);
    let mut empty: [i32; 0] = [];
    increment_all(&mut empty);
}

#[test]
fn largest_cases() {
    assert_eq!(largest(&[3, 9, 2]), Some(&9));
    assert_eq!(largest(&[-5, -2]), Some(&-2));
    assert_eq!(largest(&[]), None);
    let v = [1, 5, 3];
    let r = largest(&v).unwrap();
    assert!(
        std::ptr::eq(r, &v[1]),
        "нужна ссылка внутрь среза, а не копия"
    );
}
