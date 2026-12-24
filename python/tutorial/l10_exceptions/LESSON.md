# Урок 10. Исключения

Время: ~40 минут. Примеры: [test_demo.py](test_demo.py) (`-k l10_exceptions.test_demo -v`), упражнения: [stub.py](stub.py).

## C# → Python

| C# | Python |
|---|---|
| `try { } catch (FooException e) { } finally { }` | `try: ... except FooError as e: ... else: ... finally: ...` |
| `throw new InvalidOperationException("x")` | `raise ValueError("x")` |
| `throw;` (перебросить) | `raise` без аргументов внутри `except` |
| `throw new Wrapper("m", inner)` | `raise Wrapper("m") from inner` — цепочка в `__cause__` |
| `catch (Exception)` | `except Exception:` (не лови `BaseException`/голый `except:`: это съест `KeyboardInterrupt`) |
| `catch (A) {} catch (B) {}` | несколько `except`; несколько типов сразу: `except (A, B):` |
| `catch ... when (cond)` | проверка внутри блока и `raise` |
| `class MyEx : Exception` | `class MyError(Exception): pass` |
| `using` | `with ...:` (урок 12) |
| `Debug.Assert` | `assert cond, "message"` (отключается флагом `-O`: не для проверки входных данных) |
| `AggregateException` | `ExceptionGroup` (3.11+), `except*` |

## Главное

**Исключения — основной механизм ошибок**, и они дёшевы: стиль EAFP («проще попросить прощения, чем разрешения») предпочитает попытку проверке:

```python
try:
    value = data[key]
except KeyError:
    value = default
```

вместо `if key in data`. Но для простых случаев `data.get(key, default)` ещё лучше.

**`else` и `finally`.** `else` выполняется, если исключения **не было** (код, который не должен перехватывать собственные ошибки); `finally` — всегда, даже при `return`, `break` и необработанном исключении. Не пиши `return` в `finally`: он «проглотит» исключение.

**Иерархия.** `BaseException` → `Exception` → `ValueError`, `TypeError`, `KeyError`, `IndexError` (оба — `LookupError`), `OSError` (`FileNotFoundError`, ...), `RuntimeError`, `StopIteration`, `AttributeError`... Лови самый узкий тип, который умеешь обработать. Порядок `except` важен: подкласс должен идти раньше предка.

**Свои исключения.** Наследуйся от `Exception` (или от подходящего стандартного), заводи общий базовый класс библиотеки/приложения: тогда вызывающий может ловить его одним `except AppError`. Добавляй поля для данных ошибки.

**Цепочки.** `raise New(...) from err` сохраняет исходную причину (трассировка покажет обе); `from None` её скрывает. Внутри `except` обычный `raise New(...)` тоже запоминает контекст в `__context__`.

**Не глотай ошибки молча:** `except Exception: pass` скрывает баги. Логируй (`logging.exception`) или перебрасывай.

**Какое исключение бросать.** Неверное значение аргумента — `ValueError`; неверный тип — `TypeError`; нет ключа/индекса — `KeyError`/`IndexError`; недопустимое состояние объекта — `RuntimeError` или своё. Не бросай голое `Exception`.

**Исключения в коде и в тестах.** `with self.assertRaises(ValueError) as ctx:` даёт `ctx.exception`; для проверки сообщения — `assertRaisesRegex`.

## Упражнения

В [stub.py](stub.py) уже заданы `AppError`, `ValidationError`, `NotFoundError`; напиши `parse_age`, `find_user`, `safe_int`, `run_all`, `retry`, `with_cleanup`. Эталон: `SOLUTION=1 ... -k l10_exceptions`.
