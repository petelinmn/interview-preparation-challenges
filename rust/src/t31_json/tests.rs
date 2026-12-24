use super::*;
use std::collections::BTreeMap;

fn ok(s: &str) -> Json {
    parse(s).unwrap_or_else(|e| panic!("{s:?}: {e}"))
}

fn err_pos(s: &str) -> usize {
    parse(s).expect_err(s).pos
}

#[test]
fn literals_and_whitespace() {
    assert_eq!(ok("null"), Json::Null);
    assert_eq!(ok(" \t\r\n true \n"), Json::Bool(true));
    assert_eq!(ok("false"), Json::Bool(false));
    assert!(parse("nul").is_err());
    assert!(parse("True").is_err());
    assert!(parse("").is_err());
    assert!(parse("   ").is_err());
}

#[test]
fn numbers_follow_the_json_grammar() {
    for (s, n) in [
        ("0", 0.0),
        ("-0", -0.0),
        ("12", 12.0),
        ("-3.5", -3.5),
        ("1e3", 1000.0),
        ("1E+2", 100.0),
        ("2.5e-2", 0.025),
        ("0.5", 0.5),
        ("123456789012", 123456789012.0),
    ] {
        assert_eq!(ok(s), Json::Number(n), "{s}");
    }
    for bad in [
        "01", "-", "+1", ".5", "5.", "1e", "1e+", "--1", "0x10", "inf", "NaN", "1.2.3", "-.5",
    ] {
        assert!(parse(bad).is_err(), "{bad:?} должен быть ошибкой");
    }
}

#[test]
fn strings_and_escapes() {
    assert_eq!(ok(r#""abc""#), Json::String("abc".into()));
    assert_eq!(ok(r#""a\"b\\c\/d""#), Json::String("a\"b\\c/d".into()));
    assert_eq!(
        ok(r#""\b\f\n\r\t""#),
        Json::String("\u{8}\u{c}\n\r\t".into())
    );
    assert_eq!(ok(r#""\u0041\u00e9""#), Json::String("Aé".into()));
    assert_eq!(ok(r#""\uD83D\uDE00""#), Json::String("😀".into()));
    assert_eq!(ok("\"привет 😀\""), Json::String("привет 😀".into()));
}

#[test]
fn bad_strings() {
    for bad in [
        r#""abc"#,
        r#""\x""#,
        r#""\u12""#,
        r#""\uZZZZ""#,
        r#""\uD83D""#,
        r#""\uD83Dx""#,
        r#""\uDE00""#,
        r#""\uD83D\u0041""#,
        "\"line\nbreak\"",
        "\"tab\there\"",
    ] {
        assert!(parse(bad).is_err(), "{bad:?}");
    }
}

#[test]
fn arrays_and_objects() {
    assert_eq!(ok("[]"), Json::Array(vec![]));
    assert_eq!(ok("{}"), Json::Object(BTreeMap::new()));
    let v = ok(r#" {"a": [1, 2, {"b": null}], "c": "x" , "d":true} "#);
    assert_eq!(v.get("a").and_then(|a| a.at(1)), Some(&Json::Number(2.0)));
    assert_eq!(
        v.get("a").and_then(|a| a.at(2)).and_then(|o| o.get("b")),
        Some(&Json::Null)
    );
    assert_eq!(v.get("c"), Some(&Json::String("x".into())));
    assert_eq!(v.get("missing"), None);
    assert_eq!(v.at(0), None, "at только для массивов");
    assert_eq!(ok("[1]").get("a"), None, "get только для объектов");
}

#[test]
fn duplicate_keys_keep_the_last_value() {
    assert_eq!(ok(r#"{"a":1,"a":2}"#).get("a"), Some(&Json::Number(2.0)));
}

#[test]
fn structural_errors() {
    for bad in [
        "[1,]",
        "[,1]",
        "[1 2]",
        "{\"a\":1,}",
        "{\"a\"}",
        "{\"a\" 1}",
        "{a:1}",
        "{1:2}",
        "[",
        "{",
        "]",
        "[1]]",
        "[1] x",
        "{\"a\":1}{}",
        "1 2",
    ] {
        assert!(parse(bad).is_err(), "{bad:?}");
    }
}

#[test]
fn error_positions_are_byte_offsets() {
    assert_eq!(err_pos("[1, x]"), 4);
    assert_eq!(err_pos("[1] x"), 4);
    assert_eq!(err_pos("[1,]"), 3);
    assert_eq!(err_pos("@"), 0);
    // «привет» = 12 байт + 2 кавычки + пробел; ошибка на смещении 15
    assert_eq!(err_pos("\"привет\" 1"), 15);
    assert!(parse("[").unwrap_err().to_string().contains("byte"));
}

#[test]
fn nesting_limit() {
    let ok_deep = format!("{}1{}", "[".repeat(100), "]".repeat(100));
    assert!(parse(&ok_deep).is_ok());
    let too_deep = format!("{}1{}", "[".repeat(5000), "]".repeat(5000));
    assert!(parse(&too_deep).is_err());
    let too_deep_obj = format!("{}1{}", "{\"a\":".repeat(5000), "}".repeat(5000));
    assert!(parse(&too_deep_obj).is_err());
    let unclosed = "[".repeat(100_000);
    assert!(parse(&unclosed).is_err());
}

#[test]
fn display_is_compact_with_sorted_keys() {
    let v = ok(r#"{"b": [1, 2.5, -3], "a": {"x": null}, "c": "hi"}"#);
    assert_eq!(v.to_string(), r#"{"a":{"x":null},"b":[1,2.5,-3],"c":"hi"}"#);
    assert_eq!(Json::Array(vec![]).to_string(), "[]");
    assert_eq!(Json::Object(BTreeMap::new()).to_string(), "{}");
}

#[test]
fn display_escapes_strings() {
    let s = Json::String("a\"b\\c\n\t\r\u{8}\u{c}\u{1}é".into());
    assert_eq!(s.to_string(), "\"a\\\"b\\\\c\\n\\t\\r\\b\\f\\u0001é\"");
}

#[test]
fn display_numbers() {
    assert_eq!(Json::Number(3.0).to_string(), "3");
    assert_eq!(Json::Number(-7.0).to_string(), "-7");
    assert_eq!(Json::Number(0.5).to_string(), "0.5");
    assert_eq!(Json::Number(f64::NAN).to_string(), "null");
    assert_eq!(Json::Number(f64::INFINITY).to_string(), "null");
}

#[test]
fn round_trip() {
    let samples = [
        r#"{"k":[true,false,null,1,-2.5,"s\n",{"n":{}}],"z":0.1}"#,
        r#"["\uD83D\uDE00","tab\t","quote\""]"#,
        "[1e21, 1.5e-7, 123456.789]",
    ];
    for s in samples {
        let v = ok(s);
        assert_eq!(ok(&v.to_string()), v, "{s}");
    }
}
