package accesslog

import "time"

// PathCount — путь и число обращений к нему.
type PathCount struct {
	Path string
	Hits int
}

// Report — итог анализа access-лога.
type Report struct {
	Total     int            // разобранные строки
	Malformed int            // строки, которые не удалось разобрать
	ByClass   map[string]int // "2xx", "3xx", "4xx", "5xx"
	TopPaths  []PathCount
	P95       time.Duration // 95-й перцентиль задержки (nearest-rank); 0 без данных
}
