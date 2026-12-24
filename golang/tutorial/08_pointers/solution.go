//go:build solution

package pointers

import (
	"maps"
	"slices"
)

func Increment(p *int) {
	*p++
}

func Swap(a, b *int) {
	*a, *b = *b, *a
}

func Coalesce(p *int, def int) int {
	if p == nil {
		return def
	}
	return *p
}

// Разбор. Присваивание структуры копирует поля, но Tags и Limits остаются
// ссылками на общие данные, поэтому клонируем их явно. slices.Clone и
// maps.Clone возвращают nil для nil-входа, так что различие «nil или пусто»
// сохраняется.
func DeepCopy(c Config) Config {
	c.Tags = slices.Clone(c.Tags)
	c.Limits = maps.Clone(c.Limits)
	return c
}

// Разбор. Здесь индекс обязателен: for _, it := range items менял бы копию.
func ApplyDiscount(items []Item, pct int) {
	for i := range items {
		items[i].Price -= items[i].Price * pct / 100
	}
}

func FindItem(items []Item, name string) *Item {
	for i := range items {
		if items[i].Name == name {
			return &items[i]
		}
	}
	return nil
}
