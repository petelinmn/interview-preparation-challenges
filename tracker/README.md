# Трекер повторения

Решённая один раз задача забывается. Трекер напоминает, что повторить.
Только стандартная библиотека Python. Из корня репозитория:

```bash
py -3.13 tracker/tracker.py done dotnet/158 --result ok --minutes 25
py -3.13 tracker/tracker.py due
py -3.13 tracker/tracker.py stats
```

- Тема — любая строка `раздел/имя`: `dotnet/158`, `theory/async`,
  `system-design/05`, `behavioral/conflict`.
- `ok` — решил сам; `hard` — с подсказками или долго; `fail` — не решил.
- После успехов подряд интервалы 3, 7, 21, 60 дней; `hard` повторяет тот же
  интервал; `fail` — снова завтра.
- Журнал `tracker/log.json` не коммитится.

## Примерный план на неделю

| День | Что |
|---|---|
| пн, ср, пт | 1 задача live coding + 3 вопроса [теории](../theory/README.md) |
| вт | [code review](../dotnet/README.md#найди-ошибки-code-review): 1 задача, 20 минут |
| чт | [system design](../system-design/README.md), 45 минут |
| сб | [диагностика](../dotnet/src/Diagnostics/README.md) или [поведенческие вопросы](../behavioral/README.md) |
| вс | повторение: `due` |

Тесты самого трекера: `py -3.13 -m unittest discover -s tracker`.
