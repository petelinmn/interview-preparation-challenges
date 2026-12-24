# Урок 6. Интерфейсы

Время: ~50 минут. `go test -v -run Example ./tutorial/06_interfaces`, затем [stub.go](stub.go); типы в [types.go](types.go).

## C# → Go

| C# | Go |
|---|---|
| `class A : IShape` (явное объявление) | тип реализует интерфейс **неявно**: достаточно иметь методы |
| `interface IShape { double Area(); }` | `type Shape interface { Area() float64 }` |
| `IDisposable`, `IEnumerable<T>` — большие | интерфейсы маленькие: `io.Reader` (1 метод), `fmt.Stringer`, `error` |
| `object` | `any` (то же, что `interface{}`) |
| `x is Circle c` / `(Circle)x` | `c, ok := x.(Circle)` |
| `switch (x) { case Circle c: ... }` | `switch v := x.(type) { case Circle: ... }` |
| `ToString()` | метод `String() string` (интерфейс `fmt.Stringer`) |
| `Exception` | интерфейс `error` с единственным методом `Error() string` |

## Главное

**Неявная реализация.** Интерфейс описывает, что **нужно потребителю**, а не что умеет поставщик. Поэтому интерфейс объявляют **там, где его используют**, и делают маленьким. Поговорка: «принимай интерфейсы, возвращай структуры».

**Значение интерфейса — пара (тип, значение).** `var s Shape = Circle{R: 1}` хранит тип `Circle` и значение. Нулевое значение — `nil` (нет ни типа, ни значения).

**Ловушка типизированного nil.** Если положить в интерфейс `nil`-**указатель** конкретного типа, интерфейс не станет `nil`: у него есть тип. Классический баг:

```go
func mayFail() error {
    var e *MyErr = nil
    return e // вернётся НЕ nil-ошибка!
}
```

Всегда возвращай `nil` явно: `return nil`.

**Приведение типов.** `v, ok := x.(Circle)` безопасно; `v := x.(Circle)` паникует, если тип другой. `switch v := x.(type)` — основной способ разобрать значение `any`.

**Получатель-указатель и интерфейс.** Если метод объявлен на `*T`, интерфейс реализует `*T`, а не `T`. `var s Shape = Circle{}` не скомпилируется, когда методы на `*Circle`.

**Проверка реализации на этапе компиляции:** `var _ Shape = (*Circle)(nil)`.

**Встроенные интерфейсы.** `fmt.Stringer` (`String() string`) управляет выводом `%v`/`%s`; `error`; `io.Reader`/`io.Writer`; `sort.Interface`; `json.Marshaler`.

## Упражнения

Типы в [types.go](types.go): интерфейс `Shape`, структуры `Circle`, `Rect` и тип `Temperature`. Методы и функции пиши в [stub.go](stub.go). Запуск: `go test ./tutorial/06_interfaces`.
