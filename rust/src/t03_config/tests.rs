use super::*;

fn err(line: usize, kind: ConfigErrorKind) -> ConfigError {
    ConfigError { line, kind }
}

#[test]
fn parses_pairs() {
    let config = parse_config("name = demo\nport=8080\n debug =  true  \n").unwrap();

    assert_eq!(config.len(), 3);
    assert_eq!(config["name"], "demo");
    assert_eq!(config["port"], "8080");
    assert_eq!(config["debug"], "true");
}

#[test]
fn skips_comments_and_blank_lines() {
    let text = "# header\n\n   \n  # indented comment\nkey = v\n";

    assert_eq!(parse_config(text).unwrap().len(), 1);
    assert!(parse_config("").unwrap().is_empty());
    assert!(parse_config("# only a comment").unwrap().is_empty());
}

#[test]
fn splits_on_the_first_equals_only() {
    let config = parse_config("url = https://x.io/?a=1&b=2").unwrap();

    assert_eq!(config["url"], "https://x.io/?a=1&b=2");
}

#[test]
fn quoted_values_keep_inner_spaces_and_lose_quotes() {
    let config = parse_config("title = \"  My Service  \"\nempty = \"\"").unwrap();

    assert_eq!(config["title"], "  My Service  ");
    assert_eq!(config["empty"], "");
}

#[test]
fn unterminated_quotes_are_errors() {
    assert_eq!(
        parse_config("a = \"oops"),
        Err(err(1, ConfigErrorKind::UnterminatedQuote))
    );
    assert_eq!(
        parse_config("a = oops\""),
        Err(err(1, ConfigErrorKind::UnterminatedQuote))
    );
    assert_eq!(
        parse_config("a = \""),
        Err(err(1, ConfigErrorKind::UnterminatedQuote))
    );
}

#[test]
fn missing_separator_reports_the_line() {
    assert_eq!(
        parse_config("ok = 1\n\n# c\nbroken line\nlater = 2"),
        Err(err(4, ConfigErrorKind::MissingSeparator))
    );
}

#[test]
fn invalid_keys() {
    for text in ["= 1", "  = 1", "a b = 1", "ключ = 1", "a$ = 1"] {
        assert_eq!(
            parse_config(text),
            Err(err(1, ConfigErrorKind::InvalidKey)),
            "text: {text:?}"
        );
    }
    assert!(parse_config("a.b-c_d9 = 1").is_ok());
}

#[test]
fn duplicate_key_points_to_the_second_occurrence() {
    assert_eq!(
        parse_config("a = 1\nb = 2\n\na = 3"),
        Err(err(4, ConfigErrorKind::DuplicateKey))
    );
}

#[test]
fn first_error_by_line_order_wins() {
    assert_eq!(
        parse_config("good = 1\nno separator\n= bad key"),
        Err(err(2, ConfigErrorKind::MissingSeparator))
    );
}

#[test]
fn keys_come_out_sorted() {
    let config = parse_config("z = 1\na = 2\nm = 3").unwrap();

    assert_eq!(config.keys().collect::<Vec<_>>(), ["a", "m", "z"]);
}

#[test]
fn get_str_borrows_from_the_map() {
    let config = parse_config("name = demo").unwrap();

    let name: &str = get_str(&config, "name").unwrap();

    assert_eq!(name, "demo");
    assert_eq!(get_str(&config, "missing"), None);
    // Ключ может быть временным: результат привязан к карте, а не к ключу.
    let value = {
        let key = String::from("name");
        get_str(&config, &key)
    };
    assert_eq!(value, Some("demo"));
}

#[test]
fn crlf_line_endings_are_fine() {
    let config = parse_config("a = 1\r\nb = 2\r\n").unwrap();

    assert_eq!(config["a"], "1");
    assert_eq!(config["b"], "2");
}
