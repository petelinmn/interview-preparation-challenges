//! Типы урока 20 (общие для заготовки и решения).
use std::collections::BTreeMap;

#[derive(Debug, Clone, PartialEq)]
pub struct Item {
    pub name: String,
    pub qty: u32,
    pub price_cents: u64,
}

#[derive(Debug, Default)]
pub struct Inventory {
    pub items: BTreeMap<String, Item>,
}

#[derive(Debug, Clone, PartialEq)]
pub enum InvError {
    UnknownCommand(String),
    BadArgs(String),
    NotFound(String),
    Insufficient { name: String, have: u32, want: u32 },
}

impl std::error::Error for InvError {}
