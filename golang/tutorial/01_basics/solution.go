//go:build solution

package basics

import (
	"fmt"
	"strconv"
)

// Разбор. MinMax: стартуем с первого элемента и сравниваем с остальными;
// именованные результаты min и max живут как обычные переменные.
// (Имена min и max затеняют встроенные функции min/max, в учебных целях
// это допустимо, но в рабочем коде лучше не затенять.)
func MinMax(nums []int) (min, max int, ok bool) {
	if len(nums) == 0 {
		return 0, 0, false
	}
	min, max = nums[0], nums[0]
	for _, n := range nums[1:] {
		if n < min {
			min = n
		}
		if n > max {
			max = n
		}
	}
	return min, max, true
}

var weekdayNames = [...]string{"Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"}

// Разбор. Массив имён индексируется самим значением; проверка границ
// обязательна, иначе выход за массив даст панику.
func (d Weekday) String() string {
	if d < 0 || int(d) >= len(weekdayNames) {
		return fmt.Sprintf("Weekday(%d)", int(d))
	}
	return weekdayNames[d]
}

func (d Weekday) IsWeekend() bool {
	return d == Saturday || d == Sunday
}

// Разбор. switch без выражения: порядок веток важен, первой должна идти
// проверка на 15 (оба условия сразу).
func FizzBuzz(n int) []string {
	out := make([]string, 0, max(n, 0))
	for i := 1; i <= n; i++ {
		switch {
		case i%15 == 0:
			out = append(out, "FizzBuzz")
		case i%3 == 0:
			out = append(out, "Fizz")
		case i%5 == 0:
			out = append(out, "Buzz")
		default:
			out = append(out, strconv.Itoa(i))
		}
	}
	return out
}

func Classify(n int) string {
	switch {
	case n < 0:
		return "negative"
	case n == 0:
		return "zero"
	case n < 10:
		return "small"
	default:
		return "large"
	}
}

func DivMod(a, b int) (q, r int, err error) {
	if b == 0 {
		return 0, 0, ErrDivideByZero
	}
	return a / b, a % b, nil
}
