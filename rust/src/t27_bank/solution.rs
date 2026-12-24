use std::collections::HashMap;
use std::fmt;

// ============================================================================
// РЕШЕНИЕ задачи 27. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: потокобезопасность, валюты, овердрафт, аудит и
// идемпотентность операций, хранение в БД (транзакции).
//
// Разбор.
//   - Деньги — целые копейки (u64): у f64 нет точного представления 0.1.
//   - Своя enum-ошибка + Display + std::error::Error: вызывающий может сделать
//     match по причине, а также превратить её в Box<dyn Error> оператором `?`.
//   - Атомарность transfer: сначала ВСЕ проверки и вычисление новых балансов
//     (читаем через get, ничего не меняем), и только потом записываем оба
//     значения. Ни одна операция в середине не может упасть, поэтому состояние
//     всегда согласовано. Если бы мы списали со счёта, а потом обнаружили
//     переполнение у получателя, пришлось бы откатывать.
//   - checked_add/checked_sub: арифметика u64 в debug паникует, в release
//     переполняется молча — оба варианта плохи для денег.
//   - Инвариант total() сохраняется при переводах: тесты проверяют именно его
//     (property-style).
//   - История хранится рядом с балансом и пишется только после успеха.
//
// Что обычно спрашивают дальше:
//   - Блокировки и дедлок при переводе в многопоточной версии (захват в
//     порядке id), идемпотентные ключи, decimal-типы (rust_decimal).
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
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        match self {
            BankError::NotFound(id) => write!(f, "account {id} not found"),
            BankError::ZeroAmount => write!(f, "amount must be positive"),
            BankError::InsufficientFunds { needed, available } => {
                write!(f, "insufficient funds: need {needed}, have {available}")
            }
            BankError::SameAccount => write!(f, "cannot transfer to the same account"),
            BankError::Overflow => write!(f, "balance overflow"),
        }
    }
}

impl std::error::Error for BankError {}

struct Account {
    #[allow(dead_code)]
    owner: String,
    balance: u64,
    history: Vec<Tx>,
}

pub struct Bank {
    accounts: HashMap<u32, Account>,
    next_id: u32,
}

impl Bank {
    pub fn new() -> Self {
        Bank {
            accounts: HashMap::new(),
            next_id: 1,
        }
    }

    pub fn open(&mut self, owner: &str, initial: u64) -> u32 {
        let id = self.next_id;
        self.next_id += 1;
        let mut history = Vec::new();
        if initial > 0 {
            history.push(Tx::Deposit(initial));
        }
        self.accounts.insert(
            id,
            Account {
                owner: owner.to_string(),
                balance: initial,
                history,
            },
        );
        id
    }

    fn account_mut(&mut self, id: u32) -> Result<&mut Account, BankError> {
        self.accounts.get_mut(&id).ok_or(BankError::NotFound(id))
    }

    pub fn deposit(&mut self, id: u32, amount: u64) -> Result<u64, BankError> {
        if amount == 0 {
            return Err(BankError::ZeroAmount);
        }
        let acc = self.account_mut(id)?;
        let new_balance = acc.balance.checked_add(amount).ok_or(BankError::Overflow)?;
        acc.balance = new_balance;
        acc.history.push(Tx::Deposit(amount));
        Ok(new_balance)
    }

    pub fn withdraw(&mut self, id: u32, amount: u64) -> Result<u64, BankError> {
        if amount == 0 {
            return Err(BankError::ZeroAmount);
        }
        let acc = self.account_mut(id)?;
        let new_balance = acc
            .balance
            .checked_sub(amount)
            .ok_or(BankError::InsufficientFunds {
                needed: amount,
                available: acc.balance,
            })?;
        acc.balance = new_balance;
        acc.history.push(Tx::Withdraw(amount));
        Ok(new_balance)
    }

    pub fn transfer(&mut self, from: u32, to: u32, amount: u64) -> Result<(), BankError> {
        if amount == 0 {
            return Err(BankError::ZeroAmount);
        }
        if from == to {
            return Err(BankError::SameAccount);
        }
        let source = self.accounts.get(&from).ok_or(BankError::NotFound(from))?;
        let target = self.accounts.get(&to).ok_or(BankError::NotFound(to))?;
        let new_source =
            source
                .balance
                .checked_sub(amount)
                .ok_or(BankError::InsufficientFunds {
                    needed: amount,
                    available: source.balance,
                })?;
        let new_target = target
            .balance
            .checked_add(amount)
            .ok_or(BankError::Overflow)?;

        let source = self.accounts.get_mut(&from).expect("checked above");
        source.balance = new_source;
        source.history.push(Tx::TransferOut { to, amount });
        let target = self.accounts.get_mut(&to).expect("checked above");
        target.balance = new_target;
        target.history.push(Tx::TransferIn { from, amount });
        Ok(())
    }

    pub fn balance(&self, id: u32) -> Result<u64, BankError> {
        self.accounts
            .get(&id)
            .map(|a| a.balance)
            .ok_or(BankError::NotFound(id))
    }

    pub fn total(&self) -> u64 {
        self.accounts.values().map(|a| a.balance).sum()
    }

    pub fn history(&self, id: u32) -> Result<&[Tx], BankError> {
        self.accounts
            .get(&id)
            .map(|a| a.history.as_slice())
            .ok_or(BankError::NotFound(id))
    }
}
