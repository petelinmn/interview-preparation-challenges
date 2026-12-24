// ============================================================================
// Урок 20. Мини-проект: складской учёт (типы лежат в types.rs, условие — в LESSON.md)
// ============================================================================
// Проверка:  cargo test l20_capstone
//            cargo test --features solution l20_capstone
use super::types::*;
use std::fmt;

/// Тексты ошибок:
///   UnknownCommand(c)               → "unknown command: {c}"
///   BadArgs(c)                      → "bad arguments for {c}"
///   NotFound(n)                     → "no such item: {n}"
///   Insufficient { name, have, want } → "not enough {name}: have {have}, want {want}"
impl fmt::Display for InvError {
    fn fmt(&self, f: &mut fmt::Formatter) -> fmt::Result {
        todo!()
    }
}

impl Inventory {
    pub fn new() -> Self {
        todo!()
    }

    /// Выполнить одну команду (см. таблицу в LESSON.md).
    pub fn exec(&mut self, line: &str) -> Result<String, InvError> {
        todo!()
    }

    /// Выполнить сценарий: на каждую непустую строку одна запись результата
    /// "ok: <ответ>" или "error: <текст ошибки>".
    pub fn run_script(&mut self, script: &str) -> Vec<String> {
        todo!()
    }
}
