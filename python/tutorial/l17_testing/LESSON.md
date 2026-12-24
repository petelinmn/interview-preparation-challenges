# Урок 17. Тестирование, `mock`, модули, `venv` и `pip`

Время: ~50 минут. Примеры: [test_demo.py](test_demo.py) (`-k l17_testing.test_demo -v`), упражнения: [stub.py](stub.py).

## C# → Python

| C# | Python |
|---|---|
| xUnit `[Fact]` | метод `test_*` в классе-наследнике `unittest.TestCase` |
| `[Theory]` + `InlineData` | `with self.subTest(case=...)` в цикле (или `pytest.mark.parametrize` в pytest) |
| конструктор / `IDisposable` теста | `setUp` / `tearDown` / `addCleanup` (на класс: `setUpClass`) |
| `Assert.Equal`, `Assert.Throws<T>` | `assertEqual`, `assertRaises(T)`, `assertRaisesRegex`, `assertAlmostEqual`, `assertIn`, `assertIsNone` |
| Moq `new Mock<IRepo>()` | `unittest.mock.Mock()` / `MagicMock()` / `create_autospec(Repo)` |
| `.Setup(x => x.Get(1)).Returns(u)` | `m.get.return_value = u`; `m.get.side_effect = [..]` или функция/исключение |
| `.Verify(x => x.Send(...), Times.Once)` | `m.send.assert_called_once_with(...)`, `assert_any_call`, `assert_not_called`, `call_count` |
| подмена статики/времени | `unittest.mock.patch("модуль.имя")` |
| `Skip = "..."` | `@unittest.skip("...")`, `skipIf`, `expectedFailure` |
| `ILogger` + fake | `self.assertLogs("name", level="INFO")` |
| `dotnet test` | `py -m unittest discover` (или `pytest`) |
| NuGet / `.csproj` / `Directory.Build.props` | `pip` / `pyproject.toml` / `requirements.txt` |
| проекты и namespace | пакеты: папка с `__init__.py`, `import pkg.module` |
| `static void Main` | `if __name__ == "__main__":` |
| `System.CommandLine`, `args` | `argparse` |
| `Environment.GetEnvironmentVariable` | `os.environ.get` |

## Главное

**Мокай границы, а не детали.** Лучший тест — на чистую функцию. Зависимости (БД, почта, время, случайность, сеть) передавай **параметрами** («внедрение зависимостей» без контейнера): `ReportService(repo, mailer, clock)`. Тогда не нужны `patch`, а тест читается проще.

**`Mock`:** любое обращение создаёт атрибут и вызываемый объект; `return_value` задаёт ответ; `side_effect` — список значений по очереди, исключение или функция. Опечатка в имени метода на обычном `Mock` не ошибка, поэтому у важных зависимостей используй `spec=Repo` или `create_autospec` (запрещает несуществующие методы и проверяет сигнатуру).

**`patch` — по месту использования.** Патчить надо ИМЯ там, где его ищет проверяемый код: если модуль `app.py` сделал `from time import time`, то подменяй `app.time`, а не `time.time`. `patch.dict(os.environ, {...})` временно меняет переменные окружения и сам возвращает их. Используй как менеджер контекста или декоратор.

**Время и случайность** — параметры (`now`, `rng`), как в уроке 15. «Замораживание часов» библиотеками нужно редко.

**Структура проекта.** Пакет = папка с `__init__.py` (в 3.3+ работает и без него как «namespace package», но явный `__init__.py` понятнее). Запуск модуля как скрипта: `py -m pkg.module`. Блок `if __name__ == "__main__":` исполняется только при запуске файла напрямую, но не при импорте — сюда кладут точку входа. Циклические импорты ломают загрузку: выноси общее в третий модуль.

**Окружение.** Виртуальное окружение изолирует зависимости проекта: `py -m venv .venv`, затем `.venv\Scripts\activate` (Windows) или `source .venv/bin/activate`; `pip install имя`, `pip freeze > requirements.txt`, `pip install -r requirements.txt`. Современный вариант — `pyproject.toml` (+ `uv`/`poetry`). Не ставь пакеты в системный Python. Статические типы (`list[int]`, `X | None`) проверяет `mypy`/`pyright`, интерпретатор их не проверяет. Де-факто стандарт тестов в индустрии — `pytest` (короче: голые `assert`, фикстуры); этот репозиторий использует встроенный `unittest`, переход несложен.

**Логирование:** `logging.getLogger(__name__)`, а не `print`; настройка один раз в точке входа (`logging.basicConfig`).

**Командная строка:** `argparse` сам делает справку и разбор типов, но при ошибке вызывает `sys.exit(2)`: для тестируемости переопредели `error()` в наследнике парсера.

## Упражнения

В [stub.py](stub.py): `greet_user` (мок функции), `ReportService` (репозиторий, почтовик и часы подставляются), `load_port` (окружение), `parse_cli` (`argparse`). Тесты используют `Mock`, `patch.dict`. Эталон: `SOLUTION=1 ... -k l17_testing`.
