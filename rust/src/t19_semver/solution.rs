use std::cmp::Ordering;
use std::fmt;
use std::str::FromStr;

// ============================================================================
// РЕШЕНИЕ задачи 19. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: строгий или либеральный разбор, диапазоны и операторы
// (>=, ~, ^, *), как обращаться с метаданными сборки.
//
// Разбор.
//   - Разбор по частям: отрезаем «+build» (игнорируем), затем по ПЕРВОМУ «-»
//     отделяем пререлиз (в самих идентификаторах дефисы допустимы), затем
//     три числа через точку. Каждое число проверяем отдельно: пустое/не цифры —
//     BadNumber, ведущий ноль — LeadingZero, переполнение u64 — BadNumber.
//   - Ident { Numeric(u64), Alpha(String) } с derive(Ord): варианты сравниваются
//     по порядку объявления, значит Numeric < Alpha — ровно как требует
//     SemVer. Внутри Numeric — по значению, Alpha — лексикографически.
//   - Vec<Ident> сравнивается лексикографически, а более короткий префикс
//     меньше — тоже по правилам SemVer. Но пустой пререлиз — особый случай:
//     «1.0.0» БОЛЬШЕ «1.0.0-rc.1», хотя пустой вектор «меньше». Поэтому
//     Ord ручной: сначала числа, потом правило про пустоту.
//   - Eq согласован с Ord (строится на cmp), метаданные в нём не участвуют, а
//     значит «1.0.0+a» == «1.0.0+b». Выводить PartialEq через derive было бы
//     ошибкой, если бы мы хранили метаданные.
//   - bump_patch у пререлиза отбрасывает пререлиз: 1.2.3-rc.1 — это ПЕРЕД
//     1.2.3, поэтому «следующий релиз» — сам 1.2.3.
//   - Caret: ^1.2.3 := >=1.2.3, <2.0.0; ^0.2.3 := >=0.2.3, <0.3.0.
//
// Что обычно спрашивают дальше:
//   - Полный парсер требований (VersionReq), разрешение зависимостей (SAT/PubGrub),
//     крейт semver.
// ============================================================================

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum ParseError {
    Empty,
    WrongFormat,
    BadNumber,
    LeadingZero,
    BadIdentifier,
}

#[derive(Debug, Clone, PartialEq, Eq, PartialOrd, Ord)]
enum Ident {
    Numeric(u64),
    Alpha(String),
}

#[derive(Debug, Clone)]
pub struct Version {
    major: u64,
    minor: u64,
    patch: u64,
    pre: Vec<Ident>,
}

fn parse_number(s: &str) -> Result<u64, ParseError> {
    if s.is_empty() || !s.bytes().all(|b| b.is_ascii_digit()) {
        return Err(ParseError::BadNumber);
    }
    if s.len() > 1 && s.starts_with('0') {
        return Err(ParseError::LeadingZero);
    }
    s.parse().map_err(|_| ParseError::BadNumber)
}

fn parse_ident(s: &str) -> Result<Ident, ParseError> {
    if s.is_empty() {
        return Err(ParseError::WrongFormat);
    }
    if !s.bytes().all(|b| b.is_ascii_alphanumeric() || b == b'-') {
        return Err(ParseError::BadIdentifier);
    }
    if s.bytes().all(|b| b.is_ascii_digit()) {
        return parse_number(s).map(Ident::Numeric);
    }
    Ok(Ident::Alpha(s.to_string()))
}

impl FromStr for Version {
    type Err = ParseError;

    fn from_str(s: &str) -> Result<Self, Self::Err> {
        if s.is_empty() {
            return Err(ParseError::Empty);
        }
        let s = s.split_once('+').map_or(s, |(core, _)| core);
        let (core, pre) = match s.split_once('-') {
            Some((core, pre)) => (core, Some(pre)),
            None => (s, None),
        };
        let parts: Vec<&str> = core.split('.').collect();
        if parts.len() != 3 {
            return Err(ParseError::WrongFormat);
        }
        let major = parse_number(parts[0])?;
        let minor = parse_number(parts[1])?;
        let patch = parse_number(parts[2])?;
        let pre = match pre {
            None => Vec::new(),
            Some(p) => p.split('.').map(parse_ident).collect::<Result<_, _>>()?,
        };
        Ok(Version {
            major,
            minor,
            patch,
            pre,
        })
    }
}

impl fmt::Display for Version {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        write!(f, "{}.{}.{}", self.major, self.minor, self.patch)?;
        if !self.pre.is_empty() {
            let parts: Vec<String> = self
                .pre
                .iter()
                .map(|i| match i {
                    Ident::Numeric(n) => n.to_string(),
                    Ident::Alpha(a) => a.clone(),
                })
                .collect();
            write!(f, "-{}", parts.join("."))?;
        }
        Ok(())
    }
}

impl PartialEq for Version {
    fn eq(&self, other: &Self) -> bool {
        self.cmp(other) == Ordering::Equal
    }
}

impl Eq for Version {}

impl PartialOrd for Version {
    fn partial_cmp(&self, other: &Self) -> Option<Ordering> {
        Some(self.cmp(other))
    }
}

impl Ord for Version {
    fn cmp(&self, other: &Self) -> Ordering {
        (self.major, self.minor, self.patch)
            .cmp(&(other.major, other.minor, other.patch))
            .then_with(|| match (self.pre.is_empty(), other.pre.is_empty()) {
                (true, true) => Ordering::Equal,
                (true, false) => Ordering::Greater,
                (false, true) => Ordering::Less,
                (false, false) => self.pre.cmp(&other.pre),
            })
    }
}

impl Version {
    pub fn bump_major(&self) -> Version {
        Version {
            major: self.major + 1,
            minor: 0,
            patch: 0,
            pre: Vec::new(),
        }
    }

    pub fn bump_minor(&self) -> Version {
        Version {
            major: self.major,
            minor: self.minor + 1,
            patch: 0,
            pre: Vec::new(),
        }
    }

    pub fn bump_patch(&self) -> Version {
        Version {
            major: self.major,
            minor: self.minor,
            patch: if self.pre.is_empty() {
                self.patch + 1
            } else {
                self.patch
            },
            pre: Vec::new(),
        }
    }

    pub fn matches_caret(&self, req: &Version) -> bool {
        if self < req {
            return false;
        }
        if !self.pre.is_empty() && req.pre.is_empty() {
            return false;
        }
        if req.major > 0 {
            self.major == req.major
        } else {
            self.major == req.major && self.minor == req.minor
        }
    }
}
