//go:build !solution

package stringsx

// ============================================================================
// Урок 2: строки. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/02_strings
//           go test -tags solution ./tutorial/02_strings   (против решения)
//
// ============================================================================

// Reverse возвращает строку, в которой символы идут в обратном порядке.
// Работает по рунам, поэтому кириллица и эмодзи не ломаются:
// Reverse("привет") == "тевирп".
//
// Подсказка: []rune(s), обмен с двух концов, string(runes).
func Reverse(s string) string {
	panic("not implemented")
}

// Initials возвращает заглавные первые буквы слов: "иван петрович сидоров" -> "ИПС".
// Слова разделяются любыми пробельными символами, лишние пробелы игнорируются.
// Пустая строка даёт пустую строку.
//
// Подсказка: strings.Fields, первая руна слова, unicode.ToUpper.
func Initials(name string) string {
	panic("not implemented")
}

// JoinNonEmpty склеивает непустые части через sep: JoinNonEmpty("-", "a", "", "b") == "a-b".
// Если непустых частей нет — пустая строка.
//
// Подсказка: variadic-параметр parts ...string, strings.Builder или собери срез и strings.Join.
func JoinNonEmpty(sep string, parts ...string) string {
	panic("not implemented")
}

// ParseKeyValues разбирает строку вида "a=1, b=2" в карту.
// Пары разделены запятыми, ключ и значение — знаком '=', пробелы по краям
// ключа и значения отбрасываются. Пустая строка даёт пустую (не nil) карту.
//
// Ошибки:
//   - в паре нет '=' -> ошибка с текстом, содержащим `bad pair "<пара>"`;
//   - значение не число -> ошибка, оборачивающая ошибку strconv (проверяется
//     через errors.Is(err, strconv.ErrSyntax)), текст содержит пару.
//
// Подсказка: strings.Split, strings.Cut, strings.TrimSpace, strconv.Atoi,
// fmt.Errorf с глаголом %w.
func ParseKeyValues(s string) (map[string]int, error) {
	panic("not implemented")
}

// Describe форматирует данные одной строкой по шаблону
// `name="Ann" age=30 balance=1234.50` (имя в кавычках, баланс с двумя знаками).
//
// Подсказка: fmt.Sprintf и глаголы %q, %d, %.2f.
func Describe(name string, age int, balance float64) string {
	panic("not implemented")
}
