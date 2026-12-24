use std::fmt;
use std::num::ParseIntError;

// ============================================================================
// Задача 13: From, TryFrom, FromStr и оператор ? с преобразованием ошибок
// ============================================================================
//
// Контекст. Конфигурация сервера приходит строкой "host:port?timeout=30&retries=3".
// Нужно разобрать её в типизированную структуру и красиво сообщать об ошибках.
//
// Требования:
//   1. Port(u16) — newtype: TryFrom<u32> (0 и > 65535 -> ConfigError::PortRange(value)),
//      Display как число.
//   2. Config { host: String, port: Port, timeout_secs: u64, retries: u32 }.
//      Значения по умолчанию, если параметров нет: timeout_secs = 30, retries = 3.
//   3. impl FromStr for Config. Формат: "host:port" [ "?" "key=value" {"&" "key=value"} ].
//      host — непустая строка без ':' и '?'. Неизвестный ключ -> UnknownParam(ключ);
//      повтор ключа -> DuplicateParam(ключ); параметр без '=' -> MalformedParam(текст).
//   4. ConfigError (enum): MissingPort, EmptyHost, PortRange(u32), UnknownParam(String),
//      DuplicateParam(String), MalformedParam(String), BadNumber(ParseIntError).
//      Реализуй Display, std::error::Error (с source() для BadNumber) и
//      From<ParseIntError> for ConfigError — чтобы `?` на parse::<T>() работал сам.
//   5. fn parse_all(lines: &str) -> Result<Vec<Config>, (usize, ConfigError)>: по строке
//      на конфиг, пустые строки пропускаются; ошибка возвращается с НОМЕРОМ
//      строки (с 1, считая пустые строки).
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (anyhow/thiserror — std-only здесь; URL-
//      крейт вместо ручного разбора?)
//   - Чем From отличается от TryFrom? Когда оператор ? вызывает From?
//   - Что такое newtype и зачем Port(u16), а не просто u16?
//   - Что значит Box<dyn Error + Send + Sync> и source()?
//
// Проверка:  cargo test t13_conversions
//            cargo test --features solution t13_conversions   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. split_once('?'), затем split_once(':') для host/port.
//   2. "x".parse::<u32>()? сам превращается в ConfigError через From.
// ============================================================================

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
        todo!()
    }
}

impl std::error::Error for ConfigError {}

impl From<ParseIntError> for ConfigError {
    fn from(error: ParseIntError) -> Self {
        todo!()
    }
}

impl TryFrom<u32> for Port {
    type Error = ConfigError;
    fn try_from(value: u32) -> Result<Port, ConfigError> {
        todo!()
    }
}

impl fmt::Display for Port {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        todo!()
    }
}

impl std::str::FromStr for Config {
    type Err = ConfigError;
    fn from_str(s: &str) -> Result<Config, ConfigError> {
        todo!()
    }
}

pub fn parse_all(lines: &str) -> Result<Vec<Config>, (usize, ConfigError)> {
    todo!()
}
