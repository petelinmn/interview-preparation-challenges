"""
РЕШЕНИЕ задачи 19. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: внешние плагины (entry points / importlib.metadata),
ленивый импорт, потокобезопасность.

Разбор.
  - __init_subclass__ вызывается автоматически при определении подкласса и
    принимает именованные аргументы из заголовка класса (format="json").
    Это замена метаклассу для большинства задач регистрации: проще и не
    конфликтует с другими метаклассами.
  - Обязательно вызываем super().__init_subclass__(**kwargs), чтобы
    кооперативное наследование не ломалось.
  - Реестр — атрибут базового класса: подклассы пишут в один общий словарь.
    Если создать словарь в каждом подклассе, create() на базовом классе их не найдёт.
  - Дубликаты — ошибка при ОПРЕДЕЛЕНИИ класса: проблема обнаруживается при
    импорте, а не в продакшене через месяц.
  - KeyError печатает сообщение в repr с кавычками; для читаемого текста
    можно переопределить __str__.
  - csv.writer с lineterminator задаёт единый перевод строки независимо от ОС.

Что спрашивают дальше: декоратор @register("json") как альтернатива,
abc.ABC и абстрактные методы, фабрики и DI-контейнеры.
"""
import csv
import io
import json


class UnknownFormat(KeyError):
    def __str__(self):
        return f"unknown format: {self.args[0]}"


class Exporter:
    _registry = {}

    def __init_subclass__(cls, format=None, **kwargs):
        super().__init_subclass__(**kwargs)
        if format is None:
            return
        if format in Exporter._registry:
            raise ValueError(f"duplicate format: {format}")
        Exporter._registry[format] = cls

    @classmethod
    def create(cls, format, **options):
        try:
            exporter_class = Exporter._registry[format]
        except KeyError:
            raise UnknownFormat(format) from None
        return exporter_class(**options)

    @classmethod
    def formats(cls):
        return sorted(Exporter._registry)


class JsonExporter(Exporter, format="json"):
    def __init__(self, indent=None):
        self.indent = indent

    def export(self, data):
        return json.dumps(data, indent=self.indent, ensure_ascii=False)


class CsvExporter(Exporter, format="csv"):
    def __init__(self, delimiter=","):
        self.delimiter = delimiter

    def export(self, rows):
        if not rows:
            return ""
        out = io.StringIO()
        writer = csv.DictWriter(out, fieldnames=list(rows[0]), delimiter=self.delimiter, lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)
        return out.getvalue()
