"""
РЕШЕНИЕ задачи 26. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: слияние списков, ключи с точкой, циклы, порядок ключей.

Разбор.
  - Результат слияния не должен делиться изменяемыми объектами с входом, иначе
    правка результата испортит исходную конфигурацию. deepcopy на значениях,
    которые берём «как есть».
  - None как «удалить ключ» — удобное соглашение (как в JSON Merge Patch,
    RFC 7396), но означает, что None нельзя хранить значением; это стоит
    оговорить.
  - diff рекурсивен и работает по ключам: added = new - old, removed = old - new,
    для общих ключей — либо рекурсия (оба dict), либо сравнение значений.
  - Путь через точку ломается, если в ключах есть точки; надёжнее кортежи путей.
  - apply_diff: сначала удаляем removed, затем ставим added и changed; round
    trip apply(old, diff(old, new)) == new — отличное свойство для теста.
  - Пустой вложенный dict после удаления всех ключей остаётся: это осознанный
    выбор, обсудите.

Что спрашивают дальше: JSON Patch (RFC 6902), diff списков (LCS), версионирование
конфигураций, свойство-тесты (hypothesis).
"""
import copy

_MISSING = object()


def deep_merge(base, override):
    result = copy.deepcopy(base)
    for key, value in override.items():
        if value is None:
            result.pop(key, None)
        elif isinstance(value, dict) and isinstance(result.get(key), dict):
            result[key] = deep_merge(result[key], value)
        else:
            result[key] = copy.deepcopy(value)
    return result


def diff(old, new):
    out = {"added": {}, "removed": {}, "changed": {}}

    def walk(a, b, prefix):
        for key in a.keys() | b.keys():
            path = f"{prefix}{key}"
            if key not in a:
                out["added"][path] = copy.deepcopy(b[key])
            elif key not in b:
                out["removed"][path] = copy.deepcopy(a[key])
            elif isinstance(a[key], dict) and isinstance(b[key], dict):
                walk(a[key], b[key], path + ".")
            elif a[key] != b[key] or type(a[key]) is not type(b[key]):
                out["changed"][path] = (copy.deepcopy(a[key]), copy.deepcopy(b[key]))

    walk(old, new, "")
    return out


def get_path(d, path, default=None):
    current = d
    for part in path.split("."):
        if not isinstance(current, dict) or part not in current:
            return default
        current = current[part]
    return current


def set_path(d, path, value):
    *parents, last = path.split(".")
    current = d
    for part in parents:
        current = current.setdefault(part, {})
        if not isinstance(current, dict):
            raise TypeError(f"{part} is not a dict")
    current[last] = value


def _delete_path(d, path):
    *parents, last = path.split(".")
    current = d
    for part in parents:
        current = current.get(part)
        if not isinstance(current, dict):
            return
    current.pop(last, None)


def apply_diff(old, d):
    result = copy.deepcopy(old)
    for path in d["removed"]:
        _delete_path(result, path)
    for path, value in d["added"].items():
        set_path(result, path, copy.deepcopy(value))
    for path, (_, new_value) in d["changed"].items():
        set_path(result, path, copy.deepcopy(new_value))
    return result
