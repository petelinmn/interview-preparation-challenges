//go:build !solution

package timelesson

import "time"

// ============================================================================
// Урок 20: время. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/20_time
//           go test -tags solution ./tutorial/20_time   (против решения)
//
// ============================================================================

// ParseDate разбирает дату "2006-01-02" и возвращает полночь этого дня в UTC.
// Несуществующие даты ("2023-02-29") и неверный формат — ошибка.
func ParseDate(s string) (time.Time, error) {
	panic("not implemented")
}

// DaysBetween возвращает число суток от даты a до даты b (обе в формате
// "2006-01-02"): DaysBetween("2024-01-01", "2024-03-01") == 60 (2024 високосный).
// Если b раньше a, число отрицательное. Ошибка разбора любой даты возвращается.
func DaysBetween(a, b string) (int, error) {
	panic("not implemented")
}

// FormatDuration записывает длительность по-человечески: часы, минуты,
// секунды через пробел, нулевые единицы опускаются, доли секунды
// отбрасываются:
//
//	3723s  -> "1h 2m 3s"      90*time.Minute -> "1h 30m"
//	45s    -> "45s"           25*time.Hour   -> "25h"
//	1500ms -> "1s"            0              -> "0s"
//	-90s   -> "-1m 30s"       999ms          -> "0s"
//
// Подсказка: d.Truncate(time.Second), знак вынеси отдельно, потом деление
// на time.Hour / time.Minute / time.Second.
func FormatDuration(d time.Duration) string {
	panic("not implemented")
}

// NextWeekday возвращает ближайший СТРОГО ПОСЛЕ from день недели wd с тем же
// временем суток и поясом: если from уже в нужный день недели, ответ через
// 7 дней.
//
// Подсказка: сколько дней вперёд: (wd - from.Weekday() + 7) % 7, ноль
// заменяется на 7; from.AddDate(0, 0, days).
func NextWeekday(from time.Time, wd time.Weekday) time.Time {
	panic("not implemented")
}

// AddWorkdays сдвигает t на n рабочих дней (суббота и воскресенье
// пропускаются), время суток сохраняется. n == 0 возвращает t как есть;
// n < 0 идёт назад. Пример: пятница + 1 рабочий день = понедельник.
func AddWorkdays(t time.Time, n int) time.Time {
	panic("not implemented")
}
