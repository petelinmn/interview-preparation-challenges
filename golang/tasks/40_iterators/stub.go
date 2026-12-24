//go:build !solution

package iterators

import "iter"

// ============================================================================
// Задача 40: итераторы Go 1.23 (iter.Seq) и кольцевой буфер
// ============================================================================
//
// Контекст. Go 1.23 добавил range-over-func: коллекции отдают последовательности
// через iter.Seq / iter.Seq2, а вызывающий пишет обычный for-range.
//
// Требования:
//  1. Ring[T]: NewRing[T any](capacity int) *Ring[T] (capacity < 1 -> 1).
//     Push(x) — добавляет; при заполнении ВЫТЕСНЯЕТ самый старый элемент.
//     Len() int. All() iter.Seq[T] — от старых к новым; Backward() iter.Seq2[int, T]
//     — пары (индекс от 0 = самый новый, значение), от новых к старым.
//     Итератор обязан корректно останавливаться, если цикл вышел через
//     break (yield вернул false): после этого больше ни одного вызова yield.
//  2. Функции-адаптеры (generic, ленивые, не читают источник заранее):
//     Map[T, U any](seq iter.Seq[T], f func(T) U) iter.Seq[U]
//     Filter[T any](seq iter.Seq[T], pred func(T) bool) iter.Seq[T]
//     Take[T any](seq iter.Seq[T], n int) iter.Seq[T] — не более n элементов;
//     ВАЖНО: после n-го элемента НЕ запрашивает (n+1)-й у источника.
//     Chunk[T any](seq iter.Seq[T], size int) iter.Seq[[]T] — партии по size,
//     последняя может быть короче; size < 1 -> panic("size must be positive");
//     каждая партия — новый срез (вызывающий может сохранить его).
//     Zip[A, B any](a iter.Seq[A], b iter.Seq[B]) iter.Seq2[A, B] — пока есть
//     оба; использует iter.Pull для второго источника и ОБЯЗАТЕЛЬНО вызывает
//     stop() (иначе утечка горутины).
//  3. Collect[T any](seq iter.Seq[T]) []T (пустой — не nil). Fib() iter.Seq[int]
//     — бесконечные числа Фибоначчи (0, 1, 1, 2, ...).
//  4. Итераторы можно запускать повторно: каждый вызов range — новая
//     последовательность с начала.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Нужна ли потокобезопасность Ring?
//      Что при изменении буфера во время обхода?)
//   - Что такое «push» и «pull» итераторы; когда нужен iter.Pull и почему он
//      дорог (корутина) и требует stop?
//   - Зачем проверять результат yield: что будет, если игнорировать false?
//     (panic: range function continued iteration after function for loop body returned false)
//
// Проверка:  go test ./tasks/40_iterators
//            go test -tags solution ./tasks/40_iterators   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. Ring: срез фиксированной длины, head и count.
//  2. Take: считать элементы и вернуться по достижении n ДО запроса следующего.
// ============================================================================

var _ iter.Seq[int]

func NewRing[T any](capacity int) *Ring[T] { panic("not implemented") }

func (r *Ring[T]) Push(x T) { panic("not implemented") }

func (r *Ring[T]) Len() int { panic("not implemented") }

func (r *Ring[T]) All() iter.Seq[T] { panic("not implemented") }

func (r *Ring[T]) Backward() iter.Seq2[int, T] { panic("not implemented") }

func Map[T, U any](seq iter.Seq[T], f func(T) U) iter.Seq[U] { panic("not implemented") }

func Filter[T any](seq iter.Seq[T], pred func(T) bool) iter.Seq[T] { panic("not implemented") }

func Take[T any](seq iter.Seq[T], n int) iter.Seq[T] { panic("not implemented") }

func Chunk[T any](seq iter.Seq[T], size int) iter.Seq[[]T] { panic("not implemented") }

func Zip[A, B any](a iter.Seq[A], b iter.Seq[B]) iter.Seq2[A, B] { panic("not implemented") }

func Collect[T any](seq iter.Seq[T]) []T { panic("not implemented") }

func Fib() iter.Seq[int] { panic("not implemented") }
