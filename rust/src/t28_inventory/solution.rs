use std::collections::hash_map::Entry;
use std::collections::{BTreeMap, HashMap, HashSet};
use std::fmt;

// ============================================================================
// РЕШЕНИЕ задачи 28. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: многопоточность, резервирование, партии и сроки
// годности, нужна ли история движений.
//
// Разбор.
//   - Entry API: `stock.entry(sku.to_string()).or_insert(0)` ищет ключ ОДИН раз
//     (вместо get + insert с двойным хешированием) и сразу даёт &mut значение.
//     Для remove используем match по Entry: Occupied позволяет и изменить, и
//     удалить запись, не ища ключ повторно.
//   - Нулевой остаток удаляем из карты: иначе она копила бы «мёртвые» артикулы.
//   - Атомарный заказ без отката: (1) свернуть строки в суммарные требования по
//     артикулам, сохраняя порядок первого появления; (2) проверить ВСЕ; (3)
//     только после этого применить. Откат не нужен — применение не может упасть.
//   - Порядок ошибок определяется порядком первого появления артикула, а не
//     итерацией HashMap (она случайна — иначе сообщение менялось бы от запуска
//     к запуску).
//   - BTreeMap в отчёте: отсортированный порядок ключей «бесплатно», детерминированный
//     вывод; цена — O(log n) на операцию.
//   - saturating_add: переполнение u32 не должно ронять склад; альтернатива —
//     вернуть ошибку.
//
// Что обычно спрашивают дальше:
//   - Версии/блокировки при конкурентных заказах, резервирование с таймаутом,
//     индексы по категориям, Borrow<str> для поиска без аллокации.
// ============================================================================

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum InvError {
    Unknown(String),
    Insufficient {
        sku: String,
        available: u32,
        requested: u32,
    },
}

impl fmt::Display for InvError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        match self {
            InvError::Unknown(sku) => write!(f, "unknown sku {sku}"),
            InvError::Insufficient {
                sku,
                available,
                requested,
            } => write!(
                f,
                "not enough {sku}: available {available}, requested {requested}"
            ),
        }
    }
}

impl std::error::Error for InvError {}

pub struct Inventory {
    stock: HashMap<String, u32>,
}

impl Inventory {
    pub fn new() -> Self {
        Inventory {
            stock: HashMap::new(),
        }
    }

    pub fn add(&mut self, sku: &str, qty: u32) {
        if qty == 0 {
            return;
        }
        let entry = self.stock.entry(sku.to_string()).or_insert(0);
        *entry = entry.saturating_add(qty);
    }

    pub fn get(&self, sku: &str) -> u32 {
        self.stock.get(sku).copied().unwrap_or(0)
    }

    pub fn remove(&mut self, sku: &str, qty: u32) -> Result<u32, InvError> {
        match self.stock.entry(sku.to_string()) {
            Entry::Vacant(_) => Err(InvError::Unknown(sku.to_string())),
            Entry::Occupied(mut e) => {
                let available = *e.get();
                if available < qty {
                    return Err(InvError::Insufficient {
                        sku: sku.to_string(),
                        available,
                        requested: qty,
                    });
                }
                let left = available - qty;
                if left == 0 {
                    e.remove();
                } else {
                    *e.get_mut() = left;
                }
                Ok(left)
            }
        }
    }

    pub fn low_stock(&self, threshold: u32) -> Vec<(String, u32)> {
        let mut items: Vec<(String, u32)> = self
            .stock
            .iter()
            .filter(|&(_, &q)| q <= threshold)
            .map(|(s, &q)| (s.clone(), q))
            .collect();
        items.sort_by(|a, b| a.1.cmp(&b.1).then_with(|| a.0.cmp(&b.0)));
        items
    }

    pub fn totals_by_category(&self, sep: char) -> BTreeMap<String, u64> {
        let mut totals = BTreeMap::new();
        for (sku, &qty) in &self.stock {
            let category = match sku.split_once(sep) {
                Some((c, _)) => c.to_string(),
                None => "other".to_string(),
            };
            *totals.entry(category).or_insert(0u64) += u64::from(qty);
        }
        totals
    }

    pub fn apply_order(&mut self, lines: &[(&str, u32)]) -> Result<(), InvError> {
        let mut order: Vec<&str> = Vec::new();
        let mut needed: HashMap<&str, u32> = HashMap::new();
        let mut seen = HashSet::new();
        for &(sku, qty) in lines {
            if seen.insert(sku) {
                order.push(sku);
            }
            let n = needed.entry(sku).or_insert(0);
            *n = n.saturating_add(qty);
        }
        for sku in &order {
            let requested = needed[sku];
            match self.stock.get(*sku) {
                None => return Err(InvError::Unknown(sku.to_string())),
                Some(&available) if available < requested => {
                    return Err(InvError::Insufficient {
                        sku: sku.to_string(),
                        available,
                        requested,
                    });
                }
                Some(_) => {}
            }
        }
        for sku in order {
            self.remove(sku, needed[sku])
                .expect("validated before applying");
        }
        Ok(())
    }

    pub fn sku_count(&self) -> usize {
        self.stock.len()
    }
}
