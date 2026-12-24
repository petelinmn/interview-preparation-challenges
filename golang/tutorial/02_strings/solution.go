//go:build solution

package stringsx

import (
	"fmt"
	"strconv"
	"strings"
	"unicode"
)

// Разбор. Строку нельзя переворачивать по байтам: многобайтовая руна
// развалится. Конвертация в []rune раскладывает строку на кодовые точки.
// (Комбинирующие символы и составные эмодзи при этом всё равно могут
// разъехаться: полноценно это решают библиотеки работы с графемами.)
func Reverse(s string) string {
	r := []rune(s)
	for i, j := 0, len(r)-1; i < j; i, j = i+1, j-1 {
		r[i], r[j] = r[j], r[i]
	}
	return string(r)
}

func Initials(name string) string {
	var b strings.Builder
	for _, w := range strings.Fields(name) {
		for _, r := range w {
			b.WriteRune(unicode.ToUpper(r))
			break // нужна только первая руна
		}
	}
	return b.String()
}

func JoinNonEmpty(sep string, parts ...string) string {
	kept := make([]string, 0, len(parts))
	for _, p := range parts {
		if p != "" {
			kept = append(kept, p)
		}
	}
	return strings.Join(kept, sep)
}

// Разбор. strings.Cut делит по первому вхождению разделителя и сообщает,
// был ли он. %w в Errorf сохраняет исходную ошибку для errors.Is/As.
func ParseKeyValues(s string) (map[string]int, error) {
	out := make(map[string]int)
	if strings.TrimSpace(s) == "" {
		return out, nil
	}
	for _, pair := range strings.Split(s, ",") {
		key, val, ok := strings.Cut(pair, "=")
		if !ok {
			return nil, fmt.Errorf("bad pair %q", strings.TrimSpace(pair))
		}
		n, err := strconv.Atoi(strings.TrimSpace(val))
		if err != nil {
			return nil, fmt.Errorf("pair %q: %w", strings.TrimSpace(pair), err)
		}
		out[strings.TrimSpace(key)] = n
	}
	return out, nil
}

func Describe(name string, age int, balance float64) string {
	return fmt.Sprintf("name=%q age=%d balance=%.2f", name, age, balance)
}
