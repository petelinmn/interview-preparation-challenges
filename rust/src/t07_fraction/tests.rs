use super::*;

fn f(n: i64, d: i64) -> Fraction {
    Fraction::new(n, d).unwrap()
}

#[test]
fn normalization() {
    assert_eq!(f(2, 4), f(1, 2));
    assert_eq!(f(2, -4), f(-1, 2));
    assert_eq!(f(-2, -4), f(1, 2));
    assert_eq!(f(0, 5), f(0, -3));
    assert_eq!(f(0, 5).to_string(), "0");
    assert!(Fraction::new(1, 0).is_none());
}

#[test]
fn arithmetic() {
    assert_eq!(f(1, 2) + f(1, 3), f(5, 6));
    assert_eq!(f(1, 2) - f(1, 3), f(1, 6));
    assert_eq!(f(2, 3) * f(3, 4), f(1, 2));
    assert_eq!(f(1, 2) / f(1, 4), f(2, 1));
    assert_eq!(-f(1, 2), f(-1, 2));
    assert_eq!(f(1, 3) + f(2, 3), f(1, 1));
}

#[test]
#[should_panic(expected = "division by zero")]
fn division_by_zero_panics() {
    let _ = f(1, 2) / f(0, 1);
}

#[test]
fn display() {
    assert_eq!(f(3, 4).to_string(), "3/4");
    assert_eq!(f(-1, 2).to_string(), "-1/2");
    assert_eq!(f(6, 3).to_string(), "2");
    assert_eq!(format!("{}", Fraction::from(-7)), "-7");
}

#[test]
fn parsing() {
    assert_eq!("3/4".parse::<Fraction>(), Ok(f(3, 4)));
    assert_eq!("-1/2".parse::<Fraction>(), Ok(f(-1, 2)));
    assert_eq!("5".parse::<Fraction>(), Ok(f(5, 1)));
    assert_eq!(" 6 / 8 ".parse::<Fraction>(), Ok(f(3, 4)));
    for bad in ["", "a", "1/0", "1/", "/2", "1/2/3", "1.5"] {
        assert_eq!(
            bad.parse::<Fraction>(),
            Err(ParseFractionError),
            "input: {bad:?}"
        );
    }
}

#[test]
fn ordering() {
    assert!(f(1, 3) < f(1, 2));
    assert!(f(-1, 2) < f(1, 3));
    assert!(f(2, 4) >= f(1, 2));
    let mut v = vec![f(3, 4), f(-1, 2), f(1, 3), f(0, 1)];
    v.sort();
    assert_eq!(v, vec![f(-1, 2), f(0, 1), f(1, 3), f(3, 4)]);
    assert_eq!(v.iter().max(), Some(&f(3, 4)));
}

#[test]
fn comparison_does_not_overflow() {
    let big = f(i64::MAX, i64::MAX - 1);
    let bigger = f(i64::MAX - 1, i64::MAX - 2);
    assert!(big < bigger);
}

#[test]
fn conversions() {
    assert!((f(1, 4).to_f64() - 0.25).abs() < 1e-12);
    assert_eq!(Fraction::from(3), f(3, 1));
}
