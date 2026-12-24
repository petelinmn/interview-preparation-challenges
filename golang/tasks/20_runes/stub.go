//go:build !solution

package runes

// ============================================================================
// Задача 20: строки, руны и байты
// ============================================================================
//
// Контекст. Сервис отображает имена пользователей на разных языках. Строки в
// Go — это байты в UTF-8; индексация даёт байты, range — руны.
//
// Требования:
//  1. Reverse(s string) string — разворачивает строку по РУНАМ ("привет" ->
//     "тевирп"). Некорректные байты UTF-8 заменяй на utf8.RuneError (как делает
//     range). Пустая строка -> пустая.
//  2. Truncate(s string, max int) string — обрезает до max РУН; если строка была
//     длиннее, в конец добавляется "…" (одна руна), и ИТОГО не больше max рун
//     (то есть берётся max-1 руна + "…"). max <= 0 -> "". Если max == 1 и
//     строка длиннее — только "…". Не режет руну пополам.
//  3. IsPalindrome(s string) bool — игнорирует регистр, пробелы и знаки
//     препинания; сравнивает только буквы и цифры (unicode.IsLetter/IsDigit).
//     "А роза упала на лапу Азора" — палиндром. Пустая строка — палиндром.
//  4. Initials(name string) string — первые буквы слов в верхнем регистре:
//     "ivan  petrov-sidorov" -> "IPS" (слова разделяют пробелы и дефисы).
//  5. ByteLen и RuneLen — длина в байтах и рунах (для демонстрации разницы).
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Нужна ли работа с графемами —
//     эмодзи с модификаторами, комбинируемые символы? Нормализация NFC?)
//   - Чем []rune(s) отличается от []byte(s)? Что стоит конвертация?
//   - Что вернёт len("привет")?
//
// Проверка:  go test ./tasks/20_runes
//            go test -tags solution ./tasks/20_runes   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. []rune(s) для обращения; utf8.RuneCountInString для подсчёта.
//  2. strings.FieldsFunc для разбиения слов.
// ============================================================================

func Reverse(s string) string {
	panic("not implemented")
}

func Truncate(s string, max int) string {
	panic("not implemented")
}

func IsPalindrome(s string) bool {
	panic("not implemented")
}

func Initials(name string) string {
	panic("not implemented")
}

func ByteLen(s string) int {
	panic("not implemented")
}

func RuneLen(s string) int {
	panic("not implemented")
}
