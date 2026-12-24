use super::*;

fn kinds(src: &str) -> Vec<(Kind, &str)> {
    Tokenizer::new(src).map(|t| (t.kind, t.text)).collect()
}

#[test]
fn tokenizes_words_numbers_and_symbols() {
    assert_eq!(
        kinds("let x_1 = 3.14 + foo(42);"),
        vec![
            (Kind::Word, "let"),
            (Kind::Word, "x_1"),
            (Kind::Symbol, "="),
            (Kind::Number, "3.14"),
            (Kind::Symbol, "+"),
            (Kind::Word, "foo"),
            (Kind::Symbol, "("),
            (Kind::Number, "42"),
            (Kind::Symbol, ")"),
            (Kind::Symbol, ";"),
        ]
    );
}

#[test]
fn number_edge_cases() {
    assert_eq!(kinds("3."), vec![(Kind::Number, "3"), (Kind::Symbol, ".")]);
    assert_eq!(
        kinds("1.2.3"),
        vec![
            (Kind::Number, "1.2"),
            (Kind::Symbol, "."),
            (Kind::Number, "3")
        ]
    );
    assert_eq!(kinds(".5"), vec![(Kind::Symbol, "."), (Kind::Number, "5")]);
    assert_eq!(kinds("007"), vec![(Kind::Number, "007")]);
}

#[test]
fn unicode_words_and_symbols() {
    assert_eq!(
        kinds("привет, мир! 😀"),
        vec![
            (Kind::Word, "привет"),
            (Kind::Symbol, ","),
            (Kind::Word, "мир"),
            (Kind::Symbol, "!"),
            (Kind::Symbol, "😀"),
        ]
    );
}

#[test]
fn empty_and_whitespace_only_inputs() {
    assert!(kinds("").is_empty());
    assert!(kinds("  \t\n ").is_empty());
}

#[test]
fn positions_are_byte_offsets_into_the_source() {
    let src = "ab  привет 7";
    let tokens: Vec<Token> = Tokenizer::new(src).collect();
    assert_eq!(tokens[0].start, 0);
    assert_eq!(tokens[1].start, 4);
    assert_eq!(tokens[2].start, 4 + "привет".len() + 1);
    for t in &tokens {
        assert_eq!(&src[t.start..t.start + t.text.len()], t.text);
    }
}

#[test]
fn tokens_are_slices_of_the_original_buffer() {
    let src = String::from("alpha beta");
    let base = src.as_ptr() as usize;
    for t in Tokenizer::new(&src) {
        let p = t.text.as_ptr() as usize;
        assert!(
            p >= base && p + t.text.len() <= base + src.len(),
            "копия вместо среза"
        );
        assert_eq!(p - base, t.start);
    }
}

#[test]
fn tokens_outlive_the_tokenizer() {
    let src = String::from("one two three");
    let tokens: Vec<Token> = {
        let tokenizer = Tokenizer::new(&src);
        tokenizer.collect()
    };
    assert_eq!(tokens.len(), 3);
    assert_eq!(tokens[2].text, "three");
}

#[test]
fn longest_common_prefix_by_characters() {
    assert_eq!(longest_common_prefix(&["flower", "flow", "flight"]), "fl");
    assert_eq!(longest_common_prefix(&["dog", "racecar"]), "");
    assert_eq!(longest_common_prefix(&["same"]), "same");
    assert_eq!(longest_common_prefix(&[]), "");
    assert_eq!(longest_common_prefix(&["abc", "abc"]), "abc");
    assert_eq!(longest_common_prefix(&["", "abc"]), "");
    assert_eq!(longest_common_prefix(&["приз", "приём"]), "при");
    assert_eq!(longest_common_prefix(&["яблоко", "ябеда"]), "яб");
    // «й» и «и» — разные символы с общим первым байтом: нельзя резать посреди символа
    assert_eq!(longest_common_prefix(&["й", "и"]), "");
}

#[test]
fn longest_common_prefix_result_outlives_the_slice_of_words() {
    let a = String::from("prefix_one");
    let b = String::from("prefix_two");
    let result;
    {
        let words = vec![a.as_str(), b.as_str()];
        result = longest_common_prefix(&words);
    }
    assert_eq!(result, "prefix_");
}

#[test]
fn longest_line_counts_characters() {
    assert_eq!(longest_line("ab\nabcd\nabc"), Some("abcd"));
    assert_eq!(longest_line("aa\nbb"), Some("aa"));
    assert_eq!(longest_line(""), None);
    assert_eq!(
        longest_line("яя\nabc"),
        Some("abc"),
        "2 символа короче 3, хотя 4 байта > 3"
    );
}

#[test]
fn split_pair_trims_and_splits_at_first_separator() {
    assert_eq!(split_pair("key = value", '='), Some(("key", "value")));
    assert_eq!(split_pair(" a=b=c ", '='), Some(("a", "b=c")));
    assert_eq!(split_pair("nosep", '='), None);
    assert_eq!(split_pair("=x", '='), Some(("", "x")));
    assert_eq!(split_pair("k:v", ':'), Some(("k", "v")));
}

#[test]
fn word_stats() {
    let text = "the cat and the dog and the bird";
    let stats = WordStats::new(text);
    assert_eq!(stats.most_common(), Some(("the", 3)));
    let counts = stats.counts();
    assert_eq!(counts["and"], 2);
    assert_eq!(counts["cat"], 1);
    assert_eq!(counts.len(), 5);
}

#[test]
fn word_stats_tie_break_and_punctuation() {
    let stats = WordStats::new("b a, b; a! c");
    assert_eq!(stats.most_common(), Some(("a", 2)));
    assert_eq!(WordStats::new("").most_common(), None);
    assert_eq!(WordStats::new("... ,,,").most_common(), None);
    assert_eq!(
        WordStats::new("Привет привет Привет").most_common(),
        Some(("Привет", 2))
    );
}

#[test]
fn most_common_result_outlives_the_stats() {
    let text = String::from("x y x");
    let best = {
        let stats = WordStats::new(&text);
        stats.most_common()
    };
    assert_eq!(best, Some(("x", 2)));
}
