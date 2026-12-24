//go:build !solution

package basics

// ============================================================================
// Урок 1: основы. Упражнения
// ============================================================================
//
// Читай LESSON.md, затем реализуй функции. Проверка:
//   go test ./tutorial/01_basics
//   go test -tags solution ./tutorial/01_basics   (против решения)
//
// ============================================================================

// MinMax возвращает наименьший и наибольший элементы среза.
// Для пустого среза возвращает 0, 0, false.
//
// Подсказка: несколько возвращаемых значений; начни с nums[0].
func MinMax(nums []int) (min, max int, ok bool) {
	panic("not implemented")
}

// String возвращает короткое имя дня: "Mon", "Tue", "Wed", "Thu", "Fri",
// "Sat", "Sun". Для значения вне диапазона — "Weekday(N)", где N — число
// (например, "Weekday(9)" или "Weekday(-1)").
//
// Подсказка: switch или массив имён; fmt.Sprintf("Weekday(%d)", int(d)).
func (d Weekday) String() string {
	panic("not implemented")
}

// IsWeekend сообщает, суббота ли это или воскресенье.
func (d Weekday) IsWeekend() bool {
	panic("not implemented")
}

// FizzBuzz возвращает строки для чисел от 1 до n: "Fizz" для кратных 3,
// "Buzz" для кратных 5, "FizzBuzz" для кратных обоим, иначе само число
// строкой. Для n <= 0 — пустой срез.
//
// Подсказка: switch без выражения; strconv.Itoa.
func FizzBuzz(n int) []string {
	panic("not implemented")
}

// Classify возвращает "negative" для n < 0, "zero" для 0, "small" для 1..9
// и "large" для 10 и больше.
func Classify(n int) string {
	panic("not implemented")
}

// DivMod возвращает частное и остаток от деления a на b (как в C#: частное
// усекается к нулю, знак остатка совпадает со знаком a).
// При b == 0 возвращает ErrDivideByZero.
//
// Подсказка: операторы / и %.
func DivMod(a, b int) (q, r int, err error) {
	panic("not implemented")
}
