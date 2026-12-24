# Урок 16. context: отмена, таймауты, значения

Время: ~45 минут. `go test -v -run Example ./tutorial/16_context`, затем [stub.go](stub.go).

## C# → Go

| C# | Go |
|---|---|
| `CancellationToken` | `context.Context` — первый параметр функции |
| `CancellationTokenSource.Cancel()` | `ctx, cancel := context.WithCancel(parent); cancel()` |
| `new CancellationTokenSource(timeout)` | `context.WithTimeout(parent, d)` / `WithDeadline` |
| `token.ThrowIfCancellationRequested()` | `if err := ctx.Err(); err != nil { return err }` |
| `await Task.Delay(d, token)` | `select { case <-time.After(d): case <-ctx.Done(): }` |
| `HttpContext.Items` | `context.WithValue` (для данных запроса: id, пользователь) |
| `OperationCanceledException` | `context.Canceled` / `context.DeadlineExceeded` (значения `error`) |

## Главное

**`ctx` — первый параметр** любой функции, которая может ждать (сеть, БД, долгая работа). Принято называть `ctx` и писать `func Do(ctx context.Context, ...)`. Не храни контекст в структуре.

**Что есть в контексте.** `ctx.Done()` — канал, закрывающийся при отмене; `ctx.Err()` — причина (`context.Canceled` или `context.DeadlineExceeded`, иначе `nil`); `ctx.Deadline()`; `ctx.Value(key)`.

**Порождение:** `WithCancel`, `WithTimeout`, `WithDeadline` возвращают дочерний контекст и функцию `cancel`. **Всегда вызывай `cancel`** (обычно `defer cancel()`), иначе утекают ресурсы таймера. Отмена родителя отменяет всех потомков, но не наоборот.

**Как «слушать» отмену:** любое долгое ожидание превращай в `select` с `ctx.Done()`:

```go
select {
case <-time.After(d):
    return nil
case <-ctx.Done():
    return ctx.Err()
}
```

Для цикла — проверяй `ctx.Err()` на каждой итерации или добавляй `case <-ctx.Done()` к отправкам в каналы.

**Значения в контексте** — только данные, привязанные к запросу и пересекающие границы API (id запроса, пользователь). Не передавай через контекст параметры функции. Ключ — **собственный неэкспортируемый тип**, чтобы пакеты не конфликтовали:

```go
type userKey struct{}
ctx = context.WithValue(ctx, userKey{}, "ann")
```

**Отмена не прерывает код сама.** Она лишь сообщает; функции обязаны проверять её. Блокирующая операция без `select` с `ctx.Done()` отмену не заметит. Сетевой клиент делает это за тебя: `http.NewRequestWithContext(ctx, ...)`.

**Тесты** этого урока используют фальшивое время (`testing/synctest`): ожидания в секунды выполняются мгновенно.

## Упражнения

Четыре функции в [stub.go](stub.go). Запуск: `go test ./tutorial/16_context`.
