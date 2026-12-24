use std::collections::HashMap;
use std::fmt;

// ============================================================================
// Задача 27: банк — Result, свои ошибки, `?` и атомарные операции
// ============================================================================
//
// Контекст. Учебный банк: счета, пополнение, снятие и переводы. Ошибки должны
// быть типизированными, а операция — атомарной: если перевод не удался, ни один
// счёт не меняется.
//
// Требования (Bank; деньги — u64 в копейках):
//   1. open(&mut self, owner: &str, initial: u64) -> u32: создаёт счёт, id
//      начинаются с 1 и растут на 1.
//   2. deposit(id, amount) -> Result<u64, BankError>: возвращает НОВЫЙ баланс.
//   3. withdraw(id, amount) -> Result<u64, BankError>: возвращает новый баланс.
//   4. transfer(from, to, amount) -> Result<(), BankError>: атомарно.
//   5. balance(id) -> Result<u64, BankError>; total(&self) -> u64 — сумма всех
//      балансов (переводы не меняют её).
//   6. history(id) -> Result<&[Tx], BankError>: операции в порядке
//      выполнения. Tx: Deposit(u64), Withdraw(u64), TransferIn { from: u32,
//      amount: u64 }, TransferOut { to: u32, amount: u64 }. Неудачные операции
//      в историю НЕ попадают.
//   7. Ошибки BankError (реализуй Display и std::error::Error):
//        NotFound(id)                     "account {id} not found"
//        ZeroAmount                       "amount must be positive"
//        InsufficientFunds { needed, available }
//                                         "insufficient funds: need {needed}, have {available}"
//        SameAccount                      "cannot transfer to the same account"
//        Overflow                         "balance overflow"
//      Порядок проверок в transfer: ZeroAmount, SameAccount, NotFound(from),
//      NotFound(to), InsufficientFunds, Overflow. Во всех операциях сначала
//      ZeroAmount, затем остальное.
//   8. Переполнение u64 при пополнении — Overflow, без паники и без
//      изменения состояния.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Многопоточность? Валюты? Нужен ли
//     аудит? Овердрафт?)
//   - Почему деньги в целых копейках, а не f64?
//   - Как сделать transfer атомарным, имея только &mut self и HashMap?
//     (Сначала все проверки, потом изменения.)
//   - Зачем реализовывать std::error::Error и чем это полезно вызывающему?
//
// Проверка:  cargo test t27_bank
//            cargo test --features solution t27_bank   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. checked_add / checked_sub вместо + и -.
//   2. Для перевода проверь оба счёта и вычисли новые балансы заранее.
// ============================================================================

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Tx {
    Deposit(u64),
    Withdraw(u64),
    TransferIn { from: u32, amount: u64 },
    TransferOut { to: u32, amount: u64 },
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum BankError {
    NotFound(u32),
    ZeroAmount,
    InsufficientFunds { needed: u64, available: u64 },
    SameAccount,
    Overflow,
}

impl fmt::Display for BankError {
    fn fmt(&self, _f: &mut fmt::Formatter<'_>) -> fmt::Result {
        todo!()
    }
}

impl std::error::Error for BankError {}

pub struct Bank {
    // TODO: поля
    _accounts: HashMap<u32, ()>,
}

impl Bank {
    pub fn new() -> Self {
        todo!()
    }

    pub fn open(&mut self, _owner: &str, _initial: u64) -> u32 {
        todo!()
    }

    pub fn deposit(&mut self, _id: u32, _amount: u64) -> Result<u64, BankError> {
        todo!()
    }

    pub fn withdraw(&mut self, _id: u32, _amount: u64) -> Result<u64, BankError> {
        todo!()
    }

    pub fn transfer(&mut self, _from: u32, _to: u32, _amount: u64) -> Result<(), BankError> {
        todo!()
    }

    pub fn balance(&self, _id: u32) -> Result<u64, BankError> {
        todo!()
    }

    pub fn total(&self) -> u64 {
        todo!()
    }

    pub fn history(&self, _id: u32) -> Result<&[Tx], BankError> {
        todo!()
    }
}
