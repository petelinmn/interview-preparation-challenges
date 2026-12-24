use super::*;

// Образец оформления: группы тестов по функциям, таблица случаев в цикле,
// во всех assert есть контекст (входные данные).

#[test]
fn slugify_basic() {
    let cases = [
        ("Hello, World!", "hello-world"),
        ("  Hello   World  ", "hello-world"),
        ("one", "one"),
        ("a-b_c d", "a-b-c-d"),
        ("Привет, Мир", "привет-мир"),
        ("Rust 2024", "rust-2024"),
    ];
    for (input, want) in cases {
        assert_eq!(slugify(input), want, "вход: {input:?}");
    }
}

#[test]
fn slugify_empty_and_separators_only() {
    for input in ["", " ", "---", "  -!-  ", "..."] {
        assert_eq!(slugify(input), "", "вход: {input:?}");
    }
}

#[test]
fn slugify_never_has_edge_or_double_dashes() {
    for input in ["--a--", "a  -- b", "!!a!!b!!", "x---y"] {
        let s = slugify(input);
        assert!(
            !s.starts_with('-') && !s.ends_with('-'),
            "{input:?} → {s:?}"
        );
        assert!(!s.contains("--"), "{input:?} → {s:?}");
    }
}

#[test]
fn slugify_is_idempotent() {
    for input in ["Hello, World!", "  a  b  ", "Привет-Мир"] {
        let once = slugify(input);
        assert_eq!(slugify(&once), once, "вход: {input:?}");
    }
}

// TODO: допиши свои тесты: например, цифры, смешанный регистр, эмодзи в середине.

#[test]
fn identifier_valid() {
    for s in ["a", "_", "_a1", "abc_DEF9", "A"] {
        assert!(is_valid_identifier(s), "{s:?} должен быть допустимым");
    }
}

#[test]
fn identifier_invalid() {
    for s in ["", "1a", "a-b", "a b", "é", "a.b", "9"] {
        assert!(!is_valid_identifier(s), "{s:?} не должен быть допустимым");
    }
}

#[test]
fn semver_valid() {
    assert_eq!(parse_semver("1.2.3"), Some((1, 2, 3)));
    assert_eq!(parse_semver("0.0.0"), Some((0, 0, 0)));
    assert_eq!(parse_semver("10.20.30"), Some((10, 20, 30)));
    assert_eq!(parse_semver("01.02.03"), Some((1, 2, 3)));
}

#[test]
fn semver_invalid() {
    for s in [
        "",
        "1",
        "1.2",
        "1.2.3.4",
        "1.2.x",
        "1..3",
        "-1.2.3",
        " 1.2.3",
        "1.2.3 ",
        "+1.2.3",
        "1.+2.3",
        "a.b.c",
        "99999999999.1.1",
    ] {
        assert_eq!(parse_semver(s), None, "{s:?} должен быть отвергнут");
    }
}
