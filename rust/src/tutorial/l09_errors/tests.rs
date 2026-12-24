use super::*;

#[test]
fn display_texts() {
    assert_eq!(ParseError::Empty.to_string(), "empty input");
    assert_eq!(
        ParseError::BadNumber("oops".into()).to_string(),
        "bad number: oops"
    );
    let e = ParseError::OutOfRange {
        value: 200,
        min: 0,
        max: 150,
    };
    assert_eq!(e.to_string(), "200 is out of range 0..=150");
}

#[test]
fn error_trait_is_implemented() {
    let e: Box<dyn std::error::Error> = Box::new(ParseError::Empty);
    assert_eq!(e.to_string(), "empty input");
}

#[test]
fn from_parse_int_error() {
    let e: ParseError = "x".parse::<i32>().unwrap_err().into();
    match e {
        ParseError::BadNumber(msg) => assert!(!msg.is_empty()),
        other => panic!("ожидали BadNumber, получили {other:?}"),
    }
}

#[test]
fn parse_age_ok() {
    assert_eq!(parse_age("30"), Ok(30));
    assert_eq!(parse_age("  0 "), Ok(0));
    assert_eq!(parse_age("150"), Ok(150));
}

#[test]
fn parse_age_errors() {
    assert_eq!(parse_age(""), Err(ParseError::Empty));
    assert_eq!(parse_age("   "), Err(ParseError::Empty));
    assert!(matches!(parse_age("abc"), Err(ParseError::BadNumber(_))));
    assert!(matches!(parse_age("1.5"), Err(ParseError::BadNumber(_))));
    assert_eq!(
        parse_age("151"),
        Err(ParseError::OutOfRange {
            value: 151,
            min: 0,
            max: 150
        })
    );
    assert_eq!(
        parse_age("-1"),
        Err(ParseError::OutOfRange {
            value: -1,
            min: 0,
            max: 150
        })
    );
    // большое число вне u8, но валидное для i64 → OutOfRange, а не BadNumber
    assert!(matches!(
        parse_age("100000"),
        Err(ParseError::OutOfRange { value: 100000, .. })
    ));
}

#[test]
fn sum_numbers_cases() {
    assert_eq!(sum_numbers("1, 2,3"), Ok(6));
    assert_eq!(sum_numbers("-5"), Ok(-5));
    assert_eq!(sum_numbers(""), Err(ParseError::Empty));
    assert!(matches!(
        sum_numbers("1,x,3"),
        Err(ParseError::BadNumber(_))
    ));
    assert!(matches!(sum_numbers("1,,3"), Err(ParseError::BadNumber(_))));
}

#[test]
fn parse_pair_ok() {
    assert_eq!(parse_pair("3,4").unwrap(), (3, 4));
    assert_eq!(parse_pair(" -1 , 2 ").unwrap(), (-1, 2));
}

#[test]
fn parse_pair_errors() {
    assert_eq!(
        parse_pair("1").unwrap_err().to_string(),
        "expected two numbers"
    );
    assert_eq!(
        parse_pair("1,2,3").unwrap_err().to_string(),
        "expected two numbers"
    );
    assert!(parse_pair("a,2").is_err());
    assert_ne!(
        parse_pair("a,2").unwrap_err().to_string(),
        "expected two numbers"
    );
}

#[test]
fn get_or_err_cases() {
    assert_eq!(get_or_err(&[1, 2, 3], 1), Ok(2));
    assert_eq!(
        get_or_err(&[1, 2, 3], 3),
        Err("index 3 out of range".into())
    );
    assert_eq!(get_or_err(&[], 0), Err("index 0 out of range".into()));
}
