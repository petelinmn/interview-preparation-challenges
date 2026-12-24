//go:build !solution

package safe

import "io"

// ============================================================================
// Урок 10: panic и recover. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/10_panic
//           go test -tags solution ./tutorial/10_panic   (против решения)
//
// ============================================================================

// Safe вызывает f и превращает панику в ошибку вида "panic: <значение>".
// Если f не паникует, возвращает nil. Если значением паники была ошибка
// (error), результат должен оборачивать её (%w), чтобы errors.Is и
// errors.As работали.
//
// Подсказка: именованный результат err и defer с recover().
func Safe(f func()) (err error) {
	panic("not implemented")
}

// RunAll выполняет все функции по очереди через Safe и возвращает срез
// ошибок той же длины: errs[i] — результат i-й функции (nil, если успешно).
// Паника одной функции не мешает остальным.
func RunAll(fs []func()) []error {
	panic("not implemented")
}

// CloseAll закрывает все closers в ОБРАТНОМ порядке (как defer) и обязательно
// пытается закрыть все, даже если часть закрытий вернула ошибки. Возвращает
// объединение всех ошибок (errors.Join) или nil.
func CloseAll(closers ...io.Closer) error {
	panic("not implemented")
}

// MustPositive возвращает n, а при n <= 0 паникует с ошибкой
// "not positive: <n>" (значение паники — error). Это соглашение Must.
func MustPositive(n int) int {
	panic("not implemented")
}
