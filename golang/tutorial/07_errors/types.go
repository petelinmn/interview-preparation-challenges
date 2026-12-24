package errorsx

import "errors"

// ErrNotFound — запись не найдена.
var ErrNotFound = errors.New("not found")

// ValidationError описывает ошибку проверки одного поля.
type ValidationError struct {
	Field string
	Msg   string
}

func (e *ValidationError) Error() string {
	return e.Field + ": " + e.Msg
}

// User — данные для проверки.
type User struct {
	Name  string
	Age   int
	Email string
}
