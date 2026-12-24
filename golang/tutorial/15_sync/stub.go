//go:build !solution

package syncx

// ============================================================================
// Урок 15: sync. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/15_sync
//           go test -tags solution ./tutorial/15_sync   (против решения)
//
// ============================================================================

// Get возвращает значение по ключу и признак наличия. Используй RLock.
func (s *SafeMap[K, V]) Get(k K) (V, bool) {
	panic("not implemented")
}

// Set записывает значение. Нулевое значение SafeMap должно работать:
// карту m создавай лениво при первой записи.
func (s *SafeMap[K, V]) Set(k K, v V) {
	panic("not implemented")
}

// Delete удаляет ключ (отсутствующий ключ — не ошибка).
func (s *SafeMap[K, V]) Delete(k K) {
	panic("not implemented")
}

// Len возвращает число элементов.
func (s *SafeMap[K, V]) Len() int {
	panic("not implemented")
}

// Inc увеличивает счётчик на единицу и возвращает новое значение.
func (c *Counter) Inc() int64 {
	panic("not implemented")
}

// Add добавляет n (может быть отрицательным) и возвращает новое значение.
func (c *Counter) Add(n int64) int64 {
	panic("not implemented")
}

// Value возвращает текущее значение.
func (c *Counter) Value() int64 {
	panic("not implemented")
}

// NewLazy создаёт Lazy, который вызовет f не более одного раза.
func NewLazy[T any](f func() T) *Lazy[T] {
	panic("not implemented")
}

// Get возвращает значение, вычисляя его при первом вызове. Одновременные
// вызовы из разных горутин получают одно и то же значение, f вызывается
// ровно один раз. Подсказка: sync.Once.
func (l *Lazy[T]) Get() T {
	panic("not implemented")
}

// NewAccount создаёт счёт с начальным балансом.
func NewAccount(id, balance int) *Account {
	panic("not implemented")
}

// Balance возвращает баланс (под мьютексом).
func (a *Account) Balance() int {
	panic("not implemented")
}

// Transfer переводит n со счёта from на счёт to. Если у from меньше n,
// возвращает ErrInsufficientFunds и ничего не меняет. Перевод на тот же
// счёт (from == to) — ничего не делает и возвращает nil.
//
// Должен быть безопасен при одновременных переводах в обе стороны между
// двумя счетами: блокировки бери всегда в порядке возрастания ID
// (иначе возможен deadlock).
func Transfer(from, to *Account, n int) error {
	panic("not implemented")
}
