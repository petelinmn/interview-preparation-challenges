//go:build !solution

package ctxlesson

import (
	"context"
	"time"
)

// ============================================================================
// Урок 16: context. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/16_context
//           go test -tags solution ./tutorial/16_context   (против решения)
//
// ============================================================================

// SleepCtx ждёт d или отмены контекста — что наступит раньше.
// Возвращает nil, если прождали d, и ctx.Err(), если контекст отменён
// (в том числе если он уже был отменён до вызова, даже при d == 0).
//
// Подсказка: сначала проверь ctx.Err(), потом select с time.NewTimer и
// ctx.Done(); таймер остановить через defer timer.Stop().
func SleepCtx(ctx context.Context, d time.Duration) error {
	panic("not implemented")
}

// SumUntil складывает числа из in, пока канал не закрыт (тогда возвращает
// сумму и nil) или пока контекст не отменён (тогда возвращает сумму на
// этот момент и ctx.Err()).
func SumUntil(ctx context.Context, in <-chan int) (int, error) {
	panic("not implemented")
}

// CallWithTimeout создаёт из контекста Background дочерний с таймаутом d,
// вызывает f с ним и возвращает результаты f. Функция f обязана сама
// отслеживать ctx.Done(): CallWithTimeout лишь создаёт и освобождает контекст.
func CallWithTimeout(d time.Duration, f func(ctx context.Context) (string, error)) (string, error) {
	panic("not implemented")
}

// WithUser возвращает контекст с идентификатором пользователя.
// Ключ должен быть значением СОБСТВЕННОГО неэкспортируемого типа, чтобы не
// конфликтовать с чужими ключами (в том числе со строкой "user").
func WithUser(ctx context.Context, id string) context.Context {
	panic("not implemented")
}

// UserFrom достаёт идентификатор, положенный WithUser. Если его нет,
// возвращает "", false.
func UserFrom(ctx context.Context) (string, bool) {
	panic("not implemented")
}
