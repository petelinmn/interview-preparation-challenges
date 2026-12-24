use super::*;
use std::collections::HashMap;

fn calc(input: &str) -> Result<f64, EvalError> {
    eval(input, &HashMap::new())
}

fn vars(pairs: &[(&str, f64)]) -> HashMap<String, f64> {
    pairs.iter().map(|(k, v)| (k.to_string(), *v)).collect()
}

#[test]
fn arithmetic_and_precedence() {
    assert_eq!(calc("1 + 2 * 3"), Ok(7.0));
    assert_eq!(calc("(1 + 2) * 3"), Ok(9.0));
    assert_eq!(calc("10 - 4 - 3"), Ok(3.0));
    assert_eq!(calc("100 / 10 / 5"), Ok(2.0));
    assert_eq!(calc("2 + 3 * (4 - 1) ^ 2"), Ok(29.0));
    assert_eq!(calc("  7  "), Ok(7.0));
}

#[test]
fn decimals() {
    assert_eq!(calc("1.5 + .5"), Ok(2.0));
    assert_eq!(calc("0.1 * 10"), Ok(1.0));
}

#[test]
fn power_is_right_associative() {
    assert_eq!(calc("2 ^ 3 ^ 2"), Ok(512.0));
    assert_eq!(calc("2 ^ -1"), Ok(0.5));
}

#[test]
fn unary_minus() {
    assert_eq!(calc("-3"), Ok(-3.0));
    assert_eq!(calc("2 * -3"), Ok(-6.0));
    assert_eq!(calc("--3"), Ok(3.0));
    assert_eq!(calc("-2 ^ 2"), Ok(-4.0));
    assert_eq!(calc("-(1 + 2)"), Ok(-3.0));
}

#[test]
fn variables() {
    let v = vars(&[("x", 4.0), ("rate_2", 0.5)]);
    assert_eq!(eval("x * rate_2 + 1", &v), Ok(3.0));
    assert_eq!(
        eval("y", &v),
        Err(EvalError::UnknownVariable("y".to_string()))
    );
}

#[test]
fn division_by_zero() {
    assert_eq!(calc("1 / 0"), Err(EvalError::DivisionByZero));
    assert_eq!(calc("1 / (2 - 2)"), Err(EvalError::DivisionByZero));
    assert_eq!(calc("0 / 5"), Ok(0.0));
}

#[test]
fn unexpected_character() {
    assert_eq!(
        calc("1 + $"),
        Err(EvalError::UnexpectedChar { ch: '$', pos: 4 })
    );
    assert_eq!(
        calc("1 % 2"),
        Err(EvalError::UnexpectedChar { ch: '%', pos: 2 })
    );
}

#[test]
fn unexpected_tokens_and_end() {
    assert_eq!(calc(""), Err(EvalError::UnexpectedEnd));
    assert_eq!(calc("1 +"), Err(EvalError::UnexpectedEnd));
    assert_eq!(calc("(1 + 2"), Err(EvalError::UnexpectedEnd));
    assert_eq!(calc("1 2"), Err(EvalError::UnexpectedToken { pos: 2 }));
    assert_eq!(calc("1 + * 2"), Err(EvalError::UnexpectedToken { pos: 4 }));
    assert_eq!(calc("1 + 2)"), Err(EvalError::UnexpectedToken { pos: 5 }));
    assert_eq!(calc("()"), Err(EvalError::UnexpectedToken { pos: 1 }));
}

#[test]
fn deep_nesting_is_an_error_not_a_crash() {
    let deep = format!("{}1{}", "(".repeat(5000), ")".repeat(5000));
    assert_eq!(calc(&deep), Err(EvalError::TooDeep));
    let unary = format!("{}1", "-".repeat(5000));
    assert_eq!(calc(&unary), Err(EvalError::TooDeep));
    let fine = format!("{}1{}", "(".repeat(100), ")".repeat(100));
    assert_eq!(calc(&fine), Ok(1.0));
}

#[test]
fn display_messages() {
    assert_eq!(EvalError::DivisionByZero.to_string(), "division by zero");
    assert_eq!(
        EvalError::UnknownVariable("x".into()).to_string(),
        "unknown variable: x"
    );
    assert_eq!(
        EvalError::UnexpectedEnd.to_string(),
        "unexpected end of input"
    );
}
