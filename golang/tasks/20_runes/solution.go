//go:build solution

package runes

import (
	"strings"
	"unicode"
	"unicode/utf8"
)

// ============================================================================
// РЕШЕНИЕ задачи 20. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: графемы (эмодзи с модификаторами), нормализация Unicode
// (golang.org/x/text/unicode/norm — вне стандартной библиотеки), локали.
//
// Разбор.
//   - string — неизменяемая последовательность байт. len(s) считает байты,
//     range по строке выдаёт руны (кодовые точки) вместе со смещением.
//     []rune(s) копирует в срез рун: безопасно разворачивать и обрезать, но
//     платим O(n) памяти.
//   - Обрезать строку по байтам нельзя: можно разрезать руну пополам и получить
//     невалидный UTF-8. Поэтому считаем руны.
//   - Многие «буквы» пользователя — несколько рун (é как e + U+0301, флаги,
//     эмодзи с оттенком кожи). Для UI-обрезки нужны графемные кластеры; в
//     интервью достаточно оговорить ограничение.
//   - Палиндром: фильтруем только буквы и цифры, приводим к нижнему регистру
//     (unicode.ToLower), сравниваем с двух концов.
//   - strings.Builder с Grow избегает лишних аллокаций при сборке результата.
//
// Что обычно спрашивают дальше:
//   - Почему range по строке и по []byte дают разное? Что делает strings.Map?
//   - Как проверить валидность UTF-8 (utf8.ValidString)?
// ============================================================================

func Reverse(s string) string {
	runes := []rune(s)
	for i, j := 0, len(runes)-1; i < j; i, j = i+1, j-1 {
		runes[i], runes[j] = runes[j], runes[i]
	}
	return string(runes)
}

func Truncate(s string, max int) string {
	if max <= 0 {
		return ""
	}
	if utf8.RuneCountInString(s) <= max {
		return s
	}
	runes := []rune(s)
	return string(runes[:max-1]) + "…"
}

func IsPalindrome(s string) bool {
	var letters []rune
	for _, r := range s {
		if unicode.IsLetter(r) || unicode.IsDigit(r) {
			letters = append(letters, unicode.ToLower(r))
		}
	}
	for i, j := 0, len(letters)-1; i < j; i, j = i+1, j-1 {
		if letters[i] != letters[j] {
			return false
		}
	}
	return true
}

func Initials(name string) string {
	words := strings.FieldsFunc(name, func(r rune) bool { return unicode.IsSpace(r) || r == '-' })
	var b strings.Builder
	for _, w := range words {
		r, _ := utf8.DecodeRuneInString(w)
		b.WriteRune(unicode.ToUpper(r))
	}
	return b.String()
}

func ByteLen(s string) int { return len(s) }

func RuneLen(s string) int { return utf8.RuneCountInString(s) }
