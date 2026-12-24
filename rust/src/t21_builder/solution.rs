use std::collections::HashSet;
use std::time::Duration;

// ============================================================================
// РЕШЕНИЕ задачи 21. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: нужен ли typestate, переиспользуется ли билдер, какие
// ошибки собирать (первую или все), нужна ли валидация URL по RFC.
//
// Разбор.
//   - Builder по значению (self -> Self): цепочка читается как конвейер, а
//     собранный Request забирает поля без клонирования. Минус — билдер нельзя
//     использовать повторно без Clone. Вариант &mut self -> &mut Self удобен,
//     когда билдер живёт в переменной и собирается по условиям (if ... { b.x() }).
//   - impl Into<String> принимает и &str, и String без лишних аллокаций со
//     стороны вызывающего.
//   - Все инварианты проверяются в ОДНОМ месте — build(). Порядок проверок
//     зафиксирован условием, иначе на «плохом во всём» запросе ошибка
//     зависела бы от случайной реализации.
//   - Заголовки нечувствительны к регистру (RFC 9110): храним нижний регистр
//     и дубликаты ищем через HashSet нормализованных имён.
//   - Content-Length добавляется автоматически — типичная «умная» мелочь
//     билдера; но не затираем явно заданный.
//   - Typestate: RequestBuilder<NoUrl> -> .url() -> RequestBuilder<HasUrl>, у
//     которого есть build(); MissingUrl становится невозможным. Ценой
//     усложнения типов; для необязательных полей обычно избыточно.
//
// Что обычно спрашивают дальше:
//   - Крейт typed-builder / derive_builder, Default и struct update syntax,
//     паттерн newtype для проверенных значений (Url).
// ============================================================================

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Method {
    Get,
    Post,
    Put,
    Delete,
}

#[derive(Debug, PartialEq, Eq)]
pub enum BuildError {
    MissingUrl,
    InvalidUrl(String),
    EmptyHeaderName,
    DuplicateHeader(String),
    BodyNotAllowed(Method),
    TooManyRetries(u8),
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Request {
    pub method: Method,
    pub url: String,
    pub headers: Vec<(String, String)>,
    pub body: Option<Vec<u8>>,
    pub timeout: Duration,
    pub retries: u8,
}

impl Request {
    pub fn header(&self, name: &str) -> Option<&str> {
        let name = name.to_ascii_lowercase();
        self.headers
            .iter()
            .find(|(n, _)| *n == name)
            .map(|(_, v)| v.as_str())
    }
}

pub struct RequestBuilder {
    method: Method,
    url: Option<String>,
    headers: Vec<(String, String)>,
    body: Option<Vec<u8>>,
    timeout: Duration,
    retries: u8,
}

impl RequestBuilder {
    pub fn new(method: Method) -> Self {
        RequestBuilder {
            method,
            url: None,
            headers: Vec::new(),
            body: None,
            timeout: Duration::from_secs(30),
            retries: 0,
        }
    }

    pub fn url(mut self, url: impl Into<String>) -> Self {
        self.url = Some(url.into());
        self
    }

    pub fn header(mut self, name: impl Into<String>, value: impl Into<String>) -> Self {
        self.headers.push((name.into(), value.into()));
        self
    }

    pub fn body(mut self, body: impl Into<Vec<u8>>) -> Self {
        self.body = Some(body.into());
        self
    }

    pub fn timeout(mut self, timeout: Duration) -> Self {
        self.timeout = timeout;
        self
    }

    pub fn retries(mut self, retries: u8) -> Self {
        self.retries = retries;
        self
    }

    pub fn build(self) -> Result<Request, BuildError> {
        let url = self.url.ok_or(BuildError::MissingUrl)?;
        let rest = url
            .strip_prefix("http://")
            .or_else(|| url.strip_prefix("https://"));
        if rest.is_none_or(|r| r.is_empty()) {
            return Err(BuildError::InvalidUrl(url));
        }

        let mut seen = HashSet::new();
        let mut headers = Vec::with_capacity(self.headers.len() + 1);
        for (name, value) in self.headers {
            let name = name.trim().to_ascii_lowercase();
            if name.is_empty() {
                return Err(BuildError::EmptyHeaderName);
            }
            if !seen.insert(name.clone()) {
                return Err(BuildError::DuplicateHeader(name));
            }
            headers.push((name, value.trim().to_string()));
        }

        if self.body.is_some() && matches!(self.method, Method::Get | Method::Delete) {
            return Err(BuildError::BodyNotAllowed(self.method));
        }
        if self.retries > 5 {
            return Err(BuildError::TooManyRetries(self.retries));
        }
        if let Some(body) = &self.body {
            if !seen.contains("content-length") {
                headers.push(("content-length".to_string(), body.len().to_string()));
            }
        }
        Ok(Request {
            method: self.method,
            url,
            headers,
            body: self.body,
            timeout: self.timeout,
            retries: self.retries,
        })
    }
}
