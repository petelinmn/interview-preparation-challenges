//go:build !solution

package errorsx

// ============================================================================
// Урок 7: ошибки. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/07_errors
//           go test -tags solution ./tutorial/07_errors   (против решения)
//
// ============================================================================

// Find возвращает возраст пользователя по имени. Если имени нет в карте,
// возвращает 0 и ошибку, которая ОБОРАЧИВАЕТ ErrNotFound и содержит имя:
// текст ошибки — `find "bob": not found`.
//
// Подсказка: fmt.Errorf с %q и %w.
func Find(users map[string]int, name string) (int, error) {
	panic("not implemented")
}

// IsNotFound сообщает, есть ли ErrNotFound в цепочке ошибки (в том числе
// в обёрнутой несколько раз). Для nil возвращает false.
func IsNotFound(err error) bool {
	panic("not implemented")
}

// Validate проверяет пользователя и возвращает ПЕРВУЮ найденную проблему
// как *ValidationError (проверки идут в таком порядке):
//
//	Name пустое            -> Field "name",  Msg "required"
//	Age < 0 или Age > 150  -> Field "age",   Msg "out of range"
//	Email без символа '@'  -> Field "email", Msg "invalid"
//
// Если проблем нет, возвращает nil (именно nil, не типизированный nil!).
func Validate(u User) error {
	panic("not implemented")
}

// ValidateAll проверяет те же правила, но собирает ВСЕ проблемы в одну
// ошибку через errors.Join (по одной *ValidationError на проблему, в том же
// порядке). Если проблем нет, возвращает nil.
func ValidateAll(u User) error {
	panic("not implemented")
}

// FieldOf достаёт имя поля из *ValidationError, где бы он ни лежал в цепочке
// (в обёртке или в errors.Join). Если такой ошибки нет, возвращает "", false.
//
// Подсказка: errors.As. Для Join вернётся первая подходящая по порядку.
func FieldOf(err error) (string, bool) {
	panic("not implemented")
}
