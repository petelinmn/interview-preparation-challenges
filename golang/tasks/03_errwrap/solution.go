//go:build solution

package errwrap

import (
	"context"
	"errors"
	"fmt"
)

// ============================================================================
// РЕШЕНИЕ задачи 3. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Какие ошибки часть публичного контракта (sentinel/тип), а какие
//     внутренние? Всё, что вернули из пакета, пользователи начнут проверять.
//   - Где логировать? Один раз, на границе (обработчик), а не на каждом уровне.
//
// Разбор.
//   - %w кладёт исходную ошибку внутрь, и цепочка Unwrap позволяет errors.Is
//     и errors.As найти её на любой глубине. %v превратил бы ошибку в строку и
//     потерял бы тип.
//   - Sentinel (ErrNotFound) сравнивают через errors.Is, не через ==:
//     обёртка делает == ложным.
//   - Тип (*ValidationError) достают через errors.As, чтобы прочитать поля
//     (какое поле неверно) и ответить 400 с подробностями.
//   - Контекст в сообщении («user 42») нужен, чтобы по логу было понятно, о ком
//     речь, а тип ошибки при этом сохраняется.
//   - Для Temporary используем errors.As с интерфейсом: так находится любая
//     обёртка, реализующая метод, например net.Error.
//   - context.DeadlineExceeded считаем ретраибл: сервис мог быть медленным.
//     Canceled — нет: решение остановиться приняли мы сами.
//
// Что обычно спрашивают дальше:
//   - errors.Join и множественные ошибки.
//   - Как превращать ошибки в HTTP-статусы в одном месте.
// ============================================================================

func GetUser(ctx context.Context, repo Repo, id int) (User, error) {
	if id <= 0 {
		return User{}, &ValidationError{Field: "id", Reason: "must be positive"}
	}

	user, err := repo.Get(ctx, id)
	if err != nil {
		if errors.Is(err, ErrNotFound) {
			return User{}, fmt.Errorf("user %d: %w", id, ErrNotFound)
		}
		return User{}, fmt.Errorf("get user %d: %w", id, err)
	}

	if user.Email == "" {
		return User{}, fmt.Errorf("user %d: %w", id, &ValidationError{Field: "email", Reason: "empty"})
	}
	return user, nil
}

func IsRetryable(err error) bool {
	if err == nil {
		return false
	}
	if errors.Is(err, ErrNotFound) || errors.Is(err, context.Canceled) {
		return false
	}
	var validation *ValidationError
	if errors.As(err, &validation) {
		return false
	}
	if errors.Is(err, context.DeadlineExceeded) {
		return true
	}
	var temporary interface{ Temporary() bool }
	if errors.As(err, &temporary) {
		return temporary.Temporary()
	}
	return false
}
