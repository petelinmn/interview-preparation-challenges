//go:build !solution

package pointers

// ============================================================================
// Урок 8: указатели. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/08_pointers
//           go test -tags solution ./tutorial/08_pointers   (против решения)
//
// ============================================================================

// Increment увеличивает *p на единицу.
func Increment(p *int) {
	panic("not implemented")
}

// Swap меняет значения a и b местами.
func Swap(a, b *int) {
	panic("not implemented")
}

// Coalesce возвращает *p, а если p == nil — значение def.
// Так в Go выражают «необязательное» число.
func Coalesce(p *int, def int) int {
	panic("not implemented")
}

// DeepCopy возвращает копию конфигурации, которая НЕ делит срез и карту
// с оригиналом: правка копии не видна в исходной структуре и наоборот.
// nil-срез и nil-карта остаются nil, пустые остаются пустыми.
//
// Подсказка: slices.Clone, maps.Clone (оба сохраняют nil).
func DeepCopy(c Config) Config {
	panic("not implemented")
}

// ApplyDiscount уменьшает цену каждого товара на pct процентов НА МЕСТЕ
// (целочисленно: Price -= Price*pct/100). Срез передаётся по значению,
// но элементы общие, поэтому изменения должны быть видны вызывающему.
//
// Подсказка: range даёт копию элемента; меняй items[i].
func ApplyDiscount(items []Item, pct int) {
	panic("not implemented")
}

// FindItem возвращает указатель на товар с таким именем ВНУТРИ среза
// (правка через указатель меняет срез) или nil, если товара нет.
//
// Подсказка: &items[i], а не &it из range.
func FindItem(items []Item, name string) *Item {
	panic("not implemented")
}
