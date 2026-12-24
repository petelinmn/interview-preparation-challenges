//go:build solution

package errorsx

import (
	"errors"
	"fmt"
	"strings"
)

// Разбор. %w сохраняет исходную ошибку в цепочке, %q добавляет имя в кавычках.
func Find(users map[string]int, name string) (int, error) {
	age, ok := users[name]
	if !ok {
		return 0, fmt.Errorf("find %q: %w", name, ErrNotFound)
	}
	return age, nil
}

func IsNotFound(err error) bool {
	return errors.Is(err, ErrNotFound)
}

// problems собирает все нарушения правил по порядку.
func problems(u User) []error {
	var errs []error
	if u.Name == "" {
		errs = append(errs, &ValidationError{Field: "name", Msg: "required"})
	}
	if u.Age < 0 || u.Age > 150 {
		errs = append(errs, &ValidationError{Field: "age", Msg: "out of range"})
	}
	if !strings.Contains(u.Email, "@") {
		errs = append(errs, &ValidationError{Field: "email", Msg: "invalid"})
	}
	return errs
}

// Разбор. Возвращаем error-интерфейс напрямую, а в конце — явный nil:
// объявленная переменная типа *ValidationError, положенная в error,
// дала бы «типизированный nil» (см. LESSON.md, урок 6).
func Validate(u User) error {
	if errs := problems(u); len(errs) > 0 {
		return errs[0]
	}
	return nil
}

// errors.Join(nil...) возвращает nil, поэтому отдельная проверка не нужна.
func ValidateAll(u User) error {
	return errors.Join(problems(u)...)
}

func FieldOf(err error) (string, bool) {
	var ve *ValidationError
	if errors.As(err, &ve) {
		return ve.Field, true
	}
	return "", false
}
