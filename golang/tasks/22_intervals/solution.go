//go:build solution

package intervals

import (
	"cmp"
	"slices"
)

// ============================================================================
// РЕШЕНИЕ задачи 22. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: границы, тип времени, большие объёмы, нужен ли
// интервальное дерево для частых запросов.
//
// Разбор.
//   - Сортировка по началу — ключ: после неё достаточно сравнивать начало
//     очередного интервала с концом последнего объединённого. O(n log n).
//   - Сортируем КОПИЮ (slices.Clone): функции со срезами в Go не должны
//     незаметно переставлять данные вызывающего.
//   - FreeSlots = Merge(busy), затем промежутки между объединёнными
//     интервалами, обрезанные границами дня.
//   - MaxOverlap: события {t, +1} и {t, -1}; при равных t сначала закрытие
//     (delta = -1 < +1), иначе касание посчиталось бы пересечением.
//   - Insert в отсортированный список: три части — строго левее нового,
//     пересекающиеся (объединяются), строго правее; один проход O(n).
//   - Ошибка — sentinel (errors.Is), а не строка: вызывающий проверяет по значению.
//
// Что обычно спрашивают дальше:
//   - Интервальное дерево, задача про переговорные комнаты (куча).
// ============================================================================

func validate(in []Interval) error {
	for _, iv := range in {
		if iv.Start >= iv.End {
			return ErrInvalid
		}
	}
	return nil
}

func Merge(in []Interval) ([]Interval, error) {
	if err := validate(in); err != nil {
		return nil, err
	}
	sorted := slices.Clone(in)
	slices.SortFunc(sorted, func(a, b Interval) int { return cmp.Compare(a.Start, b.Start) })
	var result []Interval
	for _, iv := range sorted {
		if n := len(result); n > 0 && iv.Start <= result[n-1].End {
			result[n-1].End = max(result[n-1].End, iv.End)
		} else {
			result = append(result, iv)
		}
	}
	return result, nil
}

func FreeSlots(busy []Interval, dayStart, dayEnd int) ([]Interval, error) {
	if dayStart >= dayEnd {
		return nil, ErrInvalid
	}
	merged, err := Merge(busy)
	if err != nil {
		return nil, err
	}
	var free []Interval
	cursor := dayStart
	for _, iv := range merged {
		if iv.Start > cursor {
			end := min(iv.Start, dayEnd)
			if end > cursor {
				free = append(free, Interval{cursor, end})
			}
		}
		cursor = max(cursor, iv.End)
		if cursor >= dayEnd {
			return free, nil
		}
	}
	if cursor < dayEnd {
		free = append(free, Interval{cursor, dayEnd})
	}
	return free, nil
}

func MaxOverlap(in []Interval) (int, error) {
	if err := validate(in); err != nil {
		return 0, err
	}
	type event struct{ t, delta int }
	events := make([]event, 0, 2*len(in))
	for _, iv := range in {
		events = append(events, event{iv.Start, 1}, event{iv.End, -1})
	}
	slices.SortFunc(events, func(a, b event) int {
		if c := cmp.Compare(a.t, b.t); c != 0 {
			return c
		}
		return cmp.Compare(a.delta, b.delta)
	})
	best, cur := 0, 0
	for _, e := range events {
		cur += e.delta
		best = max(best, cur)
	}
	return best, nil
}

func Insert(sorted []Interval, add Interval) ([]Interval, error) {
	if add.Start >= add.End {
		return nil, ErrInvalid
	}
	if err := validate(sorted); err != nil {
		return nil, err
	}
	result := make([]Interval, 0, len(sorted)+1)
	i := 0
	for ; i < len(sorted) && sorted[i].End < add.Start; i++ {
		result = append(result, sorted[i])
	}
	for ; i < len(sorted) && sorted[i].Start <= add.End; i++ {
		add.Start = min(add.Start, sorted[i].Start)
		add.End = max(add.End, sorted[i].End)
	}
	result = append(result, add)
	return append(result, sorted[i:]...), nil
}
