//go:build !solution

package stream

// ============================================================================
// Задача 37: статистика потока на куче (медиана и топ-K)
// ============================================================================
//
// Контекст. Числа приходят потоком, хранить всё нельзя или невыгодно.
// Нужно в любой момент знать медиану и K самых больших значений.
//
// Требования:
//  1. Median: NewMedian() *Median; Add(x float64); Value() (float64, bool).
//     Две кучи (нижняя половина — max-heap, верхняя — min-heap), добавление
//     O(log n), чтение O(1). Для чётного числа — среднее двух средних.
//     Пустой — (0, false). NaN игнорируется (Add возвращает без эффекта).
//  2. TopK[T]: NewTopK[T any](k int, less func(a, b T) bool) *TopK[T].
//     Add(x T); Items() []T — текущие K «наибольших» по less в порядке
//     УБЫВАНИЯ. Память O(k) (min-heap размера k), добавление O(log k).
//     k <= 0 — всегда пусто. Равные элементы допустимы.
//  3. Running: NewWindowAvg(size int) *WindowAvg — среднее по последним size
//     значениям; Add(x) float64 возвращает текущее среднее. Реализация О(1) на
//     добавление (кольцевой буфер и сумма). size < 1 -> 1. Чтобы накопленная
//     погрешность не росла, сумма пересчитывается заново каждые size добавлений.
//  4. Не используй sort.Slice на каждом добавлении.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Точная медиана или приближённая?
//      Окно или весь поток? Сколько элементов — помещается ли в память?)
//   - Почему для топ-K большая куча хуже маленькой?
//   - Как container/heap требует реализовать интерфейс (Push/Pop через any)?
//
// Проверка:  go test ./tasks/37_stream
//            go test -tags solution ./tasks/37_stream   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. Балансировка: после вставки размеры кучей отличаются не более чем на 1.
//  2. TopK: если куча полна и x больше минимума — заменить корень и Fix.
// ============================================================================

func NewMedian() *Median { panic("not implemented") }

func (m *Median) Add(x float64) { panic("not implemented") }

func (m *Median) Value() (float64, bool) { panic("not implemented") }

func NewTopK[T any](k int, less func(a, b T) bool) *TopK[T] { panic("not implemented") }

func (t *TopK[T]) Add(x T) { panic("not implemented") }

func (t *TopK[T]) Items() []T { panic("not implemented") }

func NewWindowAvg(size int) *WindowAvg { panic("not implemented") }

func (w *WindowAvg) Add(x float64) float64 { panic("not implemented") }
