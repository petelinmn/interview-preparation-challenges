// Решение урока 7.
//
// Разбор:
//  * `Self` в impl — это сам тип; `Self { w, h }` удобно при переименовании.
//  * area/perimeter/is_square читают → `&self`; scale меняет → `&mut self`.
//  * with_balance берёт `mut self` и возвращает его: цепочка вызовов без клонирования.
//  * withdraw: сначала все проверки, потом изменение, чтобы при ошибке состояние
//    не менялось (гарантия «всё или ничего»).
//  * into_owner потребляет счёт: после вызова им пользоваться нельзя.
use super::types::*;

impl Rect {
    pub fn new(w: f64, h: f64) -> Self {
        Self { w, h }
    }

    pub fn square(side: f64) -> Self {
        Self::new(side, side)
    }

    pub fn area(&self) -> f64 {
        self.w * self.h
    }

    pub fn perimeter(&self) -> f64 {
        2.0 * (self.w + self.h)
    }

    pub fn is_square(&self) -> bool {
        self.w == self.h
    }

    pub fn scale(&mut self, k: f64) {
        self.w *= k;
        self.h *= k;
    }

    pub fn fits_into(&self, other: &Rect) -> bool {
        self.w <= other.w && self.h <= other.h
    }
}

impl Counter {
    pub fn new() -> Self {
        Self::default()
    }

    pub fn incr(&mut self) -> u32 {
        self.count += 1;
        self.count
    }

    pub fn reset(&mut self) {
        self.count = 0;
    }

    pub fn get(&self) -> u32 {
        self.count
    }
}

impl Account {
    pub fn new(owner: &str) -> Self {
        Self {
            owner: owner.to_string(),
            balance: 0,
        }
    }

    pub fn with_balance(mut self, balance: i64) -> Self {
        self.balance = balance;
        self
    }

    pub fn deposit(&mut self, amount: i64) -> Result<(), TxError> {
        if amount <= 0 {
            return Err(TxError::NonPositive);
        }
        self.balance += amount;
        Ok(())
    }

    pub fn withdraw(&mut self, amount: i64) -> Result<(), TxError> {
        if amount <= 0 {
            return Err(TxError::NonPositive);
        }
        if amount > self.balance {
            return Err(TxError::Insufficient {
                needed: amount,
                available: self.balance,
            });
        }
        self.balance -= amount;
        Ok(())
    }

    pub fn into_owner(self) -> String {
        self.owner
    }
}
