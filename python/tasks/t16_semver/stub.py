"""
Задача 16: сравнение версий и протоколы сравнения

Контекст. Менеджер пакетов должен упорядочивать версии вида 1.2.3,
1.2.3-beta.1 и выбирать подходящие по ограничениям.

Требования:
  1. Version.parse(text) -> Version: формат MAJOR.MINOR.PATCH[-PRERELEASE],
     числа без ведущих нулей (кроме самого 0); неверный формат -> ValueError.
     prerelease — идентификаторы через точку ("beta.1"); пустые идентификаторы
     недопустимы. Версия без префикса "v": "v1.0.0" -> ValueError.
  2. Version — неизменяемая, хэшируемая, поддерживает ==, <, <=, >, >=
     (functools.total_ordering или dataclass(order=...) с нужным ключом).
     Правила semver: сравниваются MAJOR, MINOR, PATCH числами; версия с
     prerelease МЕНЬШЕ той же без prerelease (1.0.0-rc.1 < 1.0.0);
     prerelease сравниваются по идентификаторам слева направо: числовые — как
     числа, строковые — лексикографически; числовой идентификатор меньше
     строкового; при равных общих частях короче — меньше (alpha < alpha.1).
  3. str(version) возвращает исходную нормализованную запись.
  4. satisfies(version, constraint) -> bool для ограничений вида ">=1.2.0",
     "<2.0.0", "==1.4.2", "^1.2.3" (>=1.2.3 и <2.0.0; для major 0: ^0.2.3 =
     >=0.2.3 <0.3.0), "~1.2.3" (>=1.2.3 и <1.3.0). Несколько ограничений через
     запятую — все должны выполняться ("<2.0.0,>=1.0.0"). Неизвестный синтаксис
     -> ValueError.
  5. latest(versions, constraint=None, include_prerelease=False) -> Version | None:
     наибольшая подходящая версия (prerelease исключаются, если не включены).

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Полный semver или упрощённый?
    Build-метаданные "+build"? Как PEP 440 отличается от semver?)
  - Почему нельзя сравнивать версии как строки ("1.10.0" < "1.9.0")?
  - Зачем __hash__ согласован с __eq__?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t16

Подсказки:
  1. Ключ сравнения: (major, minor, patch, не_prerelease, [(тип, значение)...]).
  2. total_ordering достаточно __eq__ и __lt__.
"""


class Version:
    @classmethod
    def parse(cls, text):
        raise NotImplementedError


def satisfies(version, constraint):
    raise NotImplementedError


def latest(versions, constraint=None, include_prerelease=False):
    raise NotImplementedError
