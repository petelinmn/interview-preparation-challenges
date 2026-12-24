package batcher

import (
	"errors"
	"time"
)

// ErrClosed — Batcher закрыт и новых элементов не принимает.
var ErrClosed = errors.New("batcher closed")

// Config настраивает Batcher.
type Config[T any] struct {
	// MaxSize — размер пачки, при достижении которого она отправляется сразу.
	MaxSize int
	// MaxWait — сколько максимум ждать с момента появления ПЕРВОГО элемента пачки.
	MaxWait time.Duration
	// Flush отправляет пачку (например, одним запросом в БД). Обязателен.
	Flush func(batch []T) error
	// OnError вызывается, если Flush вернул ошибку. Может быть nil.
	OnError func(batch []T, err error)
}
