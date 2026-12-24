//go:build solution

package safecounter

import (
	"maps"
	"sync"
)

// ============================================================================
// РЕШЕНИЕ задачи 2. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Много ключей и много горутин на одном мьютексе — узкое место. Тогда
//     шардируют: массив из N счётчиков, ключ выбирает шард по хешу.
//   - Для одного горячего счётчика без ключей хватит atomic.Int64.
//
// Разбор.
//   - Mutex, а не RWMutex: операции микроскопические, а RWMutex дороже и
//     выигрывает только при долгих чтениях.
//   - defer Unlock — защита от забытой разблокировки при панике и ранних
//     return. Цена defer в современных Go ничтожна.
//   - Pointer receiver обязателен: с value receiver каждый вызов работал бы
//     с копией мьютекса и ничего не защищал. go vet предупреждает о копиях.
//   - Snapshot копирует карту под блокировкой: вернуть внутреннюю карту
//     значит отдать её без защиты. maps.Clone для nil вернёт nil, поэтому
//     пустой случай обрабатываем отдельно.
//   - Нулевое значение полезно: пользователь пишет `var c Counter`, а карту
//     мы создаём при первой записи.
//
// Что обычно спрашивают дальше:
//   - sync.Map: когда она лучше мьютекса с картой?
//   - Как протестировать гонки? (go test -race, он нужен cgo/gcc.)
// ============================================================================

// Counter считает события по строковым ключам.
type Counter struct {
	mu sync.Mutex
	m  map[string]int
}

func (c *Counter) Add(key string, delta int) int {
	c.mu.Lock()
	defer c.mu.Unlock()
	if c.m == nil {
		c.m = make(map[string]int)
	}
	c.m[key] += delta
	return c.m[key]
}

func (c *Counter) Inc(key string) int {
	return c.Add(key, 1)
}

func (c *Counter) Get(key string) int {
	c.mu.Lock()
	defer c.mu.Unlock()
	return c.m[key]
}

func (c *Counter) Snapshot() map[string]int {
	c.mu.Lock()
	defer c.mu.Unlock()
	if c.m == nil {
		return map[string]int{}
	}
	return maps.Clone(c.m)
}

func (c *Counter) Reset(key string) {
	c.mu.Lock()
	defer c.mu.Unlock()
	delete(c.m, key)
}

func (c *Counter) Len() int {
	c.mu.Lock()
	defer c.mu.Unlock()
	return len(c.m)
}
