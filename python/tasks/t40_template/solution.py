"""
РЕШЕНИЕ задачи 40. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: наследование шаблонов, автоэкранирование, кэш,
изоляция (sandbox), производительность (компиляция в Python-код).

Разбор.
  - Два этапа: токенизация (регулярка делит текст на литералы и теги) и
    построение дерева узлов (Text, Var, For, If). Дерево строится один раз и
    переиспользуется — так работают настоящие шаблонизаторы.
  - Стек открытых блоков: for/if кладём в стек, endfor/endif снимаем и
    проверяем соответствие; else переключает ветку у верхнего if. Любое
    несоответствие или остаток в стеке — ошибка с номером строки ОТКРЫВАЮЩЕГО
    тега.
  - Экранирование по умолчанию — защита от XSS: забыть экранировать опаснее,
    чем забыть пометить safe. Safe — подкласс str, поэтому проверка
    isinstance(value, Safe) не ломает обычные строки.
  - Атрибуты с «_» запрещены: иначе из шаблона можно дойти до
    __class__.__mro__... и выполнить произвольный код (SSTI).
  - Контекст цикла — новый словарь поверх родительского (ChainMap-подобно):
    переменная цикла не протекает наружу, исходный контекст не меняется.
  - Фильтры — таблица функций; неизвестный фильтр обнаруживается при компиляции,
    а не при рендере.

Что спрашивают дальше: компиляция шаблона в Python-функцию (exec), лёгкая
песочница, потоковый вывод (генератор), Jinja2.
"""
import html
import re

_TOKEN = re.compile(r"(\{\{.*?\}\}|\{%.*?%\}|\{#.*?#\})", re.S)
_MISSING = object()


class TemplateError(ValueError):
    pass


class Safe(str):
    """Строка, не требующая экранирования."""


def _lookup(context, path):
    parts = path.split(".")
    if parts[0] not in context:
        return _MISSING
    value = context[parts[0]]
    for part in parts[1:]:
        if part.startswith("_"):
            return _MISSING
        if isinstance(value, dict):
            if part not in value:
                return _MISSING
            value = value[part]
        elif isinstance(value, (list, tuple)):
            try:
                value = value[int(part)]
            except (ValueError, IndexError):
                return _MISSING
        else:
            if not hasattr(value, part):
                return _MISSING
            value = getattr(value, part)
    return value


def _parse_default(arg):
    arg = arg.strip()
    if len(arg) >= 2 and arg[0] == arg[-1] and arg[0] in "\"'":
        return arg[1:-1]
    try:
        return int(arg)
    except ValueError:
        return arg


_FILTERS = {
    "upper": lambda v, _: str(v).upper(),
    "lower": lambda v, _: str(v).lower(),
    "title": lambda v, _: str(v).title(),
    "length": lambda v, _: len(v),
}


class _Var:
    def __init__(self, path, filters, line):
        self.path, self.filters, self.line = path, filters, line

    def render(self, context, out):
        value = _lookup(context, self.path)
        safe = False
        for name, arg in self.filters:
            if name == "default":
                if value is _MISSING or value is None:
                    value = arg
            elif name == "safe":
                safe = True
            elif value is not _MISSING:
                value = _FILTERS[name](value, arg)
        if value is _MISSING or value is None:
            return
        text = str(value)
        out.append(text if safe or isinstance(value, Safe) else html.escape(text))


class _Text:
    def __init__(self, text):
        self.text = text

    def render(self, context, out):
        out.append(self.text)


class _For:
    def __init__(self, var, source, line):
        self.var, self.source, self.line, self.body = var, source, line, []

    def render(self, context, out):
        items = _lookup(context, self.source)
        if items is _MISSING or items is None:
            return
        for index, item in enumerate(items, 1):
            inner = dict(context)
            inner[self.var] = item
            inner["loop_index"] = index
            for node in self.body:
                node.render(inner, out)


class _If:
    def __init__(self, expr, line):
        self.negate = expr.startswith("not ")
        self.name = expr[4:].strip() if self.negate else expr
        self.line = line
        self.then, self.otherwise, self.in_else = [], [], False

    def render(self, context, out):
        value = _lookup(context, self.name)
        truth = value is not _MISSING and bool(value)
        for node in (self.then if truth != self.negate else self.otherwise):
            node.render(context, out)


class Template:
    def __init__(self, nodes):
        self._nodes = nodes

    def render(self, context):
        out = []
        for node in self._nodes:
            node.render(dict(context), out)
        return "".join(out)


def _line(text, offset):
    return text.count("\n", 0, offset) + 1


def compile(template):
    root = []
    stack = []

    def target():
        if not stack:
            return root
        top = stack[-1]
        if isinstance(top, _For):
            return top.body
        return top.otherwise if top.in_else else top.then

    offset = 0
    for token in _TOKEN.split(template):
        line = _line(template, offset)
        offset += len(token)
        if not token:
            continue
        if token.startswith("{#"):
            continue
        if token.startswith("{{"):
            expr = token[2:-2].strip()
            if not expr:
                raise TemplateError(f"line {line}: empty expression")
            path, *raw_filters = [part.strip() for part in expr.split("|")]
            filters = []
            for raw in raw_filters:
                name, _, arg = raw.partition(":")
                name = name.strip()
                if name not in _FILTERS and name not in ("default", "safe"):
                    raise TemplateError(f"line {line}: unknown filter {name!r}")
                filters.append((name, _parse_default(arg) if name == "default" else None))
            target().append(_Var(path, filters, line))
        elif token.startswith("{%"):
            words = token[2:-2].split()
            tag = words[0] if words else ""
            if tag == "for":
                if len(words) != 4 or words[2] != "in":
                    raise TemplateError(f"line {line}: bad for tag")
                node = _For(words[1], words[3], line)
                target().append(node)
                stack.append(node)
            elif tag == "if":
                expr = " ".join(words[1:])
                if not expr:
                    raise TemplateError(f"line {line}: empty if")
                node = _If(expr, line)
                target().append(node)
                stack.append(node)
            elif tag == "else":
                if not stack or not isinstance(stack[-1], _If) or stack[-1].in_else:
                    raise TemplateError(f"line {line}: unexpected else")
                stack[-1].in_else = True
            elif tag in ("endfor", "endif"):
                expected = _For if tag == "endfor" else _If
                if not stack or not isinstance(stack[-1], expected):
                    raise TemplateError(f"line {line}: unexpected {tag}")
                stack.pop()
            else:
                raise TemplateError(f"line {line}: unknown tag {tag!r}")
        else:
            target().append(_Text(token))
    if stack:
        raise TemplateError(f"line {stack[-1].line}: unclosed block")
    return Template(root)


def render(template, context):
    return compile(template).render(context)
