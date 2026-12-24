# Урок 18. Итоговый проект: учёт склада

Время: ~60 минут. Примеры: [test_demo.py](test_demo.py), упражнения: [stub.py](stub.py).

Финальное задание собирает всё изученное: классы и инкапсуляцию, словари, иерархию исключений, `Decimal` для денег, разбор строк и свой мини-интерпретатор команд. Это тот же проект, что завершает учебники Go и Rust, поэтому реализации легко сравнивать.

## Что нужно сделать

1. **Исключения** (`InventoryError`, `UnknownItem`, `InsufficientStock`) уже объявлены в заготовке: подклассы `InventoryError`.
2. **`format_money(value)`** — `Decimal` → строка с двумя знаками, округление «половина вверх» (`0.005` → `"0.01"`). Внимание: `f"{Decimal('0.005'):.2f}"` даёт `0.00` (банковское округление), поэтому нужен `quantize(..., ROUND_HALF_UP)`.
3. **`Inventory`** — `add`, `remove`, `total`, `items`.
4. **`run_script(text)`** — выполняет команды построчно и возвращает строки вывода.

## Правила

* Имя товара — без пробелов по краям, в нижнем регистре; пустое имя -> `ValueError("empty name")`.
* `add(name, qty, price)`: `qty` — целое > 0, иначе `ValueError("quantity must be positive")` (`bool` — не количество); `price` — `Decimal`, `int`, `float` или `str`, не отрицательное и конечное: иначе `ValueError(f"invalid price: {price}")` для нечисла/`nan`/`inf` и `ValueError("price must not be negative")` для отрицательной. Если товар уже есть, количество суммируется, а цена **заменяется** новой. `float` переводи через `Decimal(str(price))`.
* `remove(name, qty)`: `qty <= 0` -> `ValueError("quantity must be positive")`; нет товара -> `UnknownItem(f"unknown item: {name}")`; остаток меньше -> `InsufficientStock(f"not enough {name}: have {have}, need {qty}")`; остаток 0 -> товар удаляется.
* `total()` — сумма `qty * price` как `Decimal`; `items()` — список кортежей `(name, qty, price)`, отсортированный по имени.
* `run_script(text)`: строки нумеруются с 1; пустые и начинающиеся с `#` пропускаются; регистр команд не важен. Команды: `add NAME QTY PRICE`, `remove NAME QTY`, `total` (выводит `total: 7.00`), `list` (по строке `name xQTY @ PRICE`, например `apple x3 @ 1.50`). Неверное число аргументов -> ошибка `usage: add NAME QTY PRICE` / `usage: remove NAME QTY` / `usage: total` / `usage: list`; неизвестная команда -> `unknown command: fly`; нецелое количество -> `invalid quantity: abc`. Любая ошибка (`InventoryError` или `ValueError`) превращается в строку вывода `error line N: <сообщение>`, а выполнение **продолжается**.

## Подсказки

* Храни `dict[str, list]` или маленький `dataclass`; наружу отдавай кортежи.
* Общую часть разбора (`int(...)`, `Decimal(...)`) вынеси в приватные функции.
* `Decimal(str(x))`, не `Decimal(x)` для `float`.
* Сначала пройди тесты `Inventory`, потом `run_script`.

Эталон: `SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l18_capstone`.
