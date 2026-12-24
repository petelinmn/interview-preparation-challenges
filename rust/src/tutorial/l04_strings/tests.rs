use super::*;

#[test]
fn reverse_cases() {
    assert_eq!(reverse("abc"), "cba");
    assert_eq!(reverse(""), "");
    assert_eq!(reverse("привет"), "тевирп");
    assert_eq!(reverse("a😀b"), "b😀a");
}

#[test]
fn initials_cases() {
    assert_eq!(initials("ivan petrovich sidorov"), "IPS");
    assert_eq!(initials("  анна  мария "), "АМ");
    assert_eq!(initials("single"), "S");
    assert_eq!(initials(""), "");
    assert_eq!(initials("   "), "");
}

#[test]
fn palindrome_cases() {
    assert!(is_palindrome("A man, a plan, a canal: Panama"));
    assert!(is_palindrome("Шалаш"));
    assert!(is_palindrome(""));
    assert!(is_palindrome("!!"));
    assert!(!is_palindrome("hello"));
    assert!(!is_palindrome("ab"));
}

#[test]
fn caesar_cases() {
    assert_eq!(caesar("Hello, World!", 3), "Khoor, Zruog!");
    assert_eq!(caesar("xyz", 3), "abc");
    assert_eq!(caesar("abc", 0), "abc");
    assert_eq!(caesar("abc", 26), "abc");
    assert_eq!(caesar("Привет 123", 5), "Привет 123"); // не ASCII-буквы не трогаем
}

#[test]
fn caesar_large_shift_does_not_overflow() {
    assert_eq!(caesar("zZ", 255), caesar("zZ", 255 % 26));
    assert_eq!(caesar("a", 255), "v"); // 255 % 26 = 21
}

#[test]
fn parse_kv_cases() {
    assert_eq!(
        parse_kv("a=1;b=2; c = 3"),
        vec![
            ("a".to_string(), "1".to_string()),
            ("b".to_string(), "2".to_string()),
            ("c".to_string(), "3".to_string())
        ]
    );
    assert_eq!(parse_kv("x=;y"), vec![("x".to_string(), "".to_string())]);
    assert!(parse_kv("").is_empty());
    assert!(parse_kv(";;").is_empty());
    assert_eq!(
        parse_kv("k=a=b"),
        vec![("k".to_string(), "a=b".to_string())]
    );
}

#[test]
fn len_and_chars_cases() {
    assert_eq!(len_and_chars("привет"), (12, 6));
    assert_eq!(len_and_chars("abc"), (3, 3));
    assert_eq!(len_and_chars(""), (0, 0));
    assert_eq!(len_and_chars("😀"), (4, 1));
}
