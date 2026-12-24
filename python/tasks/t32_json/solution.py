"""
РЕШЕНИЕ задачи 32. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: версии схемы, часовые пояса, pydantic/marshmallow,
большие объёмы (потоковая запись).

Разбор.
  - json.dumps вызывает default(o) ТОЛЬКО для типов, которых не знает; всё
    известное (dict, list, str, int, float, bool, None) сериализуется сам.
    Поэтому default — цепочка проверок на наши типы и TypeError в конце.
  - Decimal — строкой: float теряет точность, а JSON-числа разбираются как
    float у большинства клиентов.
  - Множества неупорядочены; для детерминированного вывода сортируем
    (иначе diff в логах и тестах «плавает»).
  - dataclass -> поля: asdict сам рекурсивен по dataclass/list/dict, а остальное
    (Decimal, datetime) уйдёт обратно в default.
  - Разбор — явный: загрузили dict, достали поля, привели типы, поймали
    ошибки преобразования и превратили в ValueError с понятным текстом.
  - Циклические ссылки: json.dumps сам бросит ValueError("Circular reference").
  - Часовые пояса: datetime.fromisoformat принимает смещения; «наивные» и
    «осведомлённые» значения нельзя сравнивать.

Что спрашивают дальше: orjson, потоковый JSON (ijson), JSON Schema, версионирование.
"""
import base64
import dataclasses
import enum
import json
import pathlib
from dataclasses import dataclass
from datetime import date, datetime
from decimal import Decimal, InvalidOperation


@dataclass(frozen=True)
class Event:
    type: str
    at: datetime
    amount: Decimal = Decimal("0")
    tags: tuple = ()


def _default(obj):
    if isinstance(obj, (datetime, date)):
        return obj.isoformat()
    if isinstance(obj, Decimal):
        return str(obj)
    if isinstance(obj, (set, frozenset)):
        try:
            return sorted(obj)
        except TypeError:
            return sorted(obj, key=repr)
    if dataclasses.is_dataclass(obj) and not isinstance(obj, type):
        return {f.name: getattr(obj, f.name) for f in dataclasses.fields(obj)}
    if isinstance(obj, enum.Enum):
        return obj.value
    if isinstance(obj, bytes):
        return base64.b64encode(obj).decode("ascii")
    if isinstance(obj, pathlib.PurePath):
        return str(obj)
    if hasattr(obj, "to_json"):
        return obj.to_json()
    raise TypeError(f"Object of type {type(obj).__name__} is not serializable")


def dumps(obj, **kwargs):
    kwargs.setdefault("sort_keys", True)
    kwargs.setdefault("ensure_ascii", False)
    kwargs.setdefault("default", _default)
    return json.dumps(obj, **kwargs)


def loads_event(text):
    try:
        data = json.loads(text)
    except json.JSONDecodeError as error:
        raise ValueError(f"invalid json: {error}") from error
    if not isinstance(data, dict):
        raise ValueError("event must be an object")
    for field in ("type", "at"):
        if field not in data:
            raise ValueError(f"missing field: {field}")
    try:
        at = datetime.fromisoformat(data["at"])
        amount = Decimal(str(data.get("amount", "0")))
    except (ValueError, TypeError, InvalidOperation) as error:
        raise ValueError(f"invalid value: {error}") from error
    return Event(str(data["type"]), at, amount, tuple(data.get("tags", ())))
