//go:build solution

package syncx

func (s *SafeMap[K, V]) Get(k K) (V, bool) {
	s.mu.RLock()
	defer s.mu.RUnlock()
	v, ok := s.m[k] // чтение из nil-карты безопасно
	return v, ok
}

func (s *SafeMap[K, V]) Set(k K, v V) {
	s.mu.Lock()
	defer s.mu.Unlock()
	if s.m == nil {
		s.m = make(map[K]V)
	}
	s.m[k] = v
}

func (s *SafeMap[K, V]) Delete(k K) {
	s.mu.Lock()
	defer s.mu.Unlock()
	delete(s.m, k)
}

func (s *SafeMap[K, V]) Len() int {
	s.mu.RLock()
	defer s.mu.RUnlock()
	return len(s.m)
}

func (c *Counter) Inc() int64        { return c.n.Add(1) }
func (c *Counter) Add(n int64) int64 { return c.n.Add(n) }
func (c *Counter) Value() int64      { return c.n.Load() }

func NewLazy[T any](f func() T) *Lazy[T] {
	return &Lazy[T]{f: f}
}

func (l *Lazy[T]) Get() T {
	l.once.Do(func() { l.v = l.f() })
	return l.v
}

func NewAccount(id, balance int) *Account {
	return &Account{ID: id, balance: balance}
}

func (a *Account) Balance() int {
	a.mu.Lock()
	defer a.mu.Unlock()
	return a.balance
}

// Разбор. Если два перевода идут навстречу (A→B и B→A) и каждый берёт
// сначала «свой» счёт, возникает deadlock. Упорядочиваем захват по ID:
// все горутины берут сначала меньший ID, затем больший, цикл ожидания
// невозможен.
func Transfer(from, to *Account, n int) error {
	if from == to {
		return nil
	}
	first, second := from, to
	if second.ID < first.ID {
		first, second = second, first
	}
	first.mu.Lock()
	defer first.mu.Unlock()
	second.mu.Lock()
	defer second.mu.Unlock()

	if from.balance < n {
		return ErrInsufficientFunds
	}
	from.balance -= n
	to.balance += n
	return nil
}
