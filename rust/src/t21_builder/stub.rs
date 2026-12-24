use std::time::Duration;

// ============================================================================
// Задача 21: паттерн Builder для HTTP-запроса с валидацией
// ============================================================================
//
// Контекст. У запроса много необязательных параметров. Конструктор с десятью
// аргументами неудобен, а «недособранный» запрос не должен существовать:
// build() обязан проверять инварианты и возвращать Result.
//
// Требования:
//   1. Method { Get, Post, Put, Delete }; RequestBuilder::new(method).
//   2. Цепочка по значению (self -> Self): url(impl Into<String>),
//      header(name, value: impl Into<String>), body(impl Into<Vec<u8>>),
//      timeout(Duration), retries(u8).
//   3. build(self) -> Result<Request, BuildError>. Проверки В ЭТОМ ПОРЯДКЕ:
//        - url не задан -> MissingUrl; не начинается с "http://" или
//          "https://" либо после схемы пусто -> InvalidUrl(url);
//        - имя заголовка пустое (после trim) -> EmptyHeaderName;
//        - имя встречается дважды (без учёта регистра) -> DuplicateHeader(имя
//          в нижнем регистре);
//        - тело у GET/DELETE -> BodyNotAllowed(method);
//        - retries > 5 -> TooManyRetries(n).
//   4. Значения по умолчанию: timeout 30 с, retries 0, тело None.
//   5. Имена заголовков хранятся в нижнем регистре, значения — как даны (trim
//      по краям). Если задано тело и нет content-length, build добавляет его
//      автоматически (длина тела в байтах, строкой).
//   6. Request::header(&self, name) -> Option<&str> — поиск без учёта регистра.
//   7. Билдер можно создать «по умолчанию»: RequestBuilder::new(Method::Get)
//      не требует никаких параметров, кроме url при build.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Нужно ли защитить от недособранного
//     объекта на уровне типов — typestate? Билдер одноразовый или
//     переиспользуемый?)
//   - self -> Self против &mut self -> &mut Self: когда какой?
//   - Зачем impl Into<String>, а не &str?
//   - Как typestate-билдер превращает MissingUrl из ошибки времени
//     выполнения в ошибку компиляции?
//
// Проверка:  cargo test t21_builder
//            cargo test --features solution t21_builder   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. В билдере храни url: Option<String> и headers: Vec<(String, String)>.
//   2. Дубликаты: HashSet имён в нижнем регистре, insert возвращает false.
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
    pub fn header(&self, _name: &str) -> Option<&str> {
        todo!()
    }
}

pub struct RequestBuilder {
    // TODO: поля
}

impl RequestBuilder {
    pub fn new(_method: Method) -> Self {
        todo!()
    }

    pub fn url(self, _url: impl Into<String>) -> Self {
        todo!()
    }

    pub fn header(self, _name: impl Into<String>, _value: impl Into<String>) -> Self {
        todo!()
    }

    pub fn body(self, _body: impl Into<Vec<u8>>) -> Self {
        todo!()
    }

    pub fn timeout(self, _timeout: Duration) -> Self {
        todo!()
    }

    pub fn retries(self, _retries: u8) -> Self {
        todo!()
    }

    pub fn build(self) -> Result<Request, BuildError> {
        todo!()
    }
}
