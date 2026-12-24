# Урок 20. Время: time

Время: ~35 минут. `go test -v -run Example ./tutorial/20_time`, затем [stub.go](stub.go).

## C# → Go

| C# | Go |
|---|---|
| `DateTime` / `DateTimeOffset` | `time.Time` (момент времени + часовой пояс) |
| `TimeSpan` | `time.Duration` (`int64` наносекунд) |
| `TimeSpan.FromSeconds(90)` | `90 * time.Second` |
| `DateTime.UtcNow` | `time.Now().UTC()` |
| `dt.AddDays(1)`, `AddMonths(1)` | `t.AddDate(0, 0, 1)`, `t.AddDate(0, 1, 0)` |
| `dt2 - dt1` | `t2.Sub(t1)` → `Duration` |
| `dt1 < dt2`, `dt1 == dt2` | `t1.Before(t2)`, `t1.After(t2)`, `t1.Equal(t2)` (**не `==`**) |
| `dt.ToString("yyyy-MM-dd")` | `t.Format("2006-01-02")` |
| `DateTime.ParseExact(s, "yyyy-MM-dd", ...)` | `time.Parse("2006-01-02", s)` |
| `DayOfWeek.Monday` | `time.Monday` |

## Главное

**Эталонная дата вместо `yyyy-MM-dd`.** Формат задаётся примером: `Mon Jan 2 15:04:05 MST 2006` (**1 2 3 4 5 6 7** — месяц, день, час, минута, секунда, год, пояс). Поэтому `"2006-01-02"` — это `yyyy-MM-dd`, `"15:04"` — часы и минуты. Запомни число `2006-01-02 15:04:05` и не пытайся писать `yyyy`.

**Готовые форматы:** `time.RFC3339` (`2024-02-29T12:30:00Z`), `time.DateOnly`, `time.TimeOnly`, `time.DateTime`.

**`Duration`** — число наносекунд; константы `time.Nanosecond`, `Microsecond`, `Millisecond`, `Second`, `Minute`, `Hour`. Печатается как `1h2m3.5s`. Методы: `Seconds()`, `Minutes()`, `Hours()`, `Truncate(d)`, `Round(d)`. Не умножай `Duration` на `Duration`: пиши `time.Duration(n) * time.Second`.

**Часовые пояса.** `time.UTC`, `time.Local`, `time.LoadLocation("Europe/Moscow")`, `time.FixedZone`. Храни и сравнивай время в UTC, переводи в локальное на границе показа. `t.In(loc)` меняет пояс отображения, момент остаётся тем же.

**Сравнение.** `==` для `time.Time` сравнивает ещё и пояс, и монотонные часы: два одинаковых момента могут оказаться «не равными». Используй `Equal`.

**`AddDate` нормализует дату:** 31 января + 1 месяц = 3 марта (или 2 марта в високосный год), а не конец февраля.

**Таймеры:** `time.After`, `time.NewTimer`, `time.NewTicker` (останавливай `Stop()`), `time.AfterFunc`.

**Тестируемость.** Не вызывай `time.Now()` в глубине логики: передавай время параметром или интерфейс часов. Тесты со временем и горутинами в этом курсе используют `testing/synctest` (фальшивые часы).

## Упражнения

Пять функций в [stub.go](stub.go). Запуск: `go test ./tutorial/20_time`.
