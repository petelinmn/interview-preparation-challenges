use super::*;

#[test]
fn balanced() {
    assert_eq!(check_brackets(""), Ok(()));
    assert_eq!(check_brackets("no brackets"), Ok(()));
    assert_eq!(check_brackets("fn main() { let a = [1, (2)]; }"), Ok(()));
}

#[test]
fn unexpected_closing() {
    assert_eq!(
        check_brackets(")"),
        Err(BracketError::Unexpected { found: ')', pos: 0 })
    );
    assert_eq!(
        check_brackets("(]"),
        Err(BracketError::Unexpected { found: ']', pos: 1 })
    );
    assert_eq!(
        check_brackets("a(b)c)"),
        Err(BracketError::Unexpected { found: ')', pos: 5 })
    );
}

#[test]
fn unclosed_reports_the_outermost() {
    assert_eq!(
        check_brackets("(a[b"),
        Err(BracketError::Unclosed { open: '(', pos: 0 })
    );
    assert_eq!(
        check_brackets("ok {"),
        Err(BracketError::Unclosed { open: '{', pos: 3 })
    );
}

#[test]
fn first_error_wins() {
    assert_eq!(
        check_brackets("(]("),
        Err(BracketError::Unexpected { found: ']', pos: 1 })
    );
}

#[test]
fn strings_are_skipped() {
    assert_eq!(check_brackets(r#"print("(((") "#), Ok(()));
    assert_eq!(check_brackets(r#"f("a\"(") "#), Ok(()));
    assert_eq!(check_brackets(r#"( "]" )"#), Ok(()));
}

#[test]
fn unterminated_string() {
    assert_eq!(
        check_brackets(r#"ab "oops"#),
        Err(BracketError::UnterminatedString { pos: 3 })
    );
    assert_eq!(
        check_brackets(r#""\"#),
        Err(BracketError::UnterminatedString { pos: 0 })
    );
}

#[test]
fn positions_are_in_chars_not_bytes() {
    assert_eq!(
        check_brackets("привет)"),
        Err(BracketError::Unexpected { found: ')', pos: 6 })
    );
    assert_eq!(
        check_brackets("«»("),
        Err(BracketError::Unclosed { open: '(', pos: 2 })
    );
}

#[test]
fn pairs_sorted_by_closing_position() {
    assert_eq!(matching_pairs("(a[b]c)"), Ok(vec![(2, 4), (0, 6)]));
    assert_eq!(matching_pairs("()[]"), Ok(vec![(0, 1), (2, 3)]));
    assert_eq!(
        matching_pairs("("),
        Err(BracketError::Unclosed { open: '(', pos: 0 })
    );
}
