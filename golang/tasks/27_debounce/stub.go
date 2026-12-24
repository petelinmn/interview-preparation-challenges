//go:build !solution

package debounce

import "time"

// ============================================================================
// Задача 27: debounce и throttle
// ============================================================================
//
// Контекст. Поток событий (ввод пользователя, события файловой системы, метрики)
// нужно «успокоить» перед обработкой.
//
// Требования:
//  1. Debouncer: NewDebouncer(delay time.Duration, fn func()) *Debouncer.
//     Trigger() откладывает вызов fn на delay; каждый новый Trigger() до
//     срабатывания СБРАСЫВАЕТ таймер. fn вызывается в отдельной горутине не
//     более одного раза за серию. Cancel() отменяет ожидающий вызов; Flush()
//     вызывает fn немедленно, если есть ожидающий Trigger (синхронно), иначе
//     ничего. Stop() — отменяет и делает объект «мёртвым» (дальнейшие
//     Trigger() игнорируются). Потокобезопасно.
//  2. Throttler: NewThrottler(interval time.Duration, fn func()) *Throttler.
//     Trigger(): если с последнего ВЫЗОВА fn прошло >= interval (или вызовов
//     ещё не было) — fn вызывается СРАЗУ (синхронно в Trigger), иначе событие
//     «запоминается»: по истечении interval будет ровно ОДИН отложенный
//     вызов (trailing), сколько бы Trigger() ни пришло за это время. Время
//     следующего интервала считается от последнего фактического вызова fn.
//  3. Batch[T]: NewBatcher[T](delay time.Duration, max int, flush func([]T)).
//     Add(v) накапливает; flush вызывается когда: накоплено max элементов
//     (немедленно, синхронно в Add) либо прошло delay с ПЕРВОГО элемента
//     партии (в отдельной горутине). Пустые партии не отправляются. Close()
//     сбрасывает остаток синхронно.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Leading/trailing edge? Максимальное
//      ожидание debounce, чтобы события не откладывались бесконечно?)
//   - Разница debounce и throttle на примере поиска при вводе и прокрутки.
//   - time.AfterFunc против time.Timer + горутина; Stop() и Reset() — гонки.
//
// Проверка:  go test ./tasks/27_debounce
//            go test -tags solution ./tasks/27_debounce   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. time.AfterFunc возвращает *Timer; Stop сообщает, успели ли отменить.
//  2. Под мьютексом храни «версию» или флаг pending, чтобы устаревший таймер
//     не вызвал fn.
// ============================================================================

func NewDebouncer(delay time.Duration, fn func()) *Debouncer {
	panic("not implemented")
}

func (d *Debouncer) Trigger() { panic("not implemented") }
func (d *Debouncer) Cancel()  { panic("not implemented") }
func (d *Debouncer) Flush()   { panic("not implemented") }
func (d *Debouncer) Stop()    { panic("not implemented") }

func NewThrottler(interval time.Duration, fn func()) *Throttler {
	panic("not implemented")
}

func (t *Throttler) Trigger() { panic("not implemented") }

func NewBatcher[T any](delay time.Duration, max int, flush func([]T)) *Batcher[T] {
	panic("not implemented")
}

func (b *Batcher[T]) Add(v T) { panic("not implemented") }
func (b *Batcher[T]) Close()  { panic("not implemented") }
