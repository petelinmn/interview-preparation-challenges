use super::*;

#[test]
fn tokenizer_splits_words() {
    let mut t = Tokenizer::new("  hello   wörld x ");
    assert_eq!(t.next_token(), Some("hello"));
    assert_eq!(t.next_token(), Some("wörld"));
    assert_eq!(t.next_token(), Some("x"));
    assert_eq!(t.next_token(), None);
    assert_eq!(t.next_token(), None); // повторные вызовы безопасны
}

#[test]
fn tokenizer_empty_and_blank() {
    assert_eq!(Tokenizer::new("").next_token(), None);
    assert_eq!(Tokenizer::new(" \t\n ").next_token(), None);
}

#[test]
fn tokens_outlive_the_tokenizer() {
    let text = String::from("one two three");
    let tokens: Vec<&str> = {
        let mut t = Tokenizer::new(&text);
        let mut out = Vec::new();
        while let Some(tok) = t.next_token() {
            out.push(tok);
        }
        out
    }; // токенизатор уничтожен, а токены живы: ссылаются на text
    assert_eq!(tokens, ["one", "two", "three"]);
}

#[test]
fn longest_line_cases() {
    assert_eq!(longest_line("a\nbbb\ncc"), "bbb");
    assert_eq!(longest_line("aa\nbb\ncc"), "aa"); // первая из равных
    assert_eq!(longest_line(""), "");
    assert_eq!(longest_line("single"), "single");
}

#[test]
fn pick_result_may_outlive_b() {
    let a = String::from("keep");
    let res;
    {
        let b = String::from("temporary");
        res = pick(&a, &b);
    }
    assert_eq!(res, "keep");
}

#[test]
fn split_first_word_cases() {
    assert_eq!(
        split_first_word("  hello   big world"),
        ("hello", "big world")
    );
    assert_eq!(split_first_word("one"), ("one", ""));
    assert_eq!(split_first_word(""), ("", ""));
    assert_eq!(split_first_word("   "), ("", ""));
    assert_eq!(split_first_word("a b"), ("a", "b"));
}

#[test]
fn words_containing_result_outlives_needle() {
    let text = String::from("cat concat dog catalog");
    let found;
    {
        let needle = String::from("cat");
        found = words_containing(&text, &needle);
    }
    assert_eq!(found, ["cat", "concat", "catalog"]);
    assert!(words_containing(&text, "zzz").is_empty());
}

#[test]
fn status_names() {
    assert_eq!(status_name(200), "OK");
    assert_eq!(status_name(404), "Not Found");
    assert_eq!(status_name(500), "Internal Server Error");
    assert_eq!(status_name(418), "Unknown");
}
