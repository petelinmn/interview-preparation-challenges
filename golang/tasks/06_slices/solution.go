//go:build solution

package sliceutil

// ============================================================================
// РЕШЕНИЕ задачи 6. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Допустимо ли менять входной срез? Если да, RemoveAt можно сделать
//     быстрее через append(s[:i], s[i+1:]...), но вызывающий увидит изменения
//     в своих данных. Это и есть «сюрприз».
//
// Разбор.
//   - append(s[:i], s[i+1:]...) переписывает исходный массив: все другие срезы
//     над ним увидят сдвиг. Поэтому копируем в новый массив.
//   - FilterInPlace — классический приём «пишущий указатель»: out делит
//     массив с s, пишем не быстрее, чем читаем, поэтому чтение не затирается.
//     Обнуление хвоста нужно для срезов указателей: иначе «удалённые»
//     элементы остаются достижимыми и не собираются GC (утечка памяти).
//   - Chunk: s[i:end:end] ограничивает ёмкость. Без этого append(chunk0, x)
//     записал бы x в первый элемент следующего чанка.
//   - Dedup: map[T]struct{} как множество; порядок идёт по срезу, а не по
//     карте, поэтому результат детерминирован.
//
// Что обычно спрашивают дальше:
//   - slices.Delete, slices.Compact, slices.Clip — что из этого есть в stdlib.
//   - Что напечатает код, где две горутины append'ят в один срез с запасом ёмкости?
// ============================================================================

func RemoveAt[T any](s []T, i int) ([]T, error) {
	if i < 0 || i >= len(s) {
		return nil, ErrIndex
	}
	out := make([]T, 0, len(s)-1)
	out = append(out, s[:i]...)
	out = append(out, s[i+1:]...)
	return out, nil
}

func FilterInPlace[T any](s []T, keep func(T) bool) []T {
	out := s[:0]
	for _, v := range s {
		if keep(v) {
			out = append(out, v)
		}
	}
	clear(s[len(out):])
	return out
}

func Chunk[T any](s []T, size int) [][]T {
	if size <= 0 {
		panic("sliceutil: chunk size must be positive")
	}
	chunks := make([][]T, 0, (len(s)+size-1)/size)
	for i := 0; i < len(s); i += size {
		end := min(i+size, len(s))
		chunks = append(chunks, s[i:end:end])
	}
	return chunks
}

func Dedup[T comparable](s []T) []T {
	seen := make(map[T]struct{}, len(s))
	out := make([]T, 0, len(s))
	for _, v := range s {
		if _, ok := seen[v]; ok {
			continue
		}
		seen[v] = struct{}{}
		out = append(out, v)
	}
	return out
}
