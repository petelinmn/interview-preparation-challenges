use super::*;

#[test]
fn rect_basics() {
    let r = Rect::new(3.0, 4.0);
    assert_eq!(r.area(), 12.0);
    assert_eq!(r.perimeter(), 14.0);
    assert!(!r.is_square());
    let s = Rect::square(2.0);
    assert!(s.is_square());
    assert_eq!(s, Rect::new(2.0, 2.0));
}

#[test]
fn rect_scale_mutates() {
    let mut r = Rect::new(1.0, 2.0);
    r.scale(3.0);
    assert_eq!(r, Rect::new(3.0, 6.0));
}

#[test]
fn rect_fits_into() {
    let small = Rect::new(1.0, 2.0);
    let big = Rect::new(2.0, 2.0);
    assert!(small.fits_into(&big));
    assert!(small.fits_into(&small));
    assert!(!big.fits_into(&small));
    assert!(!Rect::new(3.0, 1.0).fits_into(&big));
}

#[test]
fn counter_flow() {
    let mut c = Counter::new();
    assert_eq!(c.get(), 0);
    assert_eq!(c.incr(), 1);
    assert_eq!(c.incr(), 2);
    assert_eq!(c.get(), 2);
    c.reset();
    assert_eq!(c.get(), 0);
}

#[test]
fn account_new_and_builder() {
    let a = Account::new("ann");
    assert_eq!(a.balance, 0);
    assert_eq!(a.owner, "ann");
    let b = Account::new("bob").with_balance(50);
    assert_eq!((b.owner.as_str(), b.balance), ("bob", 50));
}

#[test]
fn account_deposit_and_withdraw() {
    let mut a = Account::new("x").with_balance(100);
    assert_eq!(a.deposit(50), Ok(()));
    assert_eq!(a.balance, 150);
    assert_eq!(a.withdraw(30), Ok(()));
    assert_eq!(a.balance, 120);
}

#[test]
fn account_rejects_non_positive() {
    let mut a = Account::new("x").with_balance(10);
    assert_eq!(a.deposit(0), Err(TxError::NonPositive));
    assert_eq!(a.deposit(-5), Err(TxError::NonPositive));
    assert_eq!(a.withdraw(0), Err(TxError::NonPositive));
    assert_eq!(a.balance, 10);
}

#[test]
fn account_insufficient_funds_keeps_balance() {
    let mut a = Account::new("x").with_balance(10);
    assert_eq!(
        a.withdraw(11),
        Err(TxError::Insufficient {
            needed: 11,
            available: 10
        })
    );
    assert_eq!(a.balance, 10);
    assert_eq!(a.withdraw(10), Ok(()));
    assert_eq!(a.balance, 0);
}

#[test]
fn account_into_owner() {
    assert_eq!(Account::new("zed").into_owner(), "zed");
}
