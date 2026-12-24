use std::collections::BTreeMap;

// ============================================================================
// РЕШЕНИЕ задачи 3. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Нужно ли показывать ВСЕ ошибки сразу? Тогда parse возвращает
//     Vec<ConfigError>; здесь по условию первая.
//   - Секции, вложенность, экранирование кавычек — отдельные усложнения.
//
// Разбор.
//   - split_once делит по первому '=': значение может содержать '=' (URL
//     с параметрами).
//   - Номер строки хранится в ошибке, а не в тексте сообщения: структура даёт
//     вызывающему использовать данные, а не разбирать строку.
//   - BTreeMap хранит ключи упорядоченно: вывод и тесты детерминированы.
//   - Дубликат проверяем через insert: он возвращает Some(старое значение),
//     если ключ уже был. Один проход, без отдельного contains_key.
//   - get_str: lifetime 'a связывает результат с картой, а не с key. Это
//     говорит компилятору, что вернувшийся &str нельзя пережить карту, и
//     позволяет не копировать строку. Параметр key имеет свой, не связанный
//     lifetime.
//   - map(String::as_str) превращает Option<&String> в Option<&str>.
//
// Что обычно спрашивают дальше:
//   - Как вернуть borrowed-значения (BTreeMap<&str, &str>) из исходного текста
//     без копий и что это даёт при больших файлах?
//   - Как реализовать FromStr для Config?
// ============================================================================

#[derive(Debug, PartialEq)]
pub enum ConfigErrorKind {
    MissingSeparator,
    InvalidKey,
    UnterminatedQuote,
    DuplicateKey,
}

#[derive(Debug, PartialEq)]
pub struct ConfigError {
    pub line: usize,
    pub kind: ConfigErrorKind,
}

/// Разбирает текст настроек.
pub fn parse_config(text: &str) -> Result<BTreeMap<String, String>, ConfigError> {
    let mut config = BTreeMap::new();

    for (index, raw) in text.lines().enumerate() {
        let line_no = index + 1;
        let line = raw.trim();
        if line.is_empty() || line.starts_with('#') {
            continue;
        }
        let fail = |kind| ConfigError {
            line: line_no,
            kind,
        };

        let (key, value) = line
            .split_once('=')
            .ok_or_else(|| fail(ConfigErrorKind::MissingSeparator))?;
        let key = key.trim();
        let value = value.trim();

        let valid_key = !key.is_empty()
            && key
                .chars()
                .all(|c| c.is_ascii_alphanumeric() || matches!(c, '_' | '.' | '-'));
        if !valid_key {
            return Err(fail(ConfigErrorKind::InvalidKey));
        }

        let value = if value.starts_with('"') || value.ends_with('"') {
            if value.len() >= 2 && value.starts_with('"') && value.ends_with('"') {
                &value[1..value.len() - 1]
            } else {
                return Err(fail(ConfigErrorKind::UnterminatedQuote));
            }
        } else {
            value
        };

        if config.insert(key.to_string(), value.to_string()).is_some() {
            return Err(fail(ConfigErrorKind::DuplicateKey));
        }
    }

    Ok(config)
}

/// Возвращает значение ключа как срез, живущий столько же, сколько карта.
pub fn get_str<'a>(config: &'a BTreeMap<String, String>, key: &str) -> Option<&'a str> {
    config.get(key).map(String::as_str)
}
