use std::cmp::Ordering;
use std::fmt;
use std::str::FromStr;

// ============================================================================
// Задача 19: семантические версии — разбор, порядок, совместимость
// ============================================================================
//
// Контекст. Менеджер пакетов должен понимать «1.4.0-rc.1», сравнивать версии
// и отвечать, подходит ли версия под требование «^1.2.3».
//
// Требования (Version):
//   1. FromStr: "MAJOR.MINOR.PATCH" с необязательным пререлизом "-ident.ident"
//      и необязательными метаданными сборки "+build" (метаданные ИГНОРИРУЮТСЯ
//      и не участвуют ни в сравнении, ни в Display).
//      Числа — u64 без ведущих нулей ("01" — ошибка, "0" — можно).
//      Идентификатор пререлиза: [0-9A-Za-z-]+; чисто цифровой — число (без
//      ведущих нулей), иначе строка.
//   2. Ошибки ParseError: Empty (пустая строка), WrongFormat (не три числа
//      через точку, лишние точки, пустой идентификатор), BadNumber (не число /
//      переполнение u64), LeadingZero (число с ведущим нулём),
//      BadIdentifier (недопустимый символ в пререлизе).
//   3. Display: "1.2.3" или "1.2.3-alpha.1" (без метаданных).
//   4. Порядок (Ord) по правилам SemVer: сравниваем major, minor, patch;
//      версия с пререлизом МЕНЬШЕ той же без пререлиза; пререлизы сравниваются
//      по идентификаторам слева направо: числовые < буквенные, числовые —
//      по значению, буквенные — лексикографически (ASCII), более короткий
//      набор меньше, если все общие равны.
//      PartialEq/Eq должны быть согласованы с Ord.
//   5. bump_major(&self)/bump_minor/bump_patch -> Version: следующая версия
//      без пререлиза (1.2.3-rc.1 -> bump_patch даёт 1.2.3? Нет: bump_patch
//      от версии с пререлизом отбрасывает пререлиз и ОСТАВЛЯЕТ patch, т.е.
//      1.2.3-rc.1 -> 1.2.3; у обычной версии увеличивает patch на 1.
//      bump_minor/bump_major всегда увеличивают поле и обнуляют младшие).
//   6. matches_caret(&self, req: &Version) -> bool: версия self подходит под
//      "^req": self >= req, и при req.major > 0 совпадает major; при major == 0 —
//      совпадают major и minor. Версии с пререлизом НЕ подходят, если у req
//      нет пререлиза.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Поддерживать ли диапазоны «>=1 <2»?
//     Строгий или либеральный разбор?)
//   - Почему нельзя вывести Ord автоматически (пререлиз и метаданные)?
//   - Почему порядок Numeric < Alpha можно получить из порядка вариантов enum?
//
// Проверка:  cargo test t19_semver
//            cargo test --features solution t19_semver   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Сначала split_once('+') и отбрось метаданные, затем split_once('-')
//      (первый дефис: идентификаторы могут содержать дефисы дальше).
//   2. enum Ident { Numeric(u64), Alpha(String) } с #[derive(PartialOrd, Ord)].
// ============================================================================

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum ParseError {
    Empty,
    WrongFormat,
    BadNumber,
    LeadingZero,
    BadIdentifier,
}

#[derive(Debug, Clone)]
pub struct Version {
    // TODO: поля
}

impl FromStr for Version {
    type Err = ParseError;

    fn from_str(_s: &str) -> Result<Self, Self::Err> {
        todo!()
    }
}

impl fmt::Display for Version {
    fn fmt(&self, _f: &mut fmt::Formatter<'_>) -> fmt::Result {
        todo!()
    }
}

impl PartialEq for Version {
    fn eq(&self, _other: &Self) -> bool {
        todo!()
    }
}

impl Eq for Version {}

impl PartialOrd for Version {
    fn partial_cmp(&self, other: &Self) -> Option<Ordering> {
        Some(self.cmp(other))
    }
}

impl Ord for Version {
    fn cmp(&self, _other: &Self) -> Ordering {
        todo!()
    }
}

impl Version {
    pub fn bump_major(&self) -> Version {
        todo!()
    }

    pub fn bump_minor(&self) -> Version {
        todo!()
    }

    pub fn bump_patch(&self) -> Version {
        todo!()
    }

    pub fn matches_caret(&self, _req: &Version) -> bool {
        todo!()
    }
}
