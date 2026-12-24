"""
РЕШЕНИЕ задачи 23. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: trie или перебор, wildcard-сегменты, middleware, Allow.

Разбор.
  - Шаблон разбирается один раз при регистрации в список сегментов:
    ("static", "users") или ("param", "id", converter). При dispatch сравниваем
    сегменты один к одному — регулярки не нужны, и приоритет определяется
    просто.
  - Приоритет: среди подходящих шаблонов выбираем с большим числом статических
    сегментов (при равенстве — по порядку регистрации). Это даёт «/users/me»
    раньше «/users/{id}». Для тысяч маршрутов используют trie по сегментам.
  - Разделяем «путь нашёлся хотя бы для одного метода» (405) и «пути нет» (404):
    для этого собираем совпадения по пути независимо от метода.
  - Конвертер :int — минимальная версия «типизированных параметров».
    isdecimal() принимает только цифры; знак не поддерживается намеренно.
  - Любое неожиданное исключение превращаем в 500 и НЕ показываем его детали
    клиенту (утечка внутренностей); в реальном коде их логируют.
  - unquote применяется к сегментам ПОСЛЕ разбиения по "/": иначе %2F стал бы
    разделителем.

Что спрашивают дальше: WSGI/ASGI, middleware-цепочки, автоматический Allow,
OpenAPI из аннотаций.
"""
import re
from urllib.parse import unquote

_PARAM = re.compile(r"\{(\w+)(?::(int))?\}")


class HttpError(Exception):
    def __init__(self, status, message):
        super().__init__(message)
        self.status = status
        self.message = message


def _segments(path):
    path = path.split("?", 1)[0]
    return [s for s in path.split("/") if s]


class Router:
    def __init__(self):
        self._routes = []

    def route(self, method, pattern):
        method = method.upper()
        parsed = []
        for part in _segments(pattern):
            match = _PARAM.fullmatch(part)
            parsed.append(("param", match.group(1), match.group(2)) if match else ("static", part, None))
        for existing_method, existing, _ in self._routes:
            if existing_method == method and existing == parsed:
                raise ValueError(f"duplicate route: {method} {pattern}")

        def decorator(handler):
            self._routes.append((method, parsed, handler))
            return handler

        return decorator

    @staticmethod
    def _match(parsed, parts):
        if len(parsed) != len(parts):
            return None
        params = {}
        for (kind, name, converter), part in zip(parsed, parts):
            if kind == "static":
                if name != part:
                    return None
            else:
                value = unquote(part)
                if converter == "int":
                    if not value.isdecimal():
                        return None
                    value = int(value)
                params[name] = value
        return params

    def dispatch(self, method, path):
        method = method.upper()
        parts = _segments(path)
        matches = []
        for route_method, parsed, handler in self._routes:
            params = self._match(parsed, parts)
            if params is not None:
                statics = sum(1 for seg in parsed if seg[0] == "static")
                matches.append((-statics, route_method, handler, params))
        if not matches:
            return 404, "not found"
        matches.sort(key=lambda m: m[0])
        for _, route_method, handler, params in matches:
            if route_method == method:
                try:
                    return 200, handler(**params)
                except HttpError as error:
                    return error.status, error.message
                except Exception:
                    return 500, "internal error"
        return 405, "method not allowed"
