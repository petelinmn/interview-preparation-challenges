use super::*;

#[test]
fn min_max_basic() {
    assert_eq!(min_max(&[3, -1, 7, 2]), Some((-1, 7)));
    assert_eq!(min_max(&[5]), Some((5, 5)));
}

#[test]
fn min_max_empty() {
    assert_eq!(min_max(&[]), None);
}

#[test]
fn fizzbuzz_cases() {
    let cases = [
        (1, "1"),
        (3, "Fizz"),
        (5, "Buzz"),
        (15, "FizzBuzz"),
        (14, "14"),
        (30, "FizzBuzz"),
    ];
    for (n, want) in cases {
        assert_eq!(fizzbuzz(n), want, "n = {n}");
    }
}

#[test]
fn classify_cases() {
    let cases = [
        (-100, "negative"),
        (-1, "negative"),
        (0, "zero"),
        (1, "small"),
        (9, "small"),
        (10, "large"),
        (i32::MAX, "large"),
        (i32::MIN, "negative"),
    ];
    for (n, want) in cases {
        assert_eq!(classify(n), want, "n = {n}");
    }
}

#[test]
fn div_mod_cases() {
    assert_eq!(div_mod(7, 2), Some((3, 1)));
    assert_eq!(div_mod(-7, 2), Some((-3, -1))); // как в C#: к нулю
    assert_eq!(div_mod(0, 5), Some((0, 0)));
}

#[test]
fn div_mod_errors_without_panic() {
    assert_eq!(div_mod(1, 0), None);
    assert_eq!(div_mod(i32::MIN, -1), None);
}

#[test]
fn collatz_cases() {
    assert_eq!(collatz_steps(1), Some(0));
    assert_eq!(collatz_steps(2), Some(1));
    assert_eq!(collatz_steps(6), Some(8));
    assert_eq!(collatz_steps(27), Some(111));
    assert_eq!(collatz_steps(0), None);
}
