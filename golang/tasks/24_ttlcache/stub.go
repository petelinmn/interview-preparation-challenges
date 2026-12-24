//go:build !solution

package ttlcache

import "time"

// ============================================================================
// Задача 24: кэш с временем жизни (TTL) и потокобезопасностью
// ============================================================================
//
// Контекст. Сервис кэширует ответы внешнего API на ограниченное время. Кэш
// читают и пишут много горутин.
//
// Требования (Cache[K comparable, V any]):
//  1. New[K, V](ttl time.Duration, maxSize int) *Cache[K, V]. ttl <= 0 — записи
//     не истекают; maxSize <= 0 — размер не ограничен.
//  2. Set(key, value) и SetTTL(key, value, ttl) (ttl записи переопределяет
//     общий). Get(key) (V, bool): просроченная запись — «нет» (и удаляется).
//     Запись жива, пока time.Since(создание) < ttl.
//  3. При переполнении maxSize вытесняется запись, которая истекает раньше
//     всех (при равенстве — любая); просроченные удаляются в первую очередь.
//     Перезапись существующего ключа ничего не вытесняет.
//  4. GetOrLoad(key, load func() (V, error)) (V, error): возвращает значение из
//     кэша или вызывает load, кладёт результат и возвращает его. Для ОДНОГО
//     ключа load выполняется не более одного раза одновременно: параллельные
//     вызовы GetOrLoad ждут первый (singleflight). Ошибка load не кэшируется
//     и возвращается всем ждавшим.
//  5. Len() считает только живые записи; Delete(key); Purge() int удаляет все
//     просроченные и возвращает их число.
//  6. Потокобезопасность: тесты запускаются с -race (если доступно).
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Фоновая очистка или ленивая? Нужна
//      ли статистика hit/miss? Что делать с «штормом» при истечении популярного
//      ключа?)
//   - sync.Mutex или sync.RWMutex? Когда RWMutex хуже?
//   - Почему load нельзя вызывать под общим мьютексом?
//
// Проверка:  go test ./tasks/24_ttlcache
//            go test -tags solution ./tasks/24_ttlcache   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. Структура записи: value, expiresAt time.Time (нулевое время — вечно).
//  2. Для GetOrLoad: map[K]*call, где call{done chan struct{}, value, err}.
// ============================================================================

func New[K comparable, V any](ttl time.Duration, maxSize int) *Cache[K, V] {
	panic("not implemented")
}

func (c *Cache[K, V]) Set(key K, value V) {
	panic("not implemented")
}

func (c *Cache[K, V]) SetTTL(key K, value V, ttl time.Duration) {
	panic("not implemented")
}

func (c *Cache[K, V]) Get(key K) (V, bool) {
	panic("not implemented")
}

func (c *Cache[K, V]) GetOrLoad(key K, load func() (V, error)) (V, error) {
	panic("not implemented")
}

func (c *Cache[K, V]) Delete(key K) {
	panic("not implemented")
}

func (c *Cache[K, V]) Len() int {
	panic("not implemented")
}

func (c *Cache[K, V]) Purge() int {
	panic("not implemented")
}
