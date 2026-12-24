//go:build solution

package batcher

import (
	"context"
	"errors"
	"sync"
	"time"
)

// ============================================================================
// РЕШЕНИЕ задачи 17. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - При падении процесса накопленное в памяти пропадёт. Если потеря
//     недопустима, нужен журнал на диске или очередь (Kafka), а батчер
//     остаётся оптимизацией записи.
//   - Нужно ли повторять неудавшиеся пачки? Тогда OnError складывает пачку в
//     очередь повторов, а не просто логирует.
//
// Разбор.
//   - Владелец состояния — одна горутина. Срез batch и таймер видит только она,
//     поэтому мьютекс не нужен, а Flush по определению не пересекаются.
//   - Канал in не закрывается. Закрывать канал с несколькими отправителями
//     опасно: отправка в закрытый канал паникует. Остановку сигнализирует
//     отдельный канал quit, а отправители слушают его в своём select.
//   - Канал без буфера: Add возвращается только когда loop принял элемент.
//     Поэтому принятый элемент гарантированно попадёт в пачку и будет
//     отправлен при Close. С буфером элемент мог бы остаться в канале после
//     остановки loop и потеряться при том, что Add вернул nil.
//   - Backpressure получается сам: пока loop занят медленным Flush, он не
//     читает in, и Add ждёт.
//   - Таймер запускается на первом элементе пачки и не обновляется: старый
//     элемент не должен ждать дольше MaxWait, сколько бы новых ни пришло.
//     Канал таймера в select равен nil, пока пачка пуста, а nil-канал не
//     срабатывает никогда.
//   - Каждому Flush отдаём свою пачку (batch = nil после отправки), чтобы
//     пользователь мог сохранить срез, не опасаясь перезаписи.
//   - Close: close(quit) через sync.Once; loop видит quit, отправляет остаток и
//     выходит, закрывая done. Close ждёт done или ctx.
//
// Что обычно спрашивают дальше:
//   - Как добавить параллельные Flush с сохранением порядка пачек?
//   - Как измерять размер пачки и задержку метриками?
// ============================================================================

// Batcher копит элементы и отправляет их пачками.
type Batcher[T any] struct {
	cfg  Config[T]
	in   chan T
	quit chan struct{}
	done chan struct{}
	once sync.Once
}

func New[T any](cfg Config[T]) (*Batcher[T], error) {
	if cfg.MaxSize < 1 {
		return nil, errors.New("batcher: MaxSize must be >= 1")
	}
	if cfg.MaxWait <= 0 {
		return nil, errors.New("batcher: MaxWait must be positive")
	}
	if cfg.Flush == nil {
		return nil, errors.New("batcher: Flush is required")
	}
	b := &Batcher[T]{
		cfg:  cfg,
		in:   make(chan T),
		quit: make(chan struct{}),
		done: make(chan struct{}),
	}
	go b.loop()
	return b, nil
}

func (b *Batcher[T]) Add(ctx context.Context, item T) error {
	select {
	case <-b.quit:
		return ErrClosed
	default:
	}
	select {
	case b.in <- item:
		return nil
	case <-b.quit:
		return ErrClosed
	case <-ctx.Done():
		return ctx.Err()
	}
}

func (b *Batcher[T]) Close(ctx context.Context) error {
	b.once.Do(func() { close(b.quit) })
	select {
	case <-b.done:
		return nil
	case <-ctx.Done():
		return ctx.Err()
	}
}

func (b *Batcher[T]) loop() {
	defer close(b.done)

	var (
		batch  []T
		timer  *time.Timer
		timerC <-chan time.Time
	)
	flush := func() {
		if timer != nil {
			timer.Stop()
			timer, timerC = nil, nil
		}
		if len(batch) == 0 {
			return
		}
		out := batch
		batch = nil
		if err := b.cfg.Flush(out); err != nil && b.cfg.OnError != nil {
			b.cfg.OnError(out, err)
		}
	}

	for {
		select {
		case item := <-b.in:
			batch = append(batch, item)
			if len(batch) == 1 {
				timer = time.NewTimer(b.cfg.MaxWait)
				timerC = timer.C
			}
			if len(batch) >= b.cfg.MaxSize {
				flush()
			}
		case <-timerC:
			flush()
		case <-b.quit:
			flush()
			return
		}
	}
}
