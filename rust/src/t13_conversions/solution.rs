use std::fmt;
use std::num::ParseIntError;

// ============================================================================
// РЕШЕНИЕ задачи 13. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: thiserror/anyhow (на практике), URL-крейт вместо ручного
// разбора, нужны ли все ошибки сразу.
//
// Разбор.
//   - Newtype Port(u16) переносит инвариант («порт валиден») в тип:
//     функция, принимающая Port, не проверяет диапазон повторно.
//   - From<E1> for E2 нужен оператору ?: он вызывает From::from на ошибке,
//     поэтому parse::<u32>()? внутри функции с Result<_, ConfigError> «просто
//     работает». TryFrom — для преобразований, которые могут не получиться.
//   - source() у Error возвращает причину: цепочку ошибок печатают в цикле
//     (error.source()).
//   - FromStr даёт str::parse::<Config>(): идиоматичный способ «строка -> тип».
//   - Значения по умолчанию проставляются до чтения параметров; повтор ключа
//     ловим множеством уже виденных.
//   - parse_all возвращает номер строки: enumerate() по lines(), пустые
//     пропускаем, но НЕ сбиваем нумерацию — поэтому enumerate до фильтра.
//
// Что обычно спрашивают дальше:
//   - thiserror (derive Error), anyhow::Context, Box<dyn Error>.
//   - Как собрать ВСЕ ошибки, а не первую (Result<Vec<_>, Vec<_>>).
// ============================================================================

use std::collections::HashSet;

#[derive(Debug, PartialEq, Clone, Copy)]
pub struct Port(pub u16);

#[derive(Debug, PartialEq)]
pub struct Config {
    pub host: String,
    pub port: Port,
    pub timeout_secs: u64,
    pub retries: u32,
}

#[derive(Debug, PartialEq)]
pub enum ConfigError {
    MissingPort,
    EmptyHost,
    PortRange(u32),
    UnknownParam(String),
    DuplicateParam(String),
    MalformedParam(String),
    BadNumber(ParseIntError),
}

impl fmt::Display for ConfigError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        match self {
            ConfigError::MissingPort => write!(f, "missing port"),
            ConfigError::EmptyHost => write!(f, "empty host"),
            ConfigError::PortRange(v) => write!(f, "port out of range: {v}"),
            ConfigError::UnknownParam(k) => write!(f, "unknown parameter: {k}"),
            ConfigError::DuplicateParam(k) => write!(f, "duplicate parameter: {k}"),
            ConfigError::MalformedParam(p) => write!(f, "malformed parameter: {p}"),
            ConfigError::BadNumber(e) => write!(f, "bad number: {e}"),
        }
    }
}

impl std::error::Error for ConfigError {
    fn source(&self) -> Option<&(dyn std::error::Error + 'static)> {
        match self {
            ConfigError::BadNumber(e) => Some(e),
            _ => None,
        }
    }
}

impl From<ParseIntError> for ConfigError {
    fn from(error: ParseIntError) -> Self {
        ConfigError::BadNumber(error)
    }
}

impl TryFrom<u32> for Port {
    type Error = ConfigError;
    fn try_from(value: u32) -> Result<Port, ConfigError> {
        match u16::try_from(value) {
            Ok(port) if port != 0 => Ok(Port(port)),
            _ => Err(ConfigError::PortRange(value)),
        }
    }
}

impl fmt::Display for Port {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        write!(f, "{}", self.0)
    }
}

impl std::str::FromStr for Config {
    type Err = ConfigError;
    fn from_str(s: &str) -> Result<Config, ConfigError> {
        let (address, query) = match s.split_once('?') {
            Some((address, query)) => (address, Some(query)),
            None => (s, None),
        };
        let (host, port) = address.split_once(':').ok_or(ConfigError::MissingPort)?;
        if host.is_empty() {
            return Err(ConfigError::EmptyHost);
        }
        let port = Port::try_from(port.parse::<u32>()?)?;
        let mut config = Config {
            host: host.to_string(),
            port,
            timeout_secs: 30,
            retries: 3,
        };

        let mut seen = HashSet::new();
        for pair in query.into_iter().flat_map(|q| q.split('&')) {
            let (key, value) = pair
                .split_once('=')
                .ok_or_else(|| ConfigError::MalformedParam(pair.to_string()))?;
            if !seen.insert(key) {
                return Err(ConfigError::DuplicateParam(key.to_string()));
            }
            match key {
                "timeout" => config.timeout_secs = value.parse()?,
                "retries" => config.retries = value.parse()?,
                _ => return Err(ConfigError::UnknownParam(key.to_string())),
            }
        }
        Ok(config)
    }
}

pub fn parse_all(lines: &str) -> Result<Vec<Config>, (usize, ConfigError)> {
    let mut configs = Vec::new();
    for (index, line) in lines.lines().enumerate() {
        if line.trim().is_empty() {
            continue;
        }
        configs.push(line.trim().parse().map_err(|e| (index + 1, e))?);
    }
    Ok(configs)
}
