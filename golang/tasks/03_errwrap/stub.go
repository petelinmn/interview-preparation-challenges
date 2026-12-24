//go:build !solution

package errwrap

import "context"

// ============================================================================
// Задача 3: ошибки в Go — обёртки, Is и As
// ============================================================================
//
// Контекст. Сервисный слой получает пользователя из хранилища. Вызывающий код
// (HTTP-обработчик) решает по ошибке, что ответить: 404, 400 или повторить.
// Для этого ошибки нельзя «стирать» через fmt.Errorf("%v") — нужны обёртки.
//
// Требования (GetUser):
//  1. id <= 0 -> *ValidationError{Field: "id", Reason: "must be positive"}.
//     Хранилище не вызывается.
//  2. Хранилище вернуло ErrNotFound (в любой обёртке) -> вернуть ошибку,
//     для которой errors.Is(err, ErrNotFound) истинно, а текст содержит id
//     («user 42: not found»).
//  3. Любая другая ошибка хранилища оборачивается с контекстом
//     («get user 42: ...») через %w: errors.Is и errors.As видят исходную
//     ошибку, в том числе context.Canceled и context.DeadlineExceeded.
//  4. Хранилище вернуло пользователя с пустым Email -> ошибка, для которой
//     errors.As видит *ValidationError{Field: "email"}; текст содержит id.
//  5. Успех — пользователь и nil.
//
// Требования (IsRetryable):
//  6. nil -> false. ErrNotFound и *ValidationError -> false.
//  7. context.DeadlineExceeded -> true. context.Canceled -> false (вызывающий
//     сам отказался ждать).
//  8. Ошибка (в любой обёртке), у которой есть метод Temporary() bool и он
//     возвращает true -> true. Остальное -> false.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Как ошибки уйдут в HTTP-коды? Нужны
//     ли sentinel-ошибки или типы? Логируем на каком уровне?)
//   - Чем %w отличается от %v? Зачем нужен Unwrap?
//   - Чем errors.Is отличается от errors.As? Когда нужен sentinel, а когда тип?
//   - Почему сравнивать err == ErrNotFound ненадёжно?
//
// Проверка:  go test ./tasks/03_errwrap
//            go test -tags solution ./tasks/03_errwrap   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. fmt.Errorf("user %d: %w", id, err) создаёт обёртку.
//  2. Для интерфейса: var t interface{ Temporary() bool }; errors.As(err, &t).
// ============================================================================

func GetUser(ctx context.Context, repo Repo, id int) (User, error) {
	panic("not implemented")
}

func IsRetryable(err error) bool {
	panic("not implemented")
}
