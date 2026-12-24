//go:build solution

package testingx

import (
	"strings"
	"unicode"
)

// Разбор. Проходим по рунам. Пока идут буквы и цифры, пишем их. Любой другой
// символ лишь запоминает «нужен разделитель» (pendingDash); он будет записан
// перед следующим словом, поэтому ведущих, хвостовых и повторных '-' не бывает.
func Slugify(s string) string {
	var b strings.Builder
	pendingDash := false
	for _, r := range s {
		if unicode.IsLetter(r) || unicode.IsDigit(r) {
			if pendingDash && b.Len() > 0 {
				b.WriteByte('-')
			}
			pendingDash = false
			b.WriteRune(unicode.ToLower(r))
		} else {
			pendingDash = true
		}
	}
	return b.String()
}
