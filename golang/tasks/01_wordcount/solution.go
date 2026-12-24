//go:build solution

package wordcount

import (
	"cmp"
	"slices"
	"strings"
	"unicode"
)

// ============================================================================
// РЕШЕНИЕ задачи 1. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Размер: если текст не помещается в память, читаем bufio.Scanner со
//     split-функцией bufio.ScanWords и считаем «на лету».
//   - Слово с дефисом или апострофом («don't») — одно слово или два?
//
// Разбор.
//   - FieldsFunc разбивает по рунам, а не по байтам, поэтому кириллица
//     обрабатывается верно. Индексация s[i] даёт байты, а не символы.
//   - Тай-брейк по слову нужен: порядок обхода map в Go случайный,
//     без него результат при равных частотах менялся бы от запуска к запуску.
//   - Для больших m и малого n выгоднее куча размера n; здесь сортировка
//     проще и достаточна.
//
// Что обычно спрашивают дальше:
//   - Как посчитать то же в нескольких горутинах (частичные карты и слияние)?
//   - Как найти top-n в потоке, если слов миллиарды (Count-Min Sketch)?
// ============================================================================

// TopWords возвращает n самых частых слов текста.
func TopWords(text string, n int) []WordCount {
	result := []WordCount{}
	if n <= 0 {
		return result
	}

	counts := map[string]int{}
	words := strings.FieldsFunc(text, func(r rune) bool {
		return !unicode.IsLetter(r) && !unicode.IsDigit(r)
	})
	for _, w := range words {
		counts[strings.ToLower(w)]++
	}

	for w, c := range counts {
		result = append(result, WordCount{Word: w, Count: c})
	}
	slices.SortFunc(result, func(a, b WordCount) int {
		if c := cmp.Compare(b.Count, a.Count); c != 0 {
			return c
		}
		return cmp.Compare(a.Word, b.Word)
	})

	if len(result) > n {
		result = result[:n]
	}
	return result
}
