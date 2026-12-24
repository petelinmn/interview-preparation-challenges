use super::*;

fn bank() -> (Bank, u32, u32) {
    let mut b = Bank::new();
    let a = b.open("alice", 1000);
    let c = b.open("carol", 50);
    (b, a, c)
}

#[test]
fn ids_start_at_one_and_grow() {
    let (mut b, a, c) = bank();
    assert_eq!((a, c), (1, 2));
    assert_eq!(b.open("dan", 0), 3);
}

#[test]
fn deposit_and_withdraw_return_new_balance() {
    let (mut b, a, _) = bank();
    assert_eq!(b.deposit(a, 500), Ok(1500));
    assert_eq!(b.withdraw(a, 200), Ok(1300));
    assert_eq!(b.balance(a), Ok(1300));
}

#[test]
fn validation_errors_and_their_order() {
    let (mut b, a, _) = bank();
    assert_eq!(b.deposit(a, 0), Err(BankError::ZeroAmount));
    assert_eq!(b.withdraw(a, 0), Err(BankError::ZeroAmount));
    assert_eq!(
        b.deposit(99, 0),
        Err(BankError::ZeroAmount),
        "ZeroAmount раньше NotFound"
    );
    assert_eq!(b.deposit(99, 5), Err(BankError::NotFound(99)));
    assert_eq!(
        b.withdraw(a, 5000),
        Err(BankError::InsufficientFunds {
            needed: 5000,
            available: 1000
        })
    );
    assert_eq!(b.balance(a), Ok(1000));
}

#[test]
fn transfer_moves_money_and_keeps_the_total() {
    let (mut b, a, c) = bank();
    let total = b.total();
    b.transfer(a, c, 300).unwrap();
    assert_eq!(b.balance(a), Ok(700));
    assert_eq!(b.balance(c), Ok(350));
    assert_eq!(b.total(), total);
}

#[test]
fn failed_transfers_change_nothing() {
    let (mut b, a, c) = bank();
    let before = (b.balance(a).unwrap(), b.balance(c).unwrap());
    assert_eq!(b.transfer(a, c, 0), Err(BankError::ZeroAmount));
    assert_eq!(b.transfer(a, a, 5), Err(BankError::SameAccount));
    assert_eq!(b.transfer(77, c, 5), Err(BankError::NotFound(77)));
    assert_eq!(b.transfer(a, 88, 5), Err(BankError::NotFound(88)));
    assert!(matches!(
        b.transfer(a, c, 10_000),
        Err(BankError::InsufficientFunds { .. })
    ));
    assert_eq!((b.balance(a).unwrap(), b.balance(c).unwrap()), before);
    assert_eq!(b.history(a).unwrap().len(), 1);
    assert_eq!(b.history(c).unwrap().len(), 1);
}

#[test]
fn check_order_in_transfer() {
    let (mut b, a, _) = bank();
    // и источник, и получатель неизвестны: первым сообщается источник
    assert_eq!(b.transfer(90, 91, 5), Err(BankError::NotFound(90)));
    // нехватка средств проверяется до переполнения
    let rich = b.open("rich", u64::MAX);
    assert!(matches!(
        b.transfer(a, rich, 5000),
        Err(BankError::InsufficientFunds { .. })
    ));
}

#[test]
fn overflow_is_an_error_not_a_panic_and_leaves_state_intact() {
    let mut b = Bank::new();
    let rich = b.open("rich", u64::MAX - 5);
    let poor = b.open("poor", 100);
    assert_eq!(b.deposit(rich, 10), Err(BankError::Overflow));
    assert_eq!(b.transfer(poor, rich, 10), Err(BankError::Overflow));
    assert_eq!(b.balance(rich), Ok(u64::MAX - 5));
    assert_eq!(b.balance(poor), Ok(100));
    assert_eq!(b.deposit(rich, 5), Ok(u64::MAX));
}

#[test]
fn history_records_only_successful_operations_in_order() {
    let (mut b, a, c) = bank();
    b.deposit(a, 10).unwrap();
    let _ = b.withdraw(a, 99_999);
    b.withdraw(a, 5).unwrap();
    b.transfer(a, c, 100).unwrap();
    assert_eq!(
        b.history(a).unwrap(),
        &[
            Tx::Deposit(1000),
            Tx::Deposit(10),
            Tx::Withdraw(5),
            Tx::TransferOut { to: c, amount: 100 },
        ]
    );
    assert_eq!(
        b.history(c).unwrap().last(),
        Some(&Tx::TransferIn {
            from: a,
            amount: 100
        })
    );
    assert_eq!(b.history(404), Err(BankError::NotFound(404)));
}

#[test]
fn errors_have_readable_messages_and_work_as_dyn_error() {
    assert_eq!(BankError::NotFound(5).to_string(), "account 5 not found");
    assert_eq!(BankError::ZeroAmount.to_string(), "amount must be positive");
    assert_eq!(
        BankError::InsufficientFunds {
            needed: 100,
            available: 40
        }
        .to_string(),
        "insufficient funds: need 100, have 40"
    );
    assert_eq!(
        BankError::SameAccount.to_string(),
        "cannot transfer to the same account"
    );
    assert_eq!(BankError::Overflow.to_string(), "balance overflow");

    fn run(b: &mut Bank) -> Result<(), Box<dyn std::error::Error>> {
        b.withdraw(1, 1_000_000)?;
        Ok(())
    }
    let (mut b, _, _) = bank();
    assert!(
        run(&mut b)
            .unwrap_err()
            .to_string()
            .starts_with("insufficient")
    );
}

#[test]
fn many_random_transfers_preserve_the_total() {
    let mut b = Bank::new();
    let ids: Vec<u32> = (0..10).map(|i| b.open("x", 1000 + i)).collect();
    let total = b.total();
    let mut seed = 12345u64;
    for _ in 0..2000 {
        seed = seed
            .wrapping_mul(6364136223846793005)
            .wrapping_add(1442695040888963407);
        let from = ids[(seed >> 33) as usize % 10];
        let to = ids[(seed >> 45) as usize % 10];
        let amount = (seed >> 20) % 700;
        let _ = b.transfer(from, to, amount);
        assert_eq!(b.total(), total);
    }
}
