use super::*;
use std::borrow::Cow;

fn is_borrowed(c: &Cow<str>) -> bool {
    matches!(c, Cow::Borrowed(_))
}

#[test]
fn normalize_spaces_changes_only_when_needed() {
    let clean = normalize_spaces("a b c");
    assert_eq!(clean, "a b c");
    assert!(is_borrowed(&clean));
    assert!(is_borrowed(&normalize_spaces("")));
    assert!(is_borrowed(&normalize_spaces("word")));

    for (input, want) in [
        ("  a  b ", "a b"),
        ("a\t b\n\nc", "a b c"),
        ("   ", ""),
        (" lead", "lead"),
        ("trail ", "trail"),
        ("a\tb", "a b"),
        ("\n", ""),
        ("привет   мир", "привет мир"),
    ] {
        let got = normalize_spaces(input);
        assert_eq!(got, want, "{input:?}");
        assert!(!is_borrowed(&got), "{input:?} должен породить Owned");
    }
}

#[test]
fn escape_html_single_pass() {
    let plain = escape_html("hello world");
    assert!(is_borrowed(&plain));
    assert_eq!(
        escape_html("<a href=\"x\">Tom & 'Jerry'</a>"),
        "&lt;a href=&quot;x&quot;&gt;Tom &amp; &#39;Jerry&#39;&lt;/a&gt;"
    );
    assert_eq!(escape_html("&amp;"), "&amp;amp;");
    assert_eq!(escape_html("привет <b>"), "привет &lt;b&gt;");
    assert!(is_borrowed(&escape_html("")));
}

#[test]
fn ensure_prefix_borrows_when_present() {
    let a = ensure_prefix("https://x.io", "https://");
    assert!(is_borrowed(&a));
    let b = ensure_prefix("x.io", "https://");
    assert_eq!(b, "https://x.io");
    assert!(!is_borrowed(&b));
    assert!(is_borrowed(&ensure_prefix("abc", "")));
}

#[test]
fn ensure_prefix_result_can_outlive_the_prefix() {
    let s = String::from("path");
    let result;
    {
        let prefix = String::from("/");
        result = ensure_prefix(&s, &prefix);
    }
    assert_eq!(result, "/path");
}

#[test]
fn strip_comment_lines_keeps_the_rest() {
    let none = strip_comment_lines("a\nb\n");
    assert!(is_borrowed(&none));
    assert_eq!(
        strip_comment_lines("a\n# note\nb\n  # indented\nc"),
        "a\nb\nc"
    );
    assert_eq!(strip_comment_lines("# only\n"), "");
    assert_eq!(strip_comment_lines("a\n#c\n"), "a\n");
    assert_eq!(
        strip_comment_lines("a #not a comment\n"),
        "a #not a comment\n"
    );
}

#[test]
fn to_snake_case_rules() {
    assert!(is_borrowed(&to_snake_case("already_snake_1")));
    assert!(is_borrowed(&to_snake_case("")));
    for (input, want) in [
        ("HTTPServer", "http_server"),
        ("userId2Name", "user_id2_name"),
        ("CamelCase", "camel_case"),
        ("camelCase", "camel_case"),
        ("ABC", "abc"),
        ("A", "a"),
        ("getHTTPResponseCode", "get_http_response_code"),
        ("Already_Mixed", "already_mixed"),
        ("x2Y", "x2_y"),
    ] {
        assert_eq!(to_snake_case(input), want, "{input}");
    }
}

#[test]
fn cow_can_be_converted_to_owned_string() {
    let c = escape_html("a<b");
    let s: String = c.into_owned();
    assert_eq!(s, "a&lt;b");
}
