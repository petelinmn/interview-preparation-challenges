//go:build !solution

package safecounter

// ============================================================================
// Задача 2: потокобезопасный счётчик
// ============================================================================
//
// Контекст. Счётчики запросов по ключам (путь, статус, пользователь) обновляют
// сотни горутин. Нужна структура, которой можно пользоваться сразу, без
// конструктора: `var c safecounter.Counter`.
//
// Требования:
//  1. Нулевое значение Counter готово к работе (идиома Go «make the zero value
//     useful»): конструктора нет, карта создаётся лениво.
//  2. Add(key, delta) прибавляет delta и возвращает новое значение. Delta
//     может быть отрицательной.
//  3. Inc(key) — то же, что Add(key, 1).
//  4. Get(key) возвращает значение; для неизвестного ключа 0.
//  5. Snapshot() возвращает КОПИЮ всех значений: изменение результата не
//     влияет на счётчик и наоборот. У пустого счётчика — пустая (не nil) карта.
//  6. Reset(key) удаляет ключ целиком. Len() — число ключей.
//  7. Все методы безопасны для вызова из многих горутин. Счётчик нельзя
//     копировать после первого использования (go vet это ловит).
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Сколько ключей? Чтений больше, чем
//     записей? Нужны ли очень горячие ключи без блокировок?)
//   - Чем sync.Mutex отличается от sync.RWMutex и когда RWMutex не помогает?
//   - Почему методы с мьютексом должны иметь pointer receiver?
//   - Почему Snapshot не может просто вернуть внутреннюю карту?
//
// Проверка:  go test ./tasks/02_safecounter
//            go test -tags solution ./tasks/02_safecounter   (против решения)
//            Если установлен gcc:  go test -race ...
//
// Подсказки, если застрянешь (читай по одной):
//  1. Поля: mu sync.Mutex и m map[string]int.
//  2. В каждом методе: c.mu.Lock(); defer c.mu.Unlock().
//  3. Ленивое создание карты: if c.m == nil { c.m = make(map[string]int) }.
// ============================================================================

// Counter считает события по строковым ключам.
type Counter struct {
	// TODO: поля
}

func (c *Counter) Add(key string, delta int) int {
	panic("not implemented")
}

func (c *Counter) Inc(key string) int {
	panic("not implemented")
}

func (c *Counter) Get(key string) int {
	panic("not implemented")
}

func (c *Counter) Snapshot() map[string]int {
	panic("not implemented")
}

func (c *Counter) Reset(key string) {
	panic("not implemented")
}

func (c *Counter) Len() int {
	panic("not implemented")
}
