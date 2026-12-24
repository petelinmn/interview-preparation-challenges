//go:build !solution

package intervals

// ============================================================================
// Задача 22: интервалы — слияние, пропуски, загрузка
// ============================================================================
//
// Контекст. Календарь бронирований. Интервалы полуоткрытые [Start, End).
//
// Требования:
//  1. Merge(in []Interval) ([]Interval, error) — склеивает пересекающиеся и
//     касающиеся интервалы ([1,3) и [3,5) -> [1,5)). Результат отсортирован.
//     Входной срез НЕ изменяется. Интервал с Start >= End -> ErrInvalid.
//  2. FreeSlots(busy []Interval, dayStart, dayEnd int) ([]Interval, error) —
//     свободные промежутки внутри [dayStart, dayEnd) между занятыми
//     (busy любой: неотсортированный, пересекающийся, выходящий за границы
//     дня). Пустые промежутки не возвращаются. dayStart >= dayEnd -> ErrInvalid.
//  3. MaxOverlap(in []Interval) (int, error) — максимальное число
//     одновременно активных интервалов; касание не пересечение.
//  4. Insert(sorted []Interval, add Interval) ([]Interval, error) — вставка
//     в УЖЕ отсортированный список непересекающихся интервалов с
//     объединением; новый срез, исходный не меняется.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Открытые/закрытые границы? Время как
//      time.Time?)
//   - Почему сортируем копию, а не вход? (slices.Clone, sort.Slice.)
//   - Как sweep line решает MaxOverlap и почему при равных временах закрытие
//      идёт перед открытием?
//
// Проверка:  go test ./tasks/22_intervals
//            go test -tags solution ./tasks/22_intervals   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. slices.SortFunc(copy, func(a, b Interval) int { return cmp.Compare(a.Start, b.Start) }).
//  2. События: {t, +1} и {t, -1}, сортировка по (t, delta).
// ============================================================================

func Merge(in []Interval) ([]Interval, error) {
	panic("not implemented")
}

func FreeSlots(busy []Interval, dayStart, dayEnd int) ([]Interval, error) {
	panic("not implemented")
}

func MaxOverlap(in []Interval) (int, error) {
	panic("not implemented")
}

func Insert(sorted []Interval, add Interval) ([]Interval, error) {
	panic("not implemented")
}
