//go:build solution

package accesslog

import (
	"bufio"
	"cmp"
	"errors"
	"io"
	"slices"
	"strconv"
	"strings"
	"time"
)

// ============================================================================
// РЕШЕНИЕ задачи 19. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Память растёт с числом строк из-за среза задержек. Для миллиардов строк
//     перцентиль считают приближённо: HDR-гистограмма, t-digest или
//     корзины-«бакеты» (как в Prometheus).
//   - Число уникальных путей тоже может быть огромным (идентификаторы в URL):
//     путь нужно нормализовать (/users/42 -> /users/:id).
//
// Разбор.
//   - Читаем bufio.Reader.ReadString, а не Scanner: у Scanner лимит 64 КБ на
//     строку, и одна гигантская строка оборвала бы весь анализ.
//   - Некорректная строка не должна ломать разбор: её считаем и идём дальше.
//     Лог в реальности всегда грязный.
//   - Nearest-rank: самый простой определённый способ; индекс считается целыми
//     числами, чтобы не ошибиться на границах float.
//   - Тай-брейк по пути делает результат детерминированным (порядок обхода
//     карты в Go случаен).
//
// Что обычно спрашивают дальше:
//   - Как распараллелить разбор по кускам файла и слить результаты?
//   - Как посчитать то же в реальном времени по скользящему окну?
// ============================================================================

func Analyze(r io.Reader, topN int) (Report, error) {
	report := Report{ByClass: map[string]int{}, TopPaths: []PathCount{}}
	hits := map[string]int{}
	var latencies []time.Duration

	br := bufio.NewReader(r)
	for {
		line, err := br.ReadString('\n')
		if strings.TrimSpace(line) != "" {
			if path, status, latency, ok := parseLine(line); ok {
				report.Total++
				report.ByClass[strconv.Itoa(status/100)+"xx"]++
				hits[path]++
				latencies = append(latencies, latency)
			} else {
				report.Malformed++
			}
		}
		if err != nil {
			if errors.Is(err, io.EOF) {
				break
			}
			return Report{}, err
		}
	}

	if topN > 0 {
		for path, n := range hits {
			report.TopPaths = append(report.TopPaths, PathCount{Path: path, Hits: n})
		}
		slices.SortFunc(report.TopPaths, func(a, b PathCount) int {
			if c := cmp.Compare(b.Hits, a.Hits); c != 0 {
				return c
			}
			return cmp.Compare(a.Path, b.Path)
		})
		if len(report.TopPaths) > topN {
			report.TopPaths = report.TopPaths[:topN]
		}
	}

	if n := len(latencies); n > 0 {
		slices.Sort(latencies)
		report.P95 = latencies[(95*n+99)/100-1]
	}
	return report, nil
}

func parseLine(line string) (path string, status int, latency time.Duration, ok bool) {
	fields := strings.Fields(line)
	if len(fields) != 5 {
		return "", 0, 0, false
	}
	if _, err := time.Parse(time.RFC3339, fields[0]); err != nil {
		return "", 0, 0, false
	}
	status, err := strconv.Atoi(fields[3])
	if err != nil || status < 100 || status > 599 {
		return "", 0, 0, false
	}
	latency, err = time.ParseDuration(fields[4])
	if err != nil || latency < 0 {
		return "", 0, 0, false
	}
	path, _, _ = strings.Cut(fields[2], "?")
	return path, status, latency, true
}
