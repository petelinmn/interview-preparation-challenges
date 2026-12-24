//! Примеры к уроку 4. Запуск: `cargo test l04_strings::demo -- --nocapture`

#[test]
fn demo_bytes_vs_chars() {
    let s = "привет";
    println!("len = {}, chars = {}", s.len(), s.chars().count());
    assert_eq!(s.len(), 12);
    assert_eq!(s.chars().count(), 6);
    assert_eq!(&s[0..2], "п"); // граница символа
    assert_eq!(s.chars().nth(2), Some('и'));
    assert!(s.is_char_boundary(2) && !s.is_char_boundary(1));
}

#[test]
fn demo_string_building() {
    let mut s = String::new();
    s.push('a');
    s.push_str("bc");
    s += "d";
    let t = format!("{s}-{}", s.len());
    assert_eq!(t, "abcd-4");

    let joined = ["x", "y", "z"].join(",");
    assert_eq!(joined, "x,y,z");
    let rev: String = "abc".chars().rev().collect();
    assert_eq!(rev, "cba");
}

#[test]
fn demo_parsing() {
    assert_eq!("a=1".split_once('='), Some(("a", "1")));
    assert_eq!(
        "  one  two\tthree ".split_whitespace().collect::<Vec<_>>(),
        ["one", "two", "three"]
    );
    assert_eq!("a,b,,c".split(',').collect::<Vec<_>>(), ["a", "b", "", "c"]);
    assert_eq!("v1.2".strip_prefix("v"), Some("1.2"));
    assert_eq!("l1\nl2\n".lines().count(), 2);
    assert_eq!("  x ".trim(), "x");
}

#[test]
fn demo_char_methods() {
    assert!('я'.is_alphabetic());
    assert!('5'.is_ascii_digit());
    assert_eq!('7'.to_digit(10), Some(7));
    assert_eq!('a'.to_uppercase().next(), Some('A'));
    assert_eq!('ß'.to_uppercase().collect::<String>(), "SS"); // регистр — итератор
    assert_eq!((b'a' + 2) as char, 'c');
    assert_eq!('c' as u8 - b'a', 2);
}

#[test]
fn demo_to_string_variants() {
    let a: String = "lit".to_string();
    let b = String::from("lit");
    let c: String = "lit".into();
    assert!(a == b && b == c);
    let r: &str = &a; // String -> &str
    assert_eq!(r, "lit");
    assert_eq!(42.to_string(), "42");
}
