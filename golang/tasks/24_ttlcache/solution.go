//go:build solution

package ttlcache

import "time"

// ============================================================================
// РЕШЕНИЕ задачи 24. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: фоновая очистка (горутина-ticker и Close), метрики,
// «шторм» при истечении популярного ключа, шардирование.
//
// Разбор.
//   - Запись хранит момент истечения (expiresAt), а не момент создания: у
//     записей разные TTL. Нулевое time.Time означает «вечно».
//   - Просрочку проверяем при чтении («лениво»); Purge нужен, чтобы память не
//     росла от ключей, которые никто не читает.
//   - Singleflight: первый вызов GetOrLoad по ключу создаёт call и выполняет
//     load БЕЗ мьютекса (иначе один медленный load заблокировал бы весь
//     кэш); остальные ждут канал done. Результат кладём в кэш под мьютексом
//     и закрываем канал. Ошибка не кэшируется, но достаётся всем ждавшим.
//   - Если load паникует, call должен быть завершён (defer), иначе ждущие
//     зависнут навсегда: поэтому закрытие канала — в defer.
//   - Вытеснение: сначала просроченные, затем запись с ближайшим expiresAt
//     (линейный поиск; для больших кэшей — heap или LRU).
//   - sync.RWMutex здесь не нужен: Get мутирует (удаляет просроченное).
//
// Что обычно спрашивают дальше:
//   - golang.org/x/sync/singleflight, ristretto/bigcache, шардированные мапы.
// ============================================================================

func New[K comparable, V any](ttl time.Duration, maxSize int) *Cache[K, V] {
	return &Cache[K, V]{
		ttl:      ttl,
		maxSize:  maxSize,
		items:    make(map[K]entry[V]),
		inflight: make(map[K]*call[V]),
	}
}

func (c *Cache[K, V]) expiry(ttl time.Duration) time.Time {
	if ttl <= 0 {
		return time.Time{}
	}
	return time.Now().Add(ttl)
}

func expired[V any](e entry[V], now time.Time) bool {
	return !e.expiresAt.IsZero() && !now.Before(e.expiresAt)
}

func (c *Cache[K, V]) purgeLocked(now time.Time) int {
	n := 0
	for k, e := range c.items {
		if expired(e, now) {
			delete(c.items, k)
			n++
		}
	}
	return n
}

func (c *Cache[K, V]) setLocked(key K, value V, ttl time.Duration) {
	if _, exists := c.items[key]; !exists && c.maxSize > 0 && len(c.items) >= c.maxSize {
		c.purgeLocked(time.Now())
		if len(c.items) >= c.maxSize {
			var victim K
			var victimAt time.Time
			found := false
			for k, e := range c.items {
				// запись без срока (нулевое время) вытесняется в последнюю очередь
				if !found || (victimAt.IsZero() && !e.expiresAt.IsZero()) ||
					(!e.expiresAt.IsZero() && e.expiresAt.Before(victimAt)) {
					victim, victimAt, found = k, e.expiresAt, true
				}
			}
			delete(c.items, victim)
		}
	}
	c.items[key] = entry[V]{value: value, expiresAt: c.expiry(ttl)}
}

func (c *Cache[K, V]) Set(key K, value V) {
	c.SetTTL(key, value, c.ttl)
}

func (c *Cache[K, V]) SetTTL(key K, value V, ttl time.Duration) {
	c.mu.Lock()
	defer c.mu.Unlock()
	c.setLocked(key, value, ttl)
}

func (c *Cache[K, V]) getLocked(key K) (V, bool) {
	e, ok := c.items[key]
	if !ok {
		var zero V
		return zero, false
	}
	if expired(e, time.Now()) {
		delete(c.items, key)
		var zero V
		return zero, false
	}
	return e.value, true
}

func (c *Cache[K, V]) Get(key K) (V, bool) {
	c.mu.Lock()
	defer c.mu.Unlock()
	return c.getLocked(key)
}

func (c *Cache[K, V]) GetOrLoad(key K, load func() (V, error)) (V, error) {
	c.mu.Lock()
	if v, ok := c.getLocked(key); ok {
		c.mu.Unlock()
		return v, nil
	}
	if cl, ok := c.inflight[key]; ok {
		c.mu.Unlock()
		<-cl.done
		return cl.value, cl.err
	}
	cl := &call[V]{done: make(chan struct{})}
	c.inflight[key] = cl
	c.mu.Unlock()

	func() {
		defer func() {
			c.mu.Lock()
			delete(c.inflight, key)
			if cl.err == nil && recover() == nil {
				c.setLocked(key, cl.value, c.ttl)
			}
			c.mu.Unlock()
			close(cl.done)
		}()
		cl.value, cl.err = load()
	}()
	return cl.value, cl.err
}

func (c *Cache[K, V]) Delete(key K) {
	c.mu.Lock()
	defer c.mu.Unlock()
	delete(c.items, key)
}

func (c *Cache[K, V]) Len() int {
	c.mu.Lock()
	defer c.mu.Unlock()
	now := time.Now()
	n := 0
	for _, e := range c.items {
		if !expired(e, now) {
			n++
		}
	}
	return n
}

func (c *Cache[K, V]) Purge() int {
	c.mu.Lock()
	defer c.mu.Unlock()
	return c.purgeLocked(time.Now())
}
