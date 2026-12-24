//! Типы урока 18 (общие для заготовки и решения).
use std::collections::HashMap;
use std::sync::RwLock;

/// Потокобезопасный кэш: данные внутри `RwLock`, методы принимают `&self`
/// (внутренняя изменяемость), поэтому кэш можно делить через `Arc<Cache>`.
#[derive(Debug, Default)]
pub struct Cache {
    pub map: RwLock<HashMap<String, i32>>,
}
