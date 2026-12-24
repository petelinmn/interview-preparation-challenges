//go:build solution

package lru

import (
	"container/list"
	"errors"
	"sync"
)

// ============================================================================
// РЕШЕНИЕ задачи 16. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - TTL: хранить срок годности в записи и проверять при Get; фоновая очистка
//     не обязательна.
//   - Очень горячий кэш: один мьютекс становится узким местом, тогда
//     шардируют по хешу ключа на несколько независимых LRU.
//
// Разбор.
//   - Карта даёт поиск за O(1), двусвязный список — O(1) перенос в начало и
//     удаление конца. По отдельности ни одна структура не даёт обоих свойств.
//   - Get меняет порядок, значит это запись, и RWMutex.RLock для него не
//     годится. Peek — настоящее чтение, но для простоты тоже под общим Mutex.
//   - Обновление существующего ключа не должно вытеснять: проверяем наличие
//     ДО проверки ёмкости.
//   - Колбэк вызывается после Unlock. Если вызвать его под мьютексом, колбэк
//     вроде «записать в лог размер кэша» (c.Len()) заблокировался бы на том же
//     мьютексе навсегда: sync.Mutex не реентерабелен.
//   - Нулевое значение V возвращаем через именованный результат/var zero V:
//     в дженериках иначе не записать «пустое».
//
// Что обычно спрашивают дальше:
//   - Как добавить TTL? Как сделать LFU или 2Q?
//   - Как избежать cache stampede (см. задачу 13, singleflight)?
// ============================================================================

type entry[K comparable, V any] struct {
	key   K
	value V
}

// Cache — LRU-кэш фиксированной ёмкости.
type Cache[K comparable, V any] struct {
	capacity int
	onEvict  func(K, V)

	mu    sync.Mutex
	items map[K]*list.Element
	order *list.List // front — самый свежий
}

func New[K comparable, V any](capacity int, onEvict func(key K, value V)) (*Cache[K, V], error) {
	if capacity < 1 {
		return nil, errors.New("lru: capacity must be >= 1")
	}
	return &Cache[K, V]{
		capacity: capacity,
		onEvict:  onEvict,
		items:    make(map[K]*list.Element, capacity),
		order:    list.New(),
	}, nil
}

func (c *Cache[K, V]) Put(key K, value V) {
	var evicted *entry[K, V]

	c.mu.Lock()
	if el, ok := c.items[key]; ok {
		el.Value.(*entry[K, V]).value = value
		c.order.MoveToFront(el)
		c.mu.Unlock()
		return
	}
	if c.order.Len() >= c.capacity {
		oldest := c.order.Back()
		evicted = oldest.Value.(*entry[K, V])
		c.order.Remove(oldest)
		delete(c.items, evicted.key)
	}
	c.items[key] = c.order.PushFront(&entry[K, V]{key: key, value: value})
	c.mu.Unlock()

	if evicted != nil && c.onEvict != nil {
		c.onEvict(evicted.key, evicted.value)
	}
}

func (c *Cache[K, V]) Get(key K) (V, bool) {
	c.mu.Lock()
	defer c.mu.Unlock()
	el, ok := c.items[key]
	if !ok {
		var zero V
		return zero, false
	}
	c.order.MoveToFront(el)
	return el.Value.(*entry[K, V]).value, true
}

func (c *Cache[K, V]) Peek(key K) (V, bool) {
	c.mu.Lock()
	defer c.mu.Unlock()
	el, ok := c.items[key]
	if !ok {
		var zero V
		return zero, false
	}
	return el.Value.(*entry[K, V]).value, true
}

func (c *Cache[K, V]) Remove(key K) bool {
	c.mu.Lock()
	defer c.mu.Unlock()
	el, ok := c.items[key]
	if !ok {
		return false
	}
	c.order.Remove(el)
	delete(c.items, key)
	return true
}

func (c *Cache[K, V]) Len() int {
	c.mu.Lock()
	defer c.mu.Unlock()
	return c.order.Len()
}

func (c *Cache[K, V]) Keys() []K {
	c.mu.Lock()
	defer c.mu.Unlock()
	keys := make([]K, 0, c.order.Len())
	for el := c.order.Front(); el != nil; el = el.Next() {
		keys = append(keys, el.Value.(*entry[K, V]).key)
	}
	return keys
}
