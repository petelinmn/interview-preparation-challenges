use super::*;
use std::error::Error;

#[test]
fn simple_operations() {
    assert_eq!(eval_rpn("3 4 +"), Ok(7.0));
    assert_eq!(eval_rpn("5 2 -"), Ok(3.0));
    assert_eq!(eval_rpn("6 7 *"), Ok(42.0));
    assert_eq!(eval_rpn("8 2 /"), Ok(4.0));
}

#[test]
fn operand_order_matters() {
    assert_eq!(eval_rpn("2 8 /"), Ok(0.25));
    assert_eq!(eval_rpn("2 5 -"), Ok(-3.0));
}

#[test]
fn compound_expression() {
    assert_eq!(eval_rpn("3 4 + 2 *"), Ok(14.0));
    assert_eq!(eval_rpn("  1   2 + \t 3 \n * "), Ok(9.0));
}

#[test]
fn single_number_is_a_valid_expression() {
    assert_eq!(eval_rpn("42"), Ok(42.0));
    assert_eq!(eval_rpn("-1.5"), Ok(-1.5));
    assert_eq!(eval_rpn("2e3"), Ok(2000.0));
}

#[test]
fn empty_expression() {
    assert_eq!(eval_rpn(""), Err(CalcError::Empty));
    assert_eq!(eval_rpn("   \t "), Err(CalcError::Empty));
}

#[test]
fn unknown_token_carries_the_token() {
    assert_eq!(
        eval_rpn("1 2 ^"),
        Err(CalcError::UnknownToken("^".to_string()))
    );
    assert_eq!(
        eval_rpn("abc"),
        Err(CalcError::UnknownToken("abc".to_string()))
    );
}

#[test]
fn stack_underflow() {
    assert_eq!(eval_rpn("+"), Err(CalcError::StackUnderflow));
    assert_eq!(eval_rpn("1 +"), Err(CalcError::StackUnderflow));
    assert_eq!(eval_rpn("1 2 + *"), Err(CalcError::StackUnderflow));
}

#[test]
fn division_by_zero() {
    assert_eq!(eval_rpn("1 0 /"), Err(CalcError::DivisionByZero));
    assert_eq!(eval_rpn("1 2 2 - /"), Err(CalcError::DivisionByZero));
    assert_eq!(eval_rpn("0 5 /"), Ok(0.0));
}

#[test]
fn leftover_operands() {
    assert_eq!(eval_rpn("1 2"), Err(CalcError::LeftoverOperands(2)));
    assert_eq!(eval_rpn("1 2 3 +"), Err(CalcError::LeftoverOperands(2)));
}

#[test]
fn first_error_wins_left_to_right() {
    assert_eq!(eval_rpn("+ foo"), Err(CalcError::StackUnderflow));
    assert_eq!(
        eval_rpn("foo +"),
        Err(CalcError::UnknownToken("foo".to_string()))
    );
}

#[test]
fn display_messages() {
    assert_eq!(CalcError::Empty.to_string(), "empty expression");
    assert_eq!(
        CalcError::UnknownToken("^".into()).to_string(),
        "unknown token: ^"
    );
    assert_eq!(CalcError::StackUnderflow.to_string(), "not enough operands");
    assert_eq!(CalcError::DivisionByZero.to_string(), "division by zero");
    assert_eq!(
        CalcError::LeftoverOperands(3).to_string(),
        "3 values left on the stack"
    );
}

#[test]
fn works_as_a_boxed_error_with_question_mark() {
    fn run(expr: &str) -> Result<f64, Box<dyn Error>> {
        let value = eval_rpn(expr)?;
        Ok(value)
    }

    assert_eq!(run("1 2 +").unwrap(), 3.0);
    let err = run("1 0 /").unwrap_err();
    assert_eq!(err.to_string(), "division by zero");
    assert!(err.downcast_ref::<CalcError>().is_some());
}
