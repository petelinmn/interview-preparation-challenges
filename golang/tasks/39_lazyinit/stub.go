//go:build !solution

package lazyinit

import (
	"context"
	"time"
)

// ============================================================================
// Задача 39: ленивая инициализация (sync.Once и его пределы)
// ============================================================================
//
// Контекст. Тяжёлый ресурс (клиент БД, конфиг из сети) нужно создать один раз
// и лениво, потокобезопасно. sync.Once подходит не всегда: если создание
// упало, Once запомнит неудачу навсегда (а повторить хочется).
//
// Требования:
//  1. Lazy[T]: NewLazy[T any](init func() (T, error)) *Lazy[T].
//     Get() (T, error): первый вызов выполняет init; параллельные вызовы ждут
//     результата и init не дублируют. УСПЕХ кэшируется навсегда. ОШИБКА —
//     не кэшируется: следующий Get после неудачи снова вызывает init (один
//     из ожидавших, остальные ждут его результата).
//  2. Если init паникует — паника пробрасывается вызвавшему, ожидающие
//     получают ошибку ErrInitPanicked (а не зависают), а следующий Get
//     пробует снова.
//  3. GetCtx(ctx) (T, error): ожидание можно прервать контекстом: вернуть
//     ctx.Err(), НЕ отменяя сам init (его результат достанется следующим
//     вызовам). Запуск init только один, даже если инициатор ушёл по ctx.
//  4. Reset(): сбрасывает закэшированный УСПЕХ (следующий Get вызовет init
//     заново). Идущий в этот момент init не прерывается.
//  5. TTLValue[T]: NewTTLValue(ttl, init) — как Lazy, но успех действителен
//     ttl; по истечении следующий Get обновляет значение. Если обновление
//     упало, а старое значение ещё есть — вернуть старое значение И ошибку
//     nil (stale-while-error), ошибку при этом не терять: LastErr() error.
//  6. Нельзя держать мьютекс во время init.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Нужен ли повтор при ошибке? Backoff
//      между попытками? Можно ли отдавать устаревшее?)
//   - sync.OnceValues (Go 1.21+) — когда хватает, а когда нет?
//   - Что произойдёт со sync.Once, если init паникует?
//
// Проверка:  go test ./tasks/39_lazyinit
//            go test -tags solution ./tasks/39_lazyinit   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. Состояние: done bool, val T, flight *flight (канал done + результат).
//  2. Инициатор запускает init в defer-защищённой функции и закрывает канал.
// ============================================================================

var (
	_ = context.Background
	_ = time.Second
)

func NewLazy[T any](init func() (T, error)) *Lazy[T] { panic("not implemented") }

func (l *Lazy[T]) Get() (T, error) { panic("not implemented") }

func (l *Lazy[T]) GetCtx(ctx context.Context) (T, error) { panic("not implemented") }

func (l *Lazy[T]) Reset() { panic("not implemented") }

func NewTTLValue[T any](ttl time.Duration, init func() (T, error)) *TTLValue[T] {
	panic("not implemented")
}

func (v *TTLValue[T]) Get() (T, error) { panic("not implemented") }

func (v *TTLValue[T]) LastErr() error { panic("not implemented") }
