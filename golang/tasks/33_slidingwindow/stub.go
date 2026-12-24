//go:build !solution

package slidingwindow

import "time"

// ============================================================================
// Задача 33: счётчик событий в скользящем окне
// ============================================================================
//
// Контекст. Нужно знать, сколько запросов было за последнюю минуту, и
// ограничивать клиентов по этому числу. Хранить каждое событие дорого при
// большом потоке, поэтому счётчик строится на корзинах (bucket).
//
// Требования:
//  1. NewCounter(window time.Duration, buckets int) *Counter. Окно делится на
//     `buckets` равных корзин (window/buckets); buckets < 1 -> 1; window <= 0 —
//     panic("invalid window").
//  2. Add(n int) — добавляет n событий «сейчас». Count() int — сумма по
//     корзинам, попадающим в последние `window` до текущего момента.
//  3. Корзины, вышедшие за окно, не учитываются и очищаются лениво (без фоновых
//     горутин и таймеров). Если пауза между вызовами длиннее окна — счётчик
//     полностью пуст.
//  4. Память O(buckets), а не O(числа событий).
//  5. Потокобезопасность.
//  6. Limiter: NewLimiter(limit int, window time.Duration, buckets int) *Limiter;
//     Allow() bool — пускает, пока Count() < limit, и учитывает событие;
//     иначе false (отклонённые НЕ учитываются).
//  7. Rate() float64 — событий в секунду за окно (Count / window.Seconds()).
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Точность важнее памяти или наоборот?
//      Нужно ли знать распределение внутри окна? Один процесс или кластер?)
//   - Погрешность корзин: событие «живёт» между window-bucket и window.
//   - Сравни: fixed window (всплеск на стыке), sliding log (точно, но
//      O(n) памяти), sliding window counter (приближённо, O(buckets)).
//
// Проверка:  go test ./tasks/33_slidingwindow
//            go test -tags solution ./tasks/33_slidingwindow   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. Номер корзины = unixnano(now) / bucketWidth; индекс = номер % buckets.
//  2. В корзине хранить и её номер: устаревшую корзину при записи перезатирай.
// ============================================================================

func NewCounter(window time.Duration, buckets int) *Counter { panic("not implemented") }

func (c *Counter) Add(n int) { panic("not implemented") }

func (c *Counter) Count() int { panic("not implemented") }

func (c *Counter) Rate() float64 { panic("not implemented") }

func NewLimiter(limit int, window time.Duration, buckets int) *Limiter {
	panic("not implemented")
}

func (l *Limiter) Allow() bool { panic("not implemented") }
