"""
РЕШЕНИЕ задачи 7. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: циклические ссылки? ограничение глубины? порядок ключей?

Разбор.
  - Строка — итерируемый объект из строк длины 1, поэтому наивная проверка
    «итерируемый» уходит в бесконечную рекурсию. Явно исключаем str и bytes.
  - Лимит рекурсии CPython ~1000: на глубоком вложении рекурсивный flatten
    упадёт. Итеративная версия держит стек итераторов в куче.
  - flatten_dict: пустой словарь — это «лист», иначе он бесследно пропал бы и
    обратная операция не восстановила структуру.
  - unflatten: два конфликтующих пути ("a" и "a.b") не могут быть в одном
    словаре — сообщаем ValueError, а не молча затираем.

Что спрашивают дальше: как защититься от циклов (множество id), как сделать
потоково (yield), разворот с индексами списков (a.0.b).
"""


def flatten(items):
    result = []
    stack = [iter(items)]
    while stack:
        for item in stack[-1]:
            if isinstance(item, (list, tuple)):
                stack.append(iter(item))
                break
            result.append(item)
        else:
            stack.pop()
    return result


def flatten_dict(d, sep="."):
    result = {}

    def walk(node, prefix):
        for key, value in node.items():
            path = f"{prefix}{sep}{key}" if prefix else str(key)
            if isinstance(value, dict) and value:
                walk(value, path)
            else:
                result[path] = value

    walk(d, "")
    return result


def unflatten_dict(d, sep="."):
    result = {}
    for path, value in d.items():
        parts = path.split(sep)
        node = result
        for part in parts[:-1]:
            node = node.setdefault(part, {})
            if not isinstance(node, dict):
                raise ValueError(f"conflict at {path}")
        last = parts[-1]
        if last in node:
            raise ValueError(f"conflict at {path}")
        node[last] = value
    return result
