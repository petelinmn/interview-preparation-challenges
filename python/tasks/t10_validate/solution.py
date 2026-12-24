"""
РЕШЕНИЕ задачи 10. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: нужна ли JSON Schema (jsonschema), приведение типов,
локализованные сообщения.

Разбор.
  - bool — подкласс int, поэтому isinstance(True, int) истинно: для int-полей
    bool отсекаем явно.
  - Накопление ошибок в список даёт пользователю API все проблемы за один
    запрос; исключение на первой ошибке заставляет чинить по одной.
  - Рекурсия по schema/items переиспользует одну функцию _check, путь
    передаётся строкой.
  - Если тип неверный, остальные проверки бессмысленны (сравнение str с int
    даёт TypeError) — выходим из проверки поля.
  - min/max для строк и списков относятся к длине, для чисел — к значению.

Что спрашивают дальше: как это сделать декларативно через dataclass/pydantic,
как добавить пользовательские валидаторы.
"""


def _type_ok(value, expected):
    if expected is bool:
        return isinstance(value, bool)
    if expected is int:
        return isinstance(value, int) and not isinstance(value, bool)
    if expected is float:
        return isinstance(value, (int, float)) and not isinstance(value, bool)
    return isinstance(value, expected)


def _check(value, rule, path, errors):
    expected = rule.get("type")
    if expected is not None and not _type_ok(value, expected):
        errors.append(f"{path}: expected {expected.__name__}")
        return
    measure = len(value) if isinstance(value, (str, list)) else value
    if isinstance(measure, (int, float)) and not isinstance(measure, bool):
        if "min" in rule and measure < rule["min"]:
            errors.append(f"{path}: must be >= {rule['min']}")
        if "max" in rule and measure > rule["max"]:
            errors.append(f"{path}: must be <= {rule['max']}")
    if "choices" in rule and value not in rule["choices"]:
        errors.append(f"{path}: must be one of {list(rule['choices'])!r}")
    if "items" in rule and isinstance(value, list):
        for index, item in enumerate(value):
            _check(item, rule["items"], f"{path}[{index}]", errors)
    if "schema" in rule and isinstance(value, dict):
        _check_dict(value, rule["schema"], path + ".", errors)


def _check_dict(data, schema, prefix, errors):
    for name, rule in schema.items():
        if name not in data:
            if rule.get("required"):
                errors.append(f"{prefix}{name}: required")
            continue
        _check(data[name], rule, f"{prefix}{name}", errors)
    for name in data:
        if name not in schema:
            errors.append(f"{prefix}{name}: unknown field")


def validate(data, schema):
    if not isinstance(data, dict):
        return ["$: expected dict"]
    errors = []
    _check_dict(data, schema, "", errors)
    return errors
