// Решение урока 20.
//
// Разбор:
//  * Display: один match, `write!` на каждую ветку.
//  * exec: `match words.as_slice()` с шаблонами по срезу слов. Конкретные ветки
//    идут раньше общих («с неверным числом аргументов» и «неизвестная команда»).
//  * Числа разбираются вспомогательной функцией num(): единая обработка ошибок,
//    `?` пробрасывает BadArgs. Нулевое количество тоже BadArgs.
//  * add: `entry().or_insert_with` создаёт позицию, затем увеличиваем количество;
//    цена всегда обновляется на последнюю.
//  * remove: сначала все проверки (не найдено, не хватает), потом изменение;
//    при нулевом остатке удаляем ключ из BTreeMap.
//  * list/total: итераторы по значениям BTreeMap (уже по имени), `sum` по u64.
use super::types::*;
use std::fmt;

impl fmt::Display for InvError {
    fn fmt(&self, f: &mut fmt::Formatter) -> fmt::Result {
        match self {
            InvError::UnknownCommand(c) => write!(f, "unknown command: {c}"),
            InvError::BadArgs(c) => write!(f, "bad arguments for {c}"),
            InvError::NotFound(n) => write!(f, "no such item: {n}"),
            InvError::Insufficient { name, have, want } => {
                write!(f, "not enough {name}: have {have}, want {want}")
            }
        }
    }
}

fn num<T: std::str::FromStr>(s: &str, cmd: &str) -> Result<T, InvError> {
    s.parse().map_err(|_| InvError::BadArgs(cmd.to_string()))
}

impl Inventory {
    pub fn new() -> Self {
        Inventory::default()
    }

    pub fn exec(&mut self, line: &str) -> Result<String, InvError> {
        let words: Vec<&str> = line.split_whitespace().collect();
        match words.as_slice() {
            ["add", name, qty, price] => {
                let qty: u32 = num(qty, "add")?;
                let price: u64 = num(price, "add")?;
                if qty == 0 {
                    return Err(InvError::BadArgs("add".to_string()));
                }
                let item = self.items.entry(name.to_string()).or_insert_with(|| Item {
                    name: name.to_string(),
                    qty: 0,
                    price_cents: price,
                });
                item.qty += qty;
                item.price_cents = price;
                Ok(format!("added {name} x{qty}"))
            }
            ["remove", name, qty] => {
                let qty: u32 = num(qty, "remove")?;
                if qty == 0 {
                    return Err(InvError::BadArgs("remove".to_string()));
                }
                let item = self
                    .items
                    .get_mut(*name)
                    .ok_or_else(|| InvError::NotFound(name.to_string()))?;
                if item.qty < qty {
                    return Err(InvError::Insufficient {
                        name: name.to_string(),
                        have: item.qty,
                        want: qty,
                    });
                }
                item.qty -= qty;
                if item.qty == 0 {
                    self.items.remove(*name);
                }
                Ok(format!("removed {name} x{qty}"))
            }
            ["total"] => {
                let total: u64 = self
                    .items
                    .values()
                    .map(|i| i.qty as u64 * i.price_cents)
                    .sum();
                Ok(format!("total {total}"))
            }
            ["list"] => {
                if self.items.is_empty() {
                    return Ok("empty".to_string());
                }
                Ok(self
                    .items
                    .values()
                    .map(|i| format!("{} x{} @ {}", i.name, i.qty, i.price_cents))
                    .collect::<Vec<_>>()
                    .join("\n"))
            }
            [cmd @ ("add" | "remove" | "total" | "list"), ..] => {
                Err(InvError::BadArgs(cmd.to_string()))
            }
            [cmd, ..] => Err(InvError::UnknownCommand(cmd.to_string())),
            [] => Err(InvError::UnknownCommand(String::new())),
        }
    }

    pub fn run_script(&mut self, script: &str) -> Vec<String> {
        script
            .lines()
            .map(str::trim)
            .filter(|l| !l.is_empty())
            .map(|l| match self.exec(l) {
                Ok(out) => format!("ok: {out}"),
                Err(e) => format!("error: {e}"),
            })
            .collect()
    }
}
