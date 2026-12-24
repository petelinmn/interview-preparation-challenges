use super::*;

#[test]
fn wrap_is_greedy() {
    assert_eq!(
        wrap("the quick brown fox jumps over the lazy dog", 10),
        vec!["the quick", "brown fox", "jumps over", "the lazy", "dog"]
    );
    assert_eq!(wrap("a b c d", 3), vec!["a b", "c d"]);
}

#[test]
fn wrap_collapses_whitespace_and_handles_empty() {
    assert_eq!(wrap("  a \n\t b   c ", 20), vec!["a b c"]);
    assert!(wrap("", 10).is_empty());
    assert!(wrap("   \n ", 10).is_empty());
    assert!(wrap("abc", 0).is_empty());
}

#[test]
fn wrap_splits_words_longer_than_width() {
    assert_eq!(wrap("abcdefghij", 4), vec!["abcd", "efgh", "ij"]);
    assert_eq!(wrap("hi abcdefg yo", 5), vec!["hi", "abcde", "fg yo"]);
}

#[test]
fn wrap_counts_characters_not_bytes() {
    assert_eq!(
        wrap("привет мир как дела", 10),
        vec!["привет мир", "как дела"]
    );
    assert_eq!(wrap("яблоко", 4), vec!["ябло", "ко"]);
    let lines = wrap("😀😀😀 😀😀", 4);
    assert_eq!(lines, vec!["😀😀😀", "😀😀"]);
}

#[test]
fn wrap_never_exceeds_the_width() {
    let text = "Lorem ipsum dolor sit amet consectetur adipiscing elit sed do eiusmod \
                tempor incididunt ut labore et dolore magna aliqua supercalifragilistic";
    for width in 1..30 {
        for line in wrap(text, width) {
            assert!(line.chars().count() <= width, "width {width}: {line:?}");
        }
    }
}

#[test]
fn justify_distributes_spaces_left_heavy() {
    assert_eq!(
        justify("This is an example of text justification.", 16),
        vec!["This    is    an", "example  of text", "justification.  "]
    );
}

#[test]
fn justify_single_word_lines_and_last_line() {
    assert_eq!(
        justify("What must be acknowledgment shall be", 16),
        vec!["What   must   be", "acknowledgment  ", "shall be        "]
    );
    assert_eq!(justify("hello", 8), vec!["hello   "]);
}

#[test]
fn justify_every_line_has_exactly_the_width() {
    let text = "one two three four five six seven eight nine ten eleven twelve";
    for width in 6..25 {
        let lines = justify(text, width);
        assert!(!lines.is_empty());
        for line in &lines {
            assert_eq!(line.chars().count(), width, "{line:?}");
        }
    }
    assert!(justify("", 5).is_empty());
    assert!(justify("a", 0).is_empty());
}

#[test]
fn justify_unicode() {
    let lines = justify("привет мир да нет", 12);
    for l in &lines {
        assert_eq!(l.chars().count(), 12);
    }
    assert_eq!(lines[0], "привет   мир");
}

#[test]
fn truncate() {
    assert_eq!(truncate_with_ellipsis("hello", 10), "hello");
    assert_eq!(truncate_with_ellipsis("hello", 5), "hello");
    assert_eq!(truncate_with_ellipsis("hello world", 8), "hello w…");
    assert_eq!(truncate_with_ellipsis("hello", 0), "");
    assert_eq!(truncate_with_ellipsis("hello", 1), "…");
    assert_eq!(truncate_with_ellipsis("", 3), "");
    assert_eq!(truncate_with_ellipsis("привет мир", 7), "привет…");
    assert_eq!(truncate_with_ellipsis("😀😀😀😀", 3), "😀😀…");
}

#[test]
fn center_puts_the_odd_space_on_the_right() {
    assert_eq!(center("ab", 6), "  ab  ");
    assert_eq!(center("ab", 7), "  ab   ");
    assert_eq!(center("abc", 2), "abc");
    assert_eq!(center("", 3), "   ");
    assert_eq!(center("яя", 5), " яя  ");
}
